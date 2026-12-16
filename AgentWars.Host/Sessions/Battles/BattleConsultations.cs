using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Consults the model-led parties of a battle, one beat at a time.</summary>
/// <remarks>
/// <para>Purpose: Starts the consultation of each party that a model leads, with the pool's deadline, and posts <see cref="BattleConsultationSettled"/> with the battle and beat. A plan for an old beat is dropped. A failed or timed-out consultation gives an empty plan, so the beat still resolves.</para>
/// <para>When to use: One for each session. <see cref="Start"/> when a beat opens and <see cref="Take"/> when its event comes back.</para>
/// <para>Expected outcome: Exactly one event for each started consultation, unless the host stops first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match, which holds the battle.</param>
/// <param name="roster">The seats' commanders.</param>
/// <param name="post">Posts an event to the session's queue.</param>
/// <param name="deadline">How long a consultation may take.</param>
/// <param name="time">The clock of the deadline.</param>
internal sealed class BattleConsultations(HostedMatch match, CommanderRoster roster, Func<SessionEvent, Task> post, TimeSpan deadline, TimeProvider time)
{
    /// <summary>The seat and beat of the consultations already started, so that each is started once.</summary>
    private readonly HashSet<(BattleId Battle, int Beat, SeatId Seat)> _started = [];

    /// <summary>Each seat's notes of the beats already fought.</summary>
    private readonly Dictionary<SeatId, ImmutableArray<BattleBeatNote>> _notes = [];

    /// <summary>The strategy text each seat wrote for the beat in progress.</summary>
    private readonly Dictionary<SeatId, string?> _strategies = [];

    /// <summary>The beat that the consult policy has decided for, and the seats it asks.</summary>
    private (BattleId Battle, int Beat, HashSet<SeatId> Asked)? _decided;

    /// <summary>The battle whose notes are kept, so that a battle that ended without a beat leaves none to the next.</summary>
    private BattleId? _notesBattle;

    /// <summary>The consultations that run.</summary>
    private readonly List<Task> _running = [];

    /// <summary>Tells whether a model leads the seat.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted seat commits at once, and a model-led one waits for its consultation.</para>
    /// <para>When to use: When a beat opens.</para>
    /// <para>Expected outcome: True for a seat with a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Leads(SeatId seat) => roster.SeatOf(seat) is not null;

    /// <summary>Tells whether a model-led seat is asked for the beat in progress.</summary>
    /// <remarks>
    /// <para>Purpose: The first beat asks every led party. A later beat asks the seats that the reference's policy asked after the beat before, and the others keep no plan, as a plan that was applied is not used again.</para>
    /// <para>When to use: When a beat opens, before <see cref="Start"/>.</para>
    /// <para>Expected outcome: True for a led seat that is asked, false for a seat that is not led or that the policy left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Wants(SeatId seat) =>
        Leads(seat) && (match.State.Battle is not { } battle || _decided is not { } decided || decided.Battle != battle.Id || decided.Beat != battle.Beat || decided.Asked.Contains(seat));

    /// <summary>Starts the consultation of a seat for the beat in progress, once.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the state now, on the loop's thread, and lets the model think apart from it.</para>
    /// <para>When to use: When a beat opens, for each party seat that a model leads.</para>
    /// <para>Expected outcome: True when a consultation was started, false when the seat is not model-led or was already asked for this beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="stop">Cancels the consultation when the host stops.</param>
    public bool Start(SeatId seat, CancellationToken stop)
    {
        if (match.State.Battle is not { } battle || !Wants(seat) || roster.SeatOf(seat) is not { } led || !_started.Add((battle.Id, battle.Beat, seat)))
        {
            return false;
        }

        if (_notesBattle != battle.Id)
        {
            _notes.Clear();
            _strategies.Clear();
            _notesBattle = battle.Id;
        }

        MatchState snapshot = match.State;
        var input = new BattleConsultInput(_notes.GetValueOrDefault(seat, []));
        GameLog.Debug("Consulting {0} for beat {1} of battle {2}", seat, battle.Beat, battle.Id);
        _running.RemoveAll(task => task.IsCompleted);
        _running.Add(RunAsync(seat, battle, led.Commander, snapshot, input, stop));
        return true;
    }

