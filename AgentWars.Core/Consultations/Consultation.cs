using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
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
public sealed class Consultation(IModelCalls calls, TimeProvider? time = null, Random? jitter = null)
{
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

    /// <summary>The reason of a canceled consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: Set as the error of a canceled consultation.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CancelledText = "Cancelled";

    /// <summary>Runs one consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Gets orders for the workspace's seat.</para>
    /// <para>When to use: Once for each consultation, on a workspace made by <see cref="ConsultPreparation"/>.</para>
    /// <para>Expected outcome: A finished result with the outcome applied to the workspace, a budget result with no orders, or a failure.</para>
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
        var telemetry = new ConsultTelemetry();
        var usage = new ConsultUsage();
        ImmutableDictionary<string, int> counts = ToolGroups.Registry.ToImmutableDictionary(group => group.Id, _ => 0, StringComparer.Ordinal);
        ConsultResult Ended(ConsultOutcomeKind kind, string? error, ReplyOutcome? outcome = null, IReadOnlyDictionary<string, int>? used = null)
        {
            GameLog.Info("Consultation of {0} on turn {1} ended as {2} after {3} rounds, {4} input and {5} output tokens", workspace.Seat, workspace.View.State.TurnNumber, kind, telemetry.ToolRounds, usage.InputTokens, usage.OutputTokens);
            return new ConsultResult { Kind = kind, Error = error, Outcome = outcome, ToolCounts = used is null ? counts : used.ToImmutableDictionary(StringComparer.Ordinal), Usage = usage, Telemetry = telemetry };
        }

        try
        {
            return await RunCoreAsync(workspace, model, settings, telemetry, usage, Ended, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return Ended(ConsultOutcomeKind.Cancelled, CancelledText);
        }
#pragma warning disable CA1031 // A consultation must end as a failed result, whatever went wrong inside it.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} failed", workspace.Seat);
            return Ended(ConsultOutcomeKind.Failed, "The consultation failed unexpectedly.");
        }
    }

    private async Task<ConsultResult> RunCoreAsync(ConsultWorkspace workspace, SeatModel model, ConsultSettings settings, ConsultTelemetry telemetry, ConsultUsage usage, Func<ConsultOutcomeKind, string?, ReplyOutcome?, IReadOnlyDictionary<string, int>?, ConsultResult> ended, CancellationToken cancellationToken)
    {
        ModelFacts facts = calls.FactsOf(model);
        ConsultSettings used = settings with
        {
            StructuredOutputs = facts.Profile.StructuredOutputs && !facts.StructuredOutputsRejected,
            JoinSituation = facts.JoinSituation,
            ToolCalling = facts.Profile.ToolCalling,
        };
        ConsultMessages prompt = ConsultPrompt.Build(workspace, used);
        EnvelopeGates gates = GatesOf(workspace, prompt.Flags);
        var setup = new ConsultSetup
        {
            Calls = calls,
            Time = time ?? TimeProvider.System,
            Jitter = jitter ?? Random.Shared,
            Workspace = workspace,
            Model = model,
            Facts = facts,
            Gates = gates,
            ResponseFormat = AnswerSchema.ResponseFormat(gates),
            Telemetry = telemetry,
            Usage = usage,
        };
        var run = new ConsultRun(setup, prompt);
        RoundsResult rounds = await run.LoopAsync(cancellationToken).ConfigureAwait(false);
        if (rounds.Error is not null || cancellationToken.IsCancellationRequested)
        {
            return ended(KindOf(rounds.Error ?? CancelledText), rounds.Error ?? CancelledText, null, run.Counts);
        }

        if (rounds.Exhausted)
        {
            SetToolLimit(workspace);
            ConsultationMarks.Mark(workspace, null, string.Empty);
            return ended(ConsultOutcomeKind.BudgetExceeded, null, null, run.Counts);
        }

        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, false, prompt.Flags.ProductionEnabled);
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
            return ended(ConsultOutcomeKind.Cancelled, CancelledText, null, run.Counts);
        }

        if (rounds.AfterRoundCap)
        {
            SetToolLimit(workspace);
        }

        if (parsed is null)
        {
            return ended(ConsultOutcomeKind.Failed, "Invalid response: could not parse orders", null, run.Counts);
        }

        var replyGates = new ReplyGates(prompt.Flags.OrdersEnabled, prompt.Flags.MemoryEnabled, false);
        ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, parsed.Value.Item1, parsed.Value.Item2, replyGates);
        ReplyOutcome outcome = ReplyOrders.Build(workspace, parsed.Value.Item1, parsed.Value.Item2, choices, replyGates);
        ReplyOrders.StoreConsultedPlan(workspace, outcome);
        return ended(ConsultOutcomeKind.Finished, null, outcome, run.Counts);
    }

    private static ConsultOutcomeKind KindOf(string error) => error switch
    {
        CancelledText => ConsultOutcomeKind.Cancelled,
        WallClockText => ConsultOutcomeKind.WallClock,
        _ => ConsultOutcomeKind.Failed,
    };

    private static (ParsedReply, ReplyRowEffects)? Read(ConsultWorkspace workspace, ReplyContext context, string content)
    {
        ParsedReply? reply = ReplyReader.Read(content, context);
        return reply is null ? null : (reply, ReplyApplication.ApplyRows(workspace, reply, context));
    }

    private static ParsedReply KeepEarlierHold(ParsedReply first, ParsedReply repaired) =>
        repaired.HoldChoice is null && first.HoldChoice is not null ? repaired with { HoldChoice = first.HoldChoice } : repaired;

    private static void SetToolLimit(ConsultWorkspace workspace) =>
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { ToolLimitExceeded = true } }));

    private static EnvelopeGates GatesOf(ConsultWorkspace workspace, ToolFlags flags)
    {
        ImmutableArray<MatchUnit> own = [.. workspace.View.Units.Where(unit => unit.Owner.Seat == workspace.Seat)];
        return EnvelopeContract.GatesFor(flags, own.Any(unit => unit.Type == UnitType.Air), own.Any(unit => unit.Type == UnitType.Naval), own.Any(unit => unit.Type == UnitType.Missile));
    }
}
