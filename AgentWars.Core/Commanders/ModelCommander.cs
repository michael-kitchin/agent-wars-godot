using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Consultations;
using AgentWars.Core.Units;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;

namespace AgentWars.Core.Commanders;

/// <summary>The commander that a real or scripted model leads.</summary>
/// <remarks>
/// <para>Purpose: Runs a <see cref="Consultation"/> for one seat with its model, and turns the result into a plan. A finished consultation gives its orders. One that ran out of rounds or time gives an empty set of orders, as the reference counts it a success. A failed or canceled one gives none.</para>
/// <para>When to use: One for each model-led seat.</para>
/// <para>Expected outcome: The seat's part of the workspace is in the plan, whatever happened.</para>
/// <para>Exceptions: None for a failed call. A canceled token throws an operation canceled exception.</para>
/// </remarks>
/// <param name="calls">The model service.</param>
/// <param name="model">The seat's key, model and choices.</param>
/// <param name="settings">Which tool groups are on.</param>
/// <param name="time">The clock of the consultation's budget.</param>
/// <param name="watcher">Sees the costs, tool uses and lines of the consultations and talks, or null.</param>
public sealed class ModelCommander(IModelCalls calls, SeatModel model, ConsultSettings settings, TimeProvider? time = null, IConsultWatcher? watcher = null, IConsultLog? log = null) : IModelCommander, IBattleCommander
{
    /// <summary>The settings behind <see cref="Settings"/>, which <see cref="Use"/> can replace from another thread between consultations.</summary>
    private volatile ConsultSettings _settings = settings;

    /// <summary>The log behind <see cref="Log"/>, which the session sets from its own thread.</summary>
    private volatile IConsultLog? _log = log;

    /// <summary>The log that takes the summary of each run.</summary>
    /// <remarks>
    /// <para>Purpose: A commander is made before its session, so the session gives it the log afterwards.</para>
    /// <para>When to use: By the roster of a session.</para>
    /// <para>Expected outcome: Runs that start after the change report to the new log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IConsultLog? Log
    {
        get => _log;
        set => _log = value;
    }

    /// <summary>The calls that talks go through, wrapped so the watcher sees their costs and lines when there is one.</summary>
    private readonly IModelCalls _talkCalls = watcher is null ? calls : new WatchedModelCalls(calls, watcher);

    /// <summary>The tool groups this commander's consultations use.</summary>
    /// <remarks>
    /// <para>Purpose: The host needs them to prepare a workspace the same way the consultation reads it.</para>
    /// <para>When to use: Read before a workspace is made.</para>
    /// <para>Expected outcome: The settings given at construction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultSettings Settings => _settings;

    /// <summary>Replaces the settings from the next consultation on.</summary>
    /// <remarks>
    /// <para>Purpose: The player changes the tool groups during a match, and a consultation that is running keeps the settings it started with.</para>
    /// <para>When to use: When the host applies a change of tool groups.</para>
    /// <para>Expected outcome: The next consultation and the next talk read the new settings.</para>
    /// <para>Exceptions: An argument null exception when the settings are null.</para>
    /// </remarks>
    /// <param name="next">The new settings.</param>
    public void Use(ConsultSettings next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _settings = next;
    }

    /// <summary>The identifier of the model that leads the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host tell the client which model plays a seat, without the key.</para>
    /// <para>When to use: When the host reports a commander's status.</para>
    /// <para>Expected outcome: The OpenRouter model identifier, such as <c>openai/gpt-4o</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ModelId => model.ModelId;

