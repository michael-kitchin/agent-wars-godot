using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;

namespace AgentWars.Host.Sessions;

/// <summary>Decides which side statistics a client may see.</summary>
/// <remarks>
/// <para>Purpose: The one place that filters the statistics. During a match another human's numbers stay hidden, and the AI sides' numbers are shown, because the player sees what the reference's charts show. An observer sees every side. When the match ends, everyone sees everything.</para>
/// <para>When to use: By <see cref="StatisticsFeed"/>, for each client.</para>
/// <para>Expected outcome: A history that holds no record of a hidden side, and no capture taken by one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StatisticsVisibility
{
    /// <summary>Filters the statistics for one client.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hidden human's numbers on the host. A knocked-out human that does not observe keeps its seat's filter until the end.</para>
    /// <para>When to use: Before each send.</para>
    /// <para>Expected outcome: The whole history for an observer or after the end, and otherwise the records of the AI sides and of the client's own seat. A capture is kept when its taker is such a side.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="own">The seat that the client holds, or null.</param>
    /// <param name="observer">Whether the client observes.</param>
    /// <returns>The records the client may see.</returns>
    public static StatisticsHistory For(MatchState state, SeatId? own, bool observer)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (observer || state.Phase == MatchPhase.Ended)
        {
            return state.Statistics;
        }

        HashSet<SeatId> visible = [.. state.Seats.Where(seat => seat.Kind == SeatKind.Ai || seat.Id == own).Select(seat => seat.Id)];
        return new StatisticsHistory
        {
            Sides = [.. state.Statistics.Sides.Where(row => visible.Contains(row.Seat))],
            Taken = [.. state.Statistics.Taken.Where(row => visible.Contains(row.By))],
        };
    }
}
