using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>Makes the summary of a finished model run.</summary>
/// <remarks>
/// <para>Purpose: Joins the totals of a run's calls, the result of its consultation and its setting into one summary with no free text.</para>
/// <para>When to use: By <see cref="Commanders.ModelCommander"/>, in the <c>finally</c> of each of its four runs.</para>
/// <para>Expected outcome: Numbers, names and ids only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ConsultSummaries
{
    /// <summary>Makes the summary.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where a summary is put together.</para>
    /// <para>When to use: Once per run.</para>
    /// <para>Expected outcome: The totals come from the run's calls. The attempts and tool counts come from the consultation when it got far enough to have them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="kind">The job.</param>
    /// <param name="place">Where the run happened.</param>
    /// <param name="model">The run's model.</param>
    /// <param name="logged">The run's counted calls.</param>
    /// <param name="end">How the run ended.</param>
    public static ConsultSummary Make(SeatId seat, ConsultKind kind, ConsultPlace place, SeatModel model, LoggedModelCalls logged, ConsultEnd end) =>
        Make(seat, kind, place, model, logged, end, null, ImmutableDictionary<string, int>.Empty);

    /// <summary>Makes the summary of a run that had a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: As <see cref="Make(SeatId, ConsultKind, ConsultPlace, SeatModel, LoggedModelCalls, ConsultEnd)"/>, with the consultation's attempts, tool counts and orders.</para>
    /// <para>When to use: For an orders run or a beat run.</para>
    /// <para>Expected outcome: As above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="kind">The job.</param>
    /// <param name="place">Where the run happened.</param>
    /// <param name="model">The run's model.</param>
    /// <param name="logged">The run's counted calls.</param>
    /// <param name="end">How the run ended.</param>
    /// <param name="result">The consultation's result, or null.</param>
    /// <param name="orders">The orders by kind.</param>
    public static ConsultSummary Make(SeatId seat, ConsultKind kind, ConsultPlace place, SeatModel model, LoggedModelCalls logged, ConsultEnd end, ConsultResult? result, ImmutableDictionary<string, int> orders)
    {
        ConsultUsage usage = logged.Usage;
        int attempts = Math.Max(logged.Calls, result?.Telemetry.Attempts.Length ?? 0);
        return new ConsultSummary(
            seat,
            kind,
            place,
            new ConsultModelFacts(model.Key.Redact(model.ModelId), model.Effort is { } effort ? model.Key.Redact(effort) : null, model.Sort),
            new ConsultSpend { Calls = logged.Calls, Attempts = attempts, TokensIn = usage.InputTokens, TokensOut = usage.OutputTokens, TokensCached = usage.CachedTokens, Cost = usage.Cost, ToolCounts = result?.ToolCounts ?? ImmutableDictionary<string, int>.Empty, OrdersByKind = orders },
            end with { HttpStatus = end.HttpStatus ?? logged.LastFailureStatus });
    }
}