    /// <summary>Takes a settled consultation, if it is still wanted.</summary>
    /// <remarks>
    /// <para>Purpose: A plan for a beat or a battle that has passed is dropped. Otherwise the loop commits its orders.</para>
    /// <para>When to use: On the loop, when the event arrives.</para>
    /// <para>Expected outcome: The orders to commit, which are empty for a consultation that gave none, or null when the plan is old. The seat's part of the consultation is in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    public BeatOrders? Take(BattleConsultationSettled settled)
    {
        ArgumentNullException.ThrowIfNull(settled);
        if (match.State.Battle is not { } battle || battle.Id != settled.Battle || battle.Beat != settled.Beat)
        {
            GameLog.Debug("Dropped the plan of {0} for beat {1} of an earlier battle or beat", settled.Seat, settled.Beat);
            return null;
        }

        _strategies[settled.Seat] = settled.Plan.Strategy;

        // The consultation worked on a copy, so its marks (the last consultation turn, the cleared losses and combat, the beat's entry) are put into the live state here.
        if (settled.Plan.Planning is { } planning)
        {
            match.Adopt(planning.PutInto(match.Map, match.State));
        }

        return settled.Plan.Orders ?? BeatOrders.None;
    }

    /// <summary>Keeps each consulted seat's note of the beat that resolved, and decides who is asked next.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's next consultation reads what it planned and what it lost. The notes stay in memory only, and a battle that ended takes them with it. The reference's policy then names the seats that are consulted for the next beat.</para>
    /// <para>When to use: After each beat resolves.</para>
    /// <para>Expected outcome: Each seat that was consulted for the beat has a note, and a finished battle leaves none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that resolved.</param>
    /// <param name="step">The resolved beat.</param>
    public void Resolved(int beat, BeatStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        BeatLossNote? losses = step.Result is { } result && step.Playback is { } playback ? BeatLossNote.Capture(result, playback) : null;
        foreach ((SeatId seat, string? strategy) in _strategies)
        {
            Owner own = Owner.Of(seat);
            _notes[seat] = _notes.GetValueOrDefault(seat, []).Add(new BattleBeatNote(beat, strategy, losses?.Own(own) ?? PlayerLossSummary.Empty, losses?.Others(own) ?? PlayerLossSummary.Empty));
        }

        _strategies.Clear();
        if (step.Ended)
        {
            _notes.Clear();
            _started.Clear();
            _decided = null;
            return;
        }

        Decide(step);
    }

    /// <summary>Asks the reference's consult policy which seats are consulted for the next beat.</summary>
    /// <param name="step">The beat that resolved.</param>
    private void Decide(BeatStep step)
    {
        if (match.State.Battle is not { } battle || step.Playback is not { } playback)
        {
            _decided = null;
            return;
        }

        HashSet<SeatId> asked = [];
        foreach (SeatId seat in BattleConsults.Seats(match.State, battle))
        {
            bool led = roster.SeatOf(seat) is not null;
            BattleConsultDecision decision = BattleConsults.Evaluate(match.State, battle, playback, seat, led);
            decision = BattleConsults.WithUnreadMessages(match.State, decision, led && roster.SeatOf(seat)!.Commander.Settings.Messages);
            if (decision.Status == BattleConsultStatus.Consult)
            {
                asked.Add(decision.Seat ?? seat);
            }
        }

        _decided = (battle.Id, battle.Beat, asked);
    }

    /// <summary>Waits for the consultations that still run.</summary>
    /// <remarks>
    /// <para>Purpose: The end of the match waits for what it started.</para>
    /// <para>When to use: When the session closes, after the stop token is cancelled.</para>
    /// <para>Expected outcome: Every started consultation has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task WhenAllAsync() => Task.WhenAll(_running.ToArray());

    /// <summary>Runs one consultation and posts its event.</summary>
    /// <remarks>
    /// <para>Purpose: A failed or timed-out consultation gives an empty plan, and a stop posts nothing.</para>
    /// <para>When to use: By <see cref="Start"/>.</para>
    /// <para>Expected outcome: One event, or none after a stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="battle">The battle, for the event.</param>
    /// <param name="commander">The seat's commander.</param>
    /// <param name="snapshot">The state the consultation reads.</param>
    /// <param name="input">The seat's notes.</param>
    /// <param name="stop">Cancels the consultation.</param>
    private async Task RunAsync(SeatId seat, Battle battle, ModelCommander commander, MatchState snapshot, BattleConsultInput input, CancellationToken stop)
    {
        BattleModelPlan plan;
        try
        {
            Task<BattleModelPlan> planning = Task.Run(() => commander.PlanBeatAsync(match.Map, snapshot, seat, input, stop), CancellationToken.None);
            plan = await planning.WaitAsync(deadline, time, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            GameLog.Debug("The consultation of {0} for beat {1} was stopped", seat, battle.Beat);
            return;
        }
#pragma warning disable CA1031 // One seat's fault, or its timeout, gives an empty plan and the beat still resolves.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} for beat {1} gave no plan", seat, battle.Beat);
            plan = new BattleModelPlan(null, null) { Outcome = ConsultOutcomeKind.Failed };
        }

        await post(new BattleConsultationSettled(seat, battle.Id, battle.Beat, plan)).ConfigureAwait(false);
    }
}
