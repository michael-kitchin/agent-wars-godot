using System.Collections.Immutable;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Prompts;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Consultations;

/// <summary>Asks one model for one seat's orders.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's strategic orders flow: it writes the prompt, runs the tool loop with at most 20 rounds and a ten-minute budget, asks once more without tools when the rounds run out, reads the final reply, asks for one repair when it cannot be read, and applies the result to the consultation's workspace. It makes no call itself, so a test can give it scripted replies.</para>
/// <para>When to use: One call of <see cref="RunAsync"/> for each consultation. The workspace is the only thing it changes.</para>
/// <para>Expected outcome: A result that holds the orders, or the reason there are none. It logs one line at the end and never logs a prompt, a reply, an argument or a key.</para>
/// <para>Exceptions: None for a failed call. A canceled token ends the consultation with a canceled result.</para>
/// </remarks>
/// <param name="calls">The model service.</param>
/// <param name="time">The clock of the wall-clock budget and of the pauses.</param>
/// <param name="jitter">Spreads the pause before a retry. It decides no game outcome.</param>
public sealed class Consultation(IModelCalls calls, TimeProvider? time = null, Random? jitter = null, IConsultWatcher? watcher = null)
{
    /// <summary>The model calls that the consultation makes, wrapped to report to the watcher when there is one.</summary>
    private readonly IModelCalls _calls = watcher is null ? calls : new WatchedModelCalls(calls, watcher);

    /// <summary>The time a consultation may take before no new round is started.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's ten minutes.</para>
    /// <para>When to use: Read by the tool loop at the start of each round and before the final round.</para>
    /// <para>Expected outcome: 600,000 milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan MaxWallClock = TimeSpan.FromMilliseconds(600_000);

    /// <summary>The reason of a consultation that ran out of time.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text, shown to the player.</para>
    /// <para>When to use: Set as the error of a wall-clock failure.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WallClockText = "AI planning took too long and was cancelled. Please try again.";

    /// <summary>The activity-log line of a model whose listing has no tool support.</summary>
    /// <remarks>
    /// <para>Purpose: Says that the consultation runs as if every group of tools were off.</para>
    /// <para>When to use: Written when such a model is consulted. The host shows it once for each seat.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoToolsText = "This model does not support tool calls; planning without tools.";

    /// <summary>The reason of a canceled consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: Set as the error of a canceled consultation.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CancelledText = "Cancelled";

    /// <summary>The name under which the applied callback subscriptions are counted.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts the subscriptions that an answer sets as uses of the group events, and shows the number on its Commanders tab.</para>
    /// <para>When to use: As the key in <see cref="ConsultResult.ToolCounts"/> of a consultation that applied an answer.</para>
    /// <para>Expected outcome: The text events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EventsGroup = "events";

    /// <summary>Runs one consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Gets orders for the workspace's seat.</para>
    /// <para>When to use: Once for each consultation, on a workspace made by <see cref="ConsultPreparation"/>.</para>
    /// <para>Expected outcome: A finished result with the outcome applied to the workspace, a budget result with no orders, or a failure. When applying the reply fails, the workspace holds what the tools changed and nothing of the reply.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="model">The seat's key, model and choices.</param>
    /// <param name="settings">Which tool groups are on and whether precomputation is.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    public async Task<ConsultResult> RunAsync(ConsultWorkspace workspace, SeatModel model, ConsultSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(settings);
        IConsultWatcher? lines = watcher is null ? null : new RedactingConsultWatcher(model.Key, watcher);
        var telemetry = new ConsultTelemetry(lines);
        long started = (time ?? TimeProvider.System).GetTimestamp();
        var usage = new ConsultUsage();
        ImmutableDictionary<string, int> counts = ToolGroups.Registry.ToImmutableDictionary(group => group.Id, _ => 0, StringComparer.Ordinal);
        ConsultResult Ended(ConsultOutcomeKind kind, string? error, ReplyOutcome? outcome = null, IReadOnlyDictionary<string, int>? used = null)
        {
            GameLog.Info("Consultation of {0} on turn {1} ended as {2} after {3} rounds with {4} tool calls, {5} input and {6} output tokens", workspace.Seat, workspace.View.State.TurnNumber, kind, telemetry.ToolRounds, (used ?? counts).Where(pair => pair.Key is not (EventsGroup or ToolGroups.PrecomputationId)).Sum(pair => pair.Value), usage.InputTokens, usage.OutputTokens);
            if (kind == ConsultOutcomeKind.Finished && outcome is not null)
            {
                telemetry.LineWritten(ConsultSummaryLine.Planned(outcome, (time ?? TimeProvider.System).GetElapsedTime(started), usage), false);
            }
            else if (kind is ConsultOutcomeKind.Failed or ConsultOutcomeKind.WallClock && error is not null)
            {
                telemetry.LineWritten(error, true);
            }

            return new ConsultResult { Kind = kind, Error = error, Outcome = outcome, ToolCounts = used is null ? counts : used.ToImmutableDictionary(StringComparer.Ordinal), Usage = usage, Telemetry = telemetry };
        }

