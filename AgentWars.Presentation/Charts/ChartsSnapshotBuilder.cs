using System.Collections.Immutable;
using AgentWars.Core.Statistics;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Charts;

/// <summary>Builds the snapshot that every chart reads.</summary>
/// <remarks>
/// <para>Purpose: The one place where the statistics and the relations history meet. The statistics are keyed by the turn of the frame, and the relations history by the turn that ended, so the stances and postures of turn T − 1 are shown in column T. This is the reference's own timing, because its statistics are written before that turn's talk round.</para>
/// <para>When to use: When the dialog opens and each time statistics arrive.</para>
/// <para>Expected outcome: A snapshot with one turn for each turn that has a side record. A side with no record is a seat but not a line-chart side, which leaves a hidden human out of the charts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartsSnapshotBuilder
{
    /// <summary>Builds a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the two stores by turn.</para>
    /// <para>When to use: When the dialog needs to draw.</para>
    /// <para>Expected outcome: The turns are those of the statistics. A turn's postures are the entries of turn − 1, which may be an empty list. They are null only for a turn in <paramref name="turnsWithoutPostures"/>. A turn's captures are known only when some side's <see cref="SideStatistics.UnitsLost"/> is set.</para>
    /// <para>Exceptions: An argument null exception when a store is missing.</para>
    /// </remarks>
    /// <param name="seats">Every side in side order.</param>
    /// <param name="statistics">The statistics the client holds.</param>
    /// <param name="relations">The relations the client holds.</param>
    /// <param name="currentTurn">The match's current turn.</param>
    /// <param name="turnsWithoutPostures">The turns that have no posture list, which a recording passes, or null.</param>
    /// <returns>The snapshot.</returns>
    public static ChartsSnapshot Build(ImmutableArray<ChartSeat> seats, StatisticsRecord statistics, RelationsRecord relations, int currentTurn, IReadOnlySet<int>? turnsWithoutPostures = null)
    {
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(relations);
        StatisticsHistory history = statistics.History;
        ImmutableArray<ChartTurn> turns =
        [
            .. history.Sides.Select(row => row.TurnNumber).Distinct().Order().Select(turn =>
            {
                ImmutableArray<SideStatistics> sides = [.. history.Sides.Where(row => row.TurnNumber == turn).OrderBy(row => row.Seat.Number)];
                return new ChartTurn(
                    turn,
                    sides,
                    relations.StancesAt(turn - 1),
                    [.. history.Taken.Where(row => row.TurnNumber == turn)],
                    sides.Any(row => row.UnitsLost is not null),
                    turnsWithoutPostures?.Contains(turn) == true ? null : relations.PosturesAt(turn - 1));
            }),
        ];
        return new ChartsSnapshot(seats.IsDefault ? [] : seats, turns, currentTurn, relations.Agreements());
    }
}