    /// <summary>Plans one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs one consultation on the request's workspace.</para>
    /// <para>When to use: Once for each consulted seat and each turn.</para>
    /// <para>Expected outcome: The plan.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="request">The workspace and the decision.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    public async Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("Planning for {0}", request.Workspace.Seat);
        SeatId seat = request.Workspace.Seat;
        var place = new ConsultPlace(request.Workspace.State.TurnNumber, null, 0);
        using ModelRunLog run = Begin(seat, ConsultKind.Orders, place, calls);
        try
        {
            ConsultResult result = await new Consultation(run.Calls, time, null, watcher).RunAsync(request.Workspace, model, _settings, cancellationToken).ConfigureAwait(false);
            if (result.Kind == ConsultOutcomeKind.Cancelled)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            OrderSet? orders = result.Kind switch
            {
                ConsultOutcomeKind.Finished => result.Outcome?.Orders,
                ConsultOutcomeKind.BudgetExceeded => OrderSet.Empty,
                _ => null,
            };
            run.Done(result.Kind.ToString(), result, LoggedModelCalls.CountsOf(orders));
            request.Workspace.Close();
            SeatPlanning planning = SeatPlanning.Take(request.Workspace);
            return new ModelPlan(orders, result.Kind == ConsultOutcomeKind.Finished ? planning : planning with { KeepsLiveCallbacks = true }) { Outcome = result.Kind };
        }
        catch (OperationCanceledException)
        {
            run.Done("Cancelled", null, ImmutableDictionary<string, int>.Empty);
            throw;
        }
    }

    /// <summary>Lets the commander talk to the other sides.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the prompt for this seat and sends one talk request. The prompt is built here, so a fault in it costs only this seat its talk.</para>
    /// <para>When to use: By the host, once for each talking seat in a round, with the state the round is written from.</para>
    /// <para>Expected outcome: What the talk gave. With messages off, abstained and nothing is sent. A fault while the prompt is built gives a failed result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state the talk is written from.</param>
    /// <param name="seat">The seat that talks.</param>
    /// <param name="cancellationToken">Stops the talk.</param>
    public async Task<TalkResult> TalkAsync(GameMap map, MatchState state, SeatId seat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (!_settings.Messages)
        {
            return TalkResult.Silent(TalkSilence.Abstained);
        }

        TalkPromptRead prompt;
        try
        {
            prompt = TalkPromptReader.Read(map, state, seat);
        }
#pragma warning disable CA1031 // A fault while the prompt is built costs only this seat its talk.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The talk prompt of {0} could not be built", seat);
            return TalkResult.Silent(TalkSilence.Failed);
        }

        using ModelRunLog run = Begin(seat, ConsultKind.Talk, new ConsultPlace(state.TurnNumber, null, 0), _talkCalls);
        try
        {
            TalkResult result = await TalkRequest.RunAsync(prompt, model, run.Calls, time ?? TimeProvider.System, cancellationToken).ConfigureAwait(false);
            run.Done(result.Silence?.ToString() ?? "Spoke", null, ImmutableDictionary<string, int>.Empty);
            if (watcher is not null && SilenceLine(result) is { } line)
            {
                watcher.LineWritten(line, true);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            run.Done("Cancelled", null, ImmutableDictionary<string, int>.Empty);
            throw;
        }
    }

    /// <summary>Plans one beat of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Runs one battle consultation for the seat. A seat with no unit that can act, which is a seat with nothing but missiles or nothing at all, gives no orders and is not asked, as in the reference.</para>
    /// <para>When to use: Once for each consulted seat and beat, after the beat's talk has settled.</para>
    /// <para>Expected outcome: A finished consultation gives its beat orders. One that ran out of rounds or time gives empty orders, as the reference counts it a success. A failed or canceled one gives none.</para>
    /// <para>Exceptions: An invalid operation exception when the state holds no battle, and an operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state, with the battle in it.</param>
    /// <param name="seat">The seat that is consulted.</param>
    /// <param name="input">The seat's notes of the earlier beats.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    public async Task<BattleModelPlan> PlanBeatAsync(GameMap map, MatchState state, SeatId seat, BattleConsultInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(input);
        Battle battle = state.Battle ?? throw new InvalidOperationException("The state holds no battle.");
        GameLog.Debug("Planning beat {0} of battle {1} for {2}", battle.Beat, battle.Id, seat);
        if (!battle.SubUnits.Any(unit => unit.Owner == Owner.Of(seat) && unit.Type != UnitType.Missile))
        {
            bool onlyMissiles = battle.SubUnits.Any(unit => unit.Owner == Owner.Of(seat));
            watcher?.LineWritten(onlyMissiles ? BattleModelPlan.OnlyMissilesText : BattleModelPlan.NoUnitsText, false);
            return new BattleModelPlan(BeatOrders.None, null) { AbsenceReason = BattleModelPlan.NoUnitsInBattle, OnlyMissilesRemain = onlyMissiles };
        }

        var workspace = new ConsultWorkspace(map, state, seat, withBattleView: true);
        using ModelRunLog run = Begin(seat, ConsultKind.BeatOrders, new ConsultPlace(state.TurnNumber, battle.Id, battle.Beat), calls);
        try
        {
            ConsultResult result = await new Consultation(run.Calls, time, null, watcher).RunAsync(workspace, model, _settings with { UsePrecomputation = false, Battle = input }, cancellationToken).ConfigureAwait(false);
            if (result.Kind == ConsultOutcomeKind.Cancelled)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            BeatOrders? orders = result.Kind switch
            {
                ConsultOutcomeKind.Finished => result.Outcome?.BattleOrders,
                ConsultOutcomeKind.BudgetExceeded => BeatOrders.None,
                _ => null,
            };
            run.Done(result.Kind.ToString(), result, LoggedModelCalls.CountsOf(orders));
            workspace.Close();
            return new BattleModelPlan(orders, SeatPlanning.Take(workspace)) { Outcome = result.Kind, Strategy = result.Outcome?.Strategy, ToolCounts = result.ToolCounts };
        }
        catch (OperationCanceledException)
        {
            run.Done("Cancelled", null, ImmutableDictionary<string, int>.Empty);
            throw;
        }
    }

    /// <summary>Lets the commander talk to the other commander of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the battle's talk prompt for this seat and sends one talk request. The prompt is built here, so a fault in it costs only this seat its talk.</para>
    /// <para>When to use: By the host, once for each talking seat in a beat's talk round.</para>
    /// <para>Expected outcome: What the talk gave. With messages off, abstained and nothing is sent. A battle with no one to talk to gives silence without a call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state, with the battle in it.</param>
    /// <param name="seat">The seat that talks.</param>
    /// <param name="input">The seat's notes of the earlier beats.</param>
    /// <param name="cancellationToken">Stops the talk.</param>
    public async Task<TalkResult> TalkInBattleAsync(GameMap map, MatchState state, SeatId seat, BattleConsultInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(input);
        if (!_settings.Messages)
        {
            return TalkResult.Silent(TalkSilence.Abstained);
        }

        TalkPromptRead prompt;
        try
        {
            prompt = BattleTalkPromptReader.Read(map, state, seat, input.Notes);
        }
#pragma warning disable CA1031 // A fault while the prompt is built costs only this seat its talk.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The battle talk prompt of {0} could not be built", seat);
            return TalkResult.Silent(TalkSilence.Failed);
        }

        Battle open = state.Battle ?? throw new InvalidOperationException("The state holds no battle.");
        using ModelRunLog run = Begin(seat, ConsultKind.BeatTalk, new ConsultPlace(state.TurnNumber, open.Id, open.Beat), _talkCalls);
        try
        {
            TalkResult result = await TalkRequest.RunAsync(prompt, model, run.Calls, time ?? TimeProvider.System, cancellationToken).ConfigureAwait(false);
            run.Done(result.Silence?.ToString() ?? "Spoke", null, ImmutableDictionary<string, int>.Empty);
            if (watcher is not null && SilenceLine(result) is { } line)
            {
                watcher.LineWritten(line, true);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            run.Done("Cancelled", null, ImmutableDictionary<string, int>.Empty);
            throw;
        }
    }

    /// <summary>Starts counting one model run.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the run its counted calls, and a summary that is reported however the run ends.</para>
    /// <para>When to use: At the start of each of the four runs, in a <c>using</c>.</para>
    /// <para>Expected outcome: With no log nothing is counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="kind">The job.</param>
    /// <param name="place">Where the run happens.</param>
    /// <param name="inner">The calls the run would use.</param>
    private ModelRunLog Begin(SeatId seat, ConsultKind kind, ConsultPlace place, IModelCalls inner) =>
        new(_log, inner, model, (seat, kind, place), time ?? TimeProvider.System);

    /// <summary>Finds the activity line for a talk that ended without a say.</summary>
    /// <remarks>
    /// <para>Purpose: A paid call that came to nothing should show in the activity log, with a fixed sentence and no text of the reply.</para>
    /// <para>When to use: After a talk, when a watcher listens.</para>
    /// <para>Expected outcome: A sentence for a talk that failed, ran out of time, could not be read or was cancelled, and null for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The talk's result.</param>
    private static string? SilenceLine(TalkResult result) => result.Silence switch
    {
        TalkSilence.Failed => "Talk failed; no messages this turn.",
        TalkSilence.TimedOut => "Talk timed out; no messages this turn.",
        TalkSilence.Unparsed => "Talk reply could not be read; no messages this turn.",
        TalkSilence.Cancelled => "Talk was stopped; no messages this turn.",
        _ => null,
    };
}