        var figures = new Figures(telemetry, usage);
        try
        {
            return await RunCoreAsync(workspace, model, settings, figures, Ended, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            workspace.DropReply();
            return Ended(ConsultOutcomeKind.Cancelled, CancelledText, null, figures.Counts);
        }
#pragma warning disable CA1031 // A consultation must end as a failed result, whatever went wrong inside it.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} failed", workspace.Seat);
            workspace.DropReply();
            return Ended(ConsultOutcomeKind.Failed, "The consultation failed unexpectedly.");
        }
    }

    /// <summary>Runs the steps of a consultation in order.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the prompt, runs the rounds, reads the reply, asks once for a repair, and applies the reply to the workspace.</para>
    /// <para>When to use: By <see cref="RunAsync"/>, which turns an exception into a failed result.</para>
    /// <para>Expected outcome: The result that <paramref name="ended"/> makes for the way the consultation ended.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled during a call.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="model">The seat's key, model and choices.</param>
    /// <param name="settings">Which tool groups are on and whether precomputation is.</param>
    /// <param name="figures">Collects the rounds, fallbacks, tokens and cost.</param>
    /// <param name="ended">Logs the end and makes the result.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    private async Task<ConsultResult> RunCoreAsync(ConsultWorkspace workspace, SeatModel model, ConsultSettings settings, Figures figures, Func<ConsultOutcomeKind, string?, ReplyOutcome?, IReadOnlyDictionary<string, int>?, ConsultResult> ended, CancellationToken cancellationToken)
    {
        ModelFacts facts = _calls.FactsOf(model);
        ConsultSettings used = settings with
        {
            StructuredOutputs = facts.Profile.StructuredOutputs && !facts.StructuredOutputsRejected,
            JoinSituation = facts.JoinSituation,
            ToolCalling = facts.Profile.ToolCalling,
        };
        if (!facts.Profile.ToolCalling)
        {
            figures.Telemetry.LineWritten(NoToolsText, false);
        }

        bool inBattle = workspace.Battle is not null;
        ConsultMessages prompt = inBattle ? BattleConsultPrompt.Build(workspace, used) : ConsultPrompt.Build(workspace, used);
        EnvelopeGates gates = GatesOf(workspace, prompt.Flags, prompt.AgreementDecisions);
        var setup = new ConsultSetup
        {
            Calls = _calls,
            Time = time ?? TimeProvider.System,
            Jitter = jitter ?? Random.Shared,
            Workspace = workspace,
            Model = model,
            Facts = facts,
            Gates = gates,
            ResponseFormat = AnswerSchema.ResponseFormat(gates),
            Telemetry = figures.Telemetry,
            Usage = figures.Usage,
        };
        var run = new ConsultRun(setup, prompt);
        figures.Counts = run.Counts;

        // The reference counts the assessments that it precomputed for a strategic prompt as uses of the precomputation group, when precomputation is on.
        if (!inBattle && used.UsePrecomputation)
        {
            run.Counts[ToolGroups.PrecomputationId] = prompt.Assessed;
            for (int assessed = 0; assessed < prompt.Assessed; assessed++)
            {
                figures.Telemetry.ToolUsed(ToolGroups.PrecomputationId);
            }
        }

        RoundsResult rounds = await run.LoopAsync(cancellationToken).ConfigureAwait(false);
        if (rounds.Error is not null || cancellationToken.IsCancellationRequested)
        {
            return ended(KindOf(rounds.Error ?? CancelledText), rounds.Error ?? CancelledText, null, run.Counts);
        }

        if (rounds.Exhausted)
        {
            SetToolLimit(workspace);
            ConsultationMarks.Mark(workspace, null, string.Empty, prompt.ShownMessageIds);
            return ended(ConsultOutcomeKind.BudgetExceeded, null, null, run.Counts);
        }

        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, inBattle, prompt.Flags.ProductionEnabled && !inBattle) { AgreementDecisions = prompt.AgreementDecisions };
        if (workspace.Battle is { } battleView)
        {
            context = context with { Area = battleView.Area, SubUnits = battleView.Battle.SubUnits };
        }

        workspace.BeginReply();
        (ParsedReply, ReplyRowEffects)? parsed = Read(workspace, context, rounds.Content!);
        if (parsed is null)
        {
            string? repaired = await run.RepairAsync(rounds.Content!, cancellationToken).ConfigureAwait(false);
            parsed = repaired is null ? null : Read(workspace, context, repaired);
        }
        else if (parsed.Value.Item2.EveryActorRowDropped && parsed.Value.Item2.ProductionAppliedCount <= 0)
        {
            string? repaired = await run.RepairAsync(rounds.Content!, cancellationToken).ConfigureAwait(false);
            if (repaired is not null && Read(workspace, context, repaired) is { } second)
            {
                parsed = (KeepEarlierHold(parsed.Value.Item1, second.Item1), second.Item2);
            }
        }

        if (cancellationToken.IsCancellationRequested)
        {
            workspace.DropReply();
            return ended(ConsultOutcomeKind.Cancelled, CancelledText, null, run.Counts);
        }

        if (rounds.AfterRoundCap)
        {
            SetToolLimit(workspace);
        }

        if (parsed is null)
        {
            workspace.KeepReply();
            return ended(ConsultOutcomeKind.Failed, "Invalid response: could not parse orders", null, run.Counts);
        }

        var replyGates = new ReplyGates(prompt.Flags.OrdersEnabled, prompt.Flags.MemoryEnabled, inBattle) { SeenMessageIds = prompt.ShownMessageIds };
        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, parsed.Value.Item1, parsed.Value.Item2, replyGates);
        ReplyOutcome outcome = ReplyOrders.Build(workspace, parsed.Value.Item1, parsed.Value.Item2, choices, replyGates);
        if (!inBattle)
        {
            ReplyOrders.StoreConsultedPlan(workspace, outcome);
        }

        workspace.KeepReply();
        LogApplied(workspace, parsed.Value.Item2, outcome);

        // The reference counts the subscriptions that an applied answer sets as uses of the group events (toolInvocationCounts['events']). It is not a tool group of the registry, so it is added to the counts here and only for an answer that was applied.
        run.Counts[EventsGroup] = choices.StoredSubscriptions;
        for (int stored = 0; stored < choices.StoredSubscriptions; stored++)
        {
            figures.Telemetry.ToolUsed(EventsGroup);
        }

        return ended(ConsultOutcomeKind.Finished, null, outcome, run.Counts);
    }

    /// <summary>Logs what a reply was turned into.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a reader of the log how much of a reply was played and why the rest was not. The counts include the moves and attacks of standing orders. It logs counts and fixed words only, because a reason can quote the model.</para>
    /// <para>When to use: Once for each finished consultation.</para>
    /// <para>Expected outcome: Two info lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="effects">What applying the reply's rows gave.</param>
    /// <param name="outcome">The orders that passed and the reasons for the rest.</param>
    private static void LogApplied(ConsultWorkspace workspace, ReplyRowEffects effects, ReplyOutcome outcome)
    {
        OrderSet orders = outcome.Orders;
        int turn = workspace.View.State.TurnNumber;
        int air = orders.AirStrikes.Length + orders.Ferries.Length + orders.AirDrops.Length;
        GameLog.Info("Orders of {0} on turn {1}: {2} moves, {3} ranged attacks, {4} air orders, {5} missiles, {6} boardings, {7} standing order rows, {8} production rows", workspace.Seat, turn, orders.Moves.Length, orders.RangedAttacks.Length, air, orders.MissileLaunches.Length, orders.Boardings.Length, effects.AppliedStandingOrderCount, effects.ProductionAppliedCount);
        GameLog.Info("Rows of {0} on turn {1}: {2} refused ({3}), {4} already there, {5} turned into marches", workspace.Seat, turn, outcome.DropReasons.Length, RefusalCounts.Text(outcome.DropReasons), outcome.HeldReasons.Length, outcome.ConvertedToMarch.Length);
    }

    /// <summary>Names the kind of an ended consultation from its error text.</summary>
    /// <remarks>
    /// <para>Purpose: The rounds report a failure as a text, as in the reference, and the result also carries a kind.</para>
    /// <para>When to use: When the rounds ended with an error.</para>
    /// <para>Expected outcome: Canceled or wall clock for the two fixed texts, and failed for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The error text.</param>
    private static ConsultOutcomeKind KindOf(string error) => error switch
    {
        CancelledText => ConsultOutcomeKind.Cancelled,
        WallClockText => ConsultOutcomeKind.WallClock,
        _ => ConsultOutcomeKind.Failed,
    };

    /// <summary>Reads a reply and applies its rows.</summary>
    /// <remarks>
    /// <para>Purpose: Rows take effect in the workspace as they are read, so a repair starts from what the first reply already changed, as in the reference.</para>
    /// <para>When to use: For the final reply, and for its repair.</para>
    /// <para>Expected outcome: The reply and what its rows gave, or null when the text holds no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="context">The codes and units the rows are read against.</param>
    /// <param name="content">The text of the reply.</param>
    private static (ParsedReply, ReplyRowEffects)? Read(ConsultWorkspace workspace, ReplyContext context, string content)
    {
        ParsedReply? reply = ReplyReader.Read(content, context);
        return reply is null ? null : (reply, ReplyApplication.ApplyRows(workspace, reply, context));
    }

    /// <summary>Keeps the hold-fire choice of the first reply.</summary>
    /// <remarks>
    /// <para>Purpose: A repair that only restates the orders would otherwise drop a choice the commander made.</para>
    /// <para>When to use: When a repaired reply replaces one whose rows were all refused.</para>
    /// <para>Expected outcome: The repaired reply, with the earlier choice when it has none of its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The first reply.</param>
    /// <param name="repaired">The repaired reply.</param>
    private static ParsedReply KeepEarlierHold(ParsedReply first, ParsedReply repaired) =>
        repaired.HoldChoice is null && first.HoldChoice is not null ? repaired with { HoldChoice = first.HoldChoice } : repaired;

    /// <summary>Remembers that the tool rounds ran out.</summary>
    /// <remarks>
    /// <para>Purpose: The next briefing tells the commander about it.</para>
    /// <para>When to use: When the round limit was reached, with or without final orders.</para>
    /// <para>Expected outcome: The flag is set in the seat's memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    private static void SetToolLimit(ConsultWorkspace workspace) =>
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { ToolLimitExceeded = true } }));

    /// <summary>Decides which parts the answer may hold.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no aircraft, ships or missiles is not offered their rows.</para>
    /// <para>When to use: Before the schema of the answer is written.</para>
    /// <para>Expected outcome: The gates for the prompt, the schema and the repair request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="flags">Which tool groups are on.</param>
    /// <param name="agreementDecisions">Whether the answer may carry decisions about agreements.</param>
    private static EnvelopeGates GatesOf(ConsultWorkspace workspace, ToolFlags flags, bool agreementDecisions)
    {
        if (workspace.Battle is { } battle)
        {
            ImmutableArray<Battles.SubUnit> mine = [.. battle.Battle.SubUnits.Where(unit => unit.Owner == battle.Own)];
            return new EnvelopeGates(mine.Any(unit => unit.Type == UnitType.Air), flags.MemoryEnabled, flags.ProductionEnabled)
            {
                Battle = true,
                IncludeStandingOrderActions = false,
                IncludeNavalActions = mine.Any(unit => unit.Type == UnitType.Naval),
                IncludeExitBattle = Battles.BattleExitRule.MayOffer(battle.Context.State, battle.Battle, battle.Own),
            };
        }

        ImmutableArray<MatchUnit> own = [.. workspace.View.Units.Where(unit => unit.Owner.Seat == workspace.Seat)];
        return EnvelopeContract.GatesFor(flags, own.Any(unit => unit.Type == UnitType.Air), own.Any(unit => unit.Type == UnitType.Naval), own.Any(unit => unit.Type == UnitType.Missile), agreementDecisions);
    }

    /// <summary>What one consultation collects while it runs.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the telemetry and the usage, and the tool counts once the run exists, so a consultation that is cancelled by an exception still reports the groups it used, as the reference does.</para>
    /// <para>When to use: One for each call of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Counts is null until the prompt is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Telemetry">Collects the rounds, fallbacks and lines.</param>
    /// <param name="Usage">Collects the tokens and cost.</param>
    private sealed record Figures(ConsultTelemetry Telemetry, ConsultUsage Usage)
    {
        /// <summary>The uses of each tool group so far.</summary>
        /// <remarks>
        /// <para>Purpose: Read when the consultation ends by an exception.</para>
        /// <para>When to use: Set when the run is made.</para>
        /// <para>Expected outcome: The live counts of the run, or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public IReadOnlyDictionary<string, int>? Counts { get; set; }
    }
}
