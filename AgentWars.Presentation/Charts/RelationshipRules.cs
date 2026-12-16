using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Core.Relations;

namespace AgentWars.Presentation.Charts;

/// <summary>The rules of the relationship stacks and the stance strip.</summary>
/// <remarks>
/// <para>Purpose: Ports relationshipSubjectSeatIds, relationshipRows, relationshipStrip and spokePositions of the reference. Only AI commanders report, and each reports on every other side.</para>
/// <para>When to use: By the charts dialog.</para>
/// <para>Expected outcome: Pure functions of a snapshot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RelationshipRules
{
    /// <summary>How many turns a report may be behind before it counts as old.</summary>
    /// <remarks>
    /// <para>Purpose: The age rule of a row.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int OldAfterTurns = 3;

    /// <summary>How many turns the hexes taken are summed over.</summary>
    /// <remarks>
    /// <para>Purpose: The window of the "Taken" column.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int HexesTakenWindowTurns = 5;

    /// <summary>The commanders that report on a side.</summary>
    /// <remarks>
    /// <para>Purpose: The AI seats other than the subject, in side order.</para>
    /// <para>When to use: By the rows and the strip.</para>
    /// <para>Expected outcome: The seat numbers' order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="subject">The side reported on.</param>
    /// <returns>The reporters.</returns>
    public static ImmutableArray<SeatId> Reporters(ChartsSnapshot snapshot, SeatId subject)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return [.. snapshot.Seats.Where(seat => seat.IsAi && seat.Seat != subject).OrderBy(seat => seat.Seat.Number).Select(seat => seat.Seat)];
    }

    /// <summary>The sides that at least one commander reports on.</summary>
    /// <remarks>
    /// <para>Purpose: One relationship stack for each.</para>
    /// <para>When to use: When the dialog builds its stacks and its dropdown.</para>
    /// <para>Expected outcome: Every seat when there are two AI seats, and otherwise the sides other than the one AI seat. None without an AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The subjects in side order.</returns>
    public static ImmutableArray<SeatId> Subjects(ChartsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return [.. snapshot.Seats.OrderBy(seat => seat.Seat.Number).Select(seat => seat.Seat).Where(seat => !Reporters(snapshot, seat).IsEmpty)];
    }

    /// <summary>Builds the rows of one stack.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each reporter's stance, scores and captures from the latest recorded turn. A report is fresh when the turn before the latest, minus its own turn, is at most three. Hexes taken are summed over the last five turns whose captures are known, and are null when none is.</para>
    /// <para>When to use: When a stack draws.</para>
    /// <para>Expected outcome: One row for each reporter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="subject">The side reported on.</param>
    /// <returns>The rows.</returns>
    public static ImmutableArray<RelationshipRow> Rows(ChartsSnapshot snapshot, SeatId subject)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ChartTurn? last = snapshot.Turns.IsDefaultOrEmpty ? null : snapshot.Turns[^1];
        int lastTurn = last?.TurnNumber ?? snapshot.CurrentTurn;
        return
        [
            .. Reporters(snapshot, subject).Select(reporter =>
            {
                StanceEntry? report = last?.Stances.FirstOrDefault(entry => entry.Seat == reporter && entry.Toward == subject);
                bool fresh = report is not null && lastTurn - 1 - report.ReportedTurn <= OldAfterTurns;
                return new RelationshipRow
                {
                    Reporter = reporter,
                    Stance = report?.Stance,
                    Trust = report?.Trust,
                    Threat = report?.Threat,
                    HexesTaken = HexesTakenInWindow(snapshot, lastTurn, reporter, subject),
                    ReportedTurn = report?.ReportedTurn,
                    Age = report is null ? ReportAge.None : fresh ? ReportAge.Fresh : ReportAge.Old,
                };
            }),
        ];
    }

    /// <summary>Builds the stance strip of one subject.</summary>
    /// <remarks>
    /// <para>Purpose: A row for each commander, a cell for each recorded turn. A cell counts as reported this turn when the report is newer than the previous cell's. In the first column a report one turn behind counts, because it was made at the end of the turn before.</para>
    /// <para>When to use: When the strip draws.</para>
    /// <para>Expected outcome: A strip with as many cells in a row as there are turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="subject">The side reported on.</param>
    /// <returns>The strip.</returns>
    public static StanceStrip Strip(ChartsSnapshot snapshot, SeatId subject)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new StanceStrip(
            [.. snapshot.Turns.Select(turn => turn.TurnNumber)],
            [
                .. Reporters(snapshot, subject).Select(reporter => new StanceStripRow(reporter, [.. snapshot.Turns.Select((turn, index) => Cell(snapshot, index, reporter, subject))])),
            ]);
    }

    /// <summary>Places the reporters on a ring.</summary>
    /// <remarks>
    /// <para>Purpose: The first reporter sits straight up, and the rest follow clockwise.</para>
    /// <para>When to use: When a spoke graph draws.</para>
    /// <para>Expected outcome: One point for each reporter, with y growing downward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">How many reporters.</param>
    /// <param name="radius">The radius of the ring.</param>
    /// <returns>The points.</returns>
    public static ImmutableArray<SpokePoint> SpokePositions(int count, double radius) =>
        [.. Enumerable.Range(0, Math.Max(0, count)).Select(index => new SpokePoint(radius * Math.Cos(-Math.PI / 2 + 2 * Math.PI * index / count), radius * Math.Sin(-Math.PI / 2 + 2 * Math.PI * index / count)))];

    /// <summary>Builds one cell of the strip.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reported-this-turn rule.</para>
    /// <para>When to use: By <see cref="Strip"/>.</para>
    /// <para>Expected outcome: An empty cell when there is no report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StanceStripCell Cell(ChartsSnapshot snapshot, int index, SeatId reporter, SeatId subject)
    {
        StanceEntry? report = Report(snapshot.Turns[index], reporter, subject);
        if (report is null)
        {
            return new StanceStripCell(null, false);
        }

        StanceEntry? previous = index > 0 ? Report(snapshot.Turns[index - 1], reporter, subject) : null;
        bool reportedThisTurn = index == 0 ? report.ReportedTurn >= snapshot.Turns[index].TurnNumber - 1 : previous is null || report.ReportedTurn > previous.ReportedTurn;
        return new StanceStripCell(report.Stance, reportedThisTurn);
    }

    /// <summary>Finds a commander's report on a side in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: One lookup.</para>
    /// <para>When to use: By <see cref="Cell"/>.</para>
    /// <para>Expected outcome: The entry, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static StanceEntry? Report(ChartTurn turn, SeatId reporter, SeatId subject) =>
        turn.Stances.FirstOrDefault(entry => entry.Seat == reporter && entry.Toward == subject);

    /// <summary>Sums the hexes one side took from another in the window.</summary>
    /// <remarks>
    /// <para>Purpose: The "Taken" column.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: Null when no turn of the window has known captures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int? HexesTakenInWindow(ChartsSnapshot snapshot, int lastTurn, SeatId reporter, SeatId subject)
    {
        ChartTurn[] known = [.. snapshot.Turns.Where(turn => turn.TurnNumber > lastTurn - HexesTakenWindowTurns && turn.TakenKnown)];
        return known.Length == 0 ? null : known.Sum(turn => turn.Taken.Where(entry => entry.By == reporter && entry.From == subject).Sum(entry => entry.Hexes));
    }
}
