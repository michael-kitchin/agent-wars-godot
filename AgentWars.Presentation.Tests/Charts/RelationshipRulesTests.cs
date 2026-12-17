using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the rules of the relationship stacks and the stance strip.</summary>
/// <remarks>
/// <para>Purpose: Ported case by case from the reference's matchChartSeries.test.ts. Seat 1 is the human, and seats 2 and 3 are the AI sides Iberia and Levant. The reference's snapshot holds each turn's relationships as stored rows, and here each turn holds the stance entries in force, so the cases give each turn its entries.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RelationshipRulesTests
{
    /// <summary>The human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1, the subject of every stance and the loser of every capture.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Human = new(1);

    /// <summary>The first AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 2, whose stance is old by the later turns.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Iberia = new(2);

    /// <summary>The second AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 3, whose stance is fresh and changes.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Levant = new(3);

    /// <summary>Makes a stance with trust 3 and threat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The rows depend on the stance and the turn it was reported, not on the scores.</para>
    /// <para>When to use: Inside the turns of <see cref="Snapshot"/> and the cases.</para>
    /// <para>Expected outcome: The stance entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side that holds the stance.</param>
    /// <param name="toward">The side it is held toward.</param>
    /// <param name="stance">The stance.</param>
    /// <param name="reported">The turn it was reported.</param>
    private static StanceEntry Report(SeatId seat, SeatId toward, Stance stance, int reported) => new(seat, toward, 0, stance, reported) { Trust = 3, Threat = 1 };

    /// <summary>Makes a turn with stances and captures and no numbers or postures.</summary>
    /// <remarks>
    /// <para>Purpose: The relationship rows read only the stances and the captures.</para>
    /// <para>When to use: Inside <see cref="Snapshot"/> and the cases.</para>
    /// <para>Expected outcome: The turn, whose captures are known only when they are given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn number.</param>
    /// <param name="stances">The stances in force.</param>
    /// <param name="taken">The captures, or null when they are not known.</param>
    private static ChartTurn Turn(int turn, StanceEntry[] stances, HexesTaken[]? taken) => new(turn, [], [.. stances], [.. taken ?? []], taken is not null, []);

    /// <summary>Makes a capture of hexes from one side by another.</summary>
    /// <remarks>
    /// <para>Purpose: Reads better than the record's constructor in the turn lists.</para>
    /// <para>When to use: Inside the captures of a turn.</para>
    /// <para>Expected outcome: The capture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="by">The side that took the hexes.</param>
    /// <param name="from">The side that lost them.</param>
    /// <param name="hexes">The number of hexes.</param>
    private static HexesTaken Took(int turn, SeatId by, SeatId from, int hexes) => new(turn, by, from, hexes);

    /// <summary>Makes the reference's four-turn sample of stances and captures toward the human.</summary>
    /// <remarks>
    /// <para>Purpose: Covers fresh, old and changed stances and known, unknown and empty captures in one window.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A snapshot of turns 10 to 13 whose current turn is 14.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChartsSnapshot Snapshot() => new(
        ChartsTestData.Seats("HAA"),
        [
            Turn(10, [Report(Iberia, Human, Stance.Wary, 5)], [Took(10, Iberia, Human, 2)]),
            Turn(11, [Report(Iberia, Human, Stance.Wary, 5), Report(Levant, Human, Stance.Hostile, 10)], null),
            Turn(12, [Report(Iberia, Human, Stance.Wary, 5), Report(Levant, Human, Stance.Hostile, 10)], []),
            Turn(13, [Report(Iberia, Human, Stance.Wary, 5), Report(Levant, Human, Stance.Friendly, 12)], [Took(13, Levant, Human, 3), Took(13, Iberia, Human, 1)]),
        ],
        14,
        []);

    /// <summary>Reference: relationship rows give fresh, old, and none, and sum hexes taken in the window.</summary>
    /// <remarks>
    /// <para>Purpose: The age rule and the window.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsGiveFreshOldAndNoneAndSumHexesTakenInTheWindow()
    {
        ImmutableArray<RelationshipRow> rows = RelationshipRules.Rows(Snapshot(), Human);

        Assert.Equal([(Iberia, ReportAge.Old), (Levant, ReportAge.Fresh)], rows.Select(row => (row.Reporter, row.Age)));
        Assert.Equal(Stance.Friendly, rows[1].Stance);
        Assert.Equal(12, rows[1].ReportedTurn);
        Assert.Equal(3, rows[0].HexesTaken);
        Assert.Equal(3, rows[1].HexesTaken);
        ImmutableArray<RelationshipRow> toIberia = RelationshipRules.Rows(Snapshot(), Iberia);
        RelationshipRow only = Assert.Single(toIberia);
        Assert.Equal((Levant, ReportAge.None, (Stance?)null), (only.Reporter, only.Age, only.Stance));
    }

    /// <summary>Reference: hexes taken is null when every turn in the window is unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Unknown captures are not zero.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexesTakenIsNullWhenEveryTurnInTheWindowIsUnknown()
    {
        ChartsSnapshot unknown = Snapshot() with { Turns = [.. Snapshot().Turns.Select(turn => turn with { TakenKnown = false })] };

        Assert.Null(RelationshipRules.Rows(unknown, Human)[0].HexesTaken);
    }

    /// <summary>Reference: hexes taken ignores turns outside the window.</summary>
    /// <remarks>
    /// <para>Purpose: Only the last five turns count.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1, not 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexesTakenIgnoresTurnsOutsideTheWindow()
    {
        ChartsSnapshot far = Snapshot() with { Turns = [Turn(1, [], [Took(1, Iberia, Human, 9)]), Turn(10, [], [Took(10, Iberia, Human, 1)])] };

        Assert.Equal(1, RelationshipRules.Rows(far, Human)[0].HexesTaken);
    }

    /// <summary>Reference: relationship subjects are the sides at least one commander reports on.</summary>
    /// <remarks>
    /// <para>Purpose: Which stacks the dialog draws.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All three, then only the human with one AI side, then none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SubjectsAreTheSidesAtLeastOneCommanderReportsOn()
    {
        ChartsSnapshot snapshot = Snapshot();

        Assert.Equal([1, 2, 3], RelationshipRules.Subjects(snapshot).Select(seat => seat.Number));
        Assert.Equal([1], RelationshipRules.Subjects(snapshot with { Seats = [.. snapshot.Seats.Where(seat => seat.Seat.Number != 3)] }).Select(seat => seat.Number));
        Assert.Empty(RelationshipRules.Subjects(snapshot with { Seats = [.. snapshot.Seats.Where(seat => !seat.IsAi)] }));
    }

    /// <summary>Reference: the strip marks a report when its turn moves forward.</summary>
    /// <remarks>
    /// <para>Purpose: Lighter cells for an older report.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The cells of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStripMarksAReportWhenItsTurnMovesForwardAndCarriesItAsNotReportedAfter()
    {
        StanceStrip strip = RelationshipRules.Strip(Snapshot(), Human);

        Assert.Equal([10, 11, 12, 13], strip.Turns);
        Assert.Equal([false, false, false, false], strip.Rows[0].Cells.Select(cell => cell.ReportedThisTurn));
        Assert.Equal([null, Stance.Hostile, Stance.Hostile, Stance.Friendly], strip.Rows[1].Cells.Select(cell => cell.Stance));
        Assert.Equal([false, true, false, true], strip.Rows[1].Cells.Select(cell => cell.ReportedThisTurn));
    }

    /// <summary>Reference: the first recorded turn counts a report one turn behind as reported.</summary>
    /// <remarks>
    /// <para>Purpose: The first-turn rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstRecordedTurnCountsAReportOneTurnBehindAsReported()
    {
        ChartsSnapshot first = Snapshot() with { Turns = [Turn(10, [Report(Iberia, Human, Stance.Wary, 9)], null)] };

        Assert.True(RelationshipRules.Strip(first, Human).Rows[0].Cells[0].ReportedThisTurn);
    }

    /// <summary>Reference: spoke positions start straight up and go clockwise.</summary>
    /// <remarks>
    /// <para>Purpose: The ring.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Up, right, down, left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SpokePositionsStartStraightUpAndGoClockwise()
    {
        ImmutableArray<SpokePoint> points = RelationshipRules.SpokePositions(4, 10);
        (double X, double Y)[] expected = [(0, -10), (10, 0), (0, 10), (-10, 0)];

        for (int index = 0; index < 4; index++)
        {
            Assert.True(Math.Abs(points[index].X - expected[index].X) < 0.001, "x " + index);
            Assert.True(Math.Abs(points[index].Y - expected[index].Y) < 0.001, "y " + index);
        }

        Assert.Empty(RelationshipRules.SpokePositions(0, 10));
    }

    /// <summary>The words of the stacks.</summary>
    /// <remarks>
    /// <para>Purpose: The headings, the spoke sentence, the cells and the strip tooltip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reference's wording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWordsOfTheStacksMatchTheReference()
    {
        ImmutableArray<RelationshipRow> rows = RelationshipRules.Rows(Snapshot(), Human);

        Assert.Equal("How they see you", ChartsText.StackHeading("Iberia", true));
        Assert.Equal("How they see Iberia", ChartsText.StackHeading("Iberia", false));
        Assert.Equal("Side 2: wary, trust 3, threat 1, reported turn 5", ChartsText.SpokeSentence("Side 2", rows[0]));
        Assert.Equal("Levant: no report yet", ChartsText.SpokeSentence("Levant", RelationshipRules.Rows(Snapshot(), Iberia)[0]));
        Assert.Equal(["turn 5 (old)", "turn 12"], rows.Select(ChartsText.AsOf));
        Assert.Equal(["3 hexes", "3 hexes"], rows.Select(ChartsText.Taken));
        Assert.Equal("no report", ChartsText.StancePill(RelationshipRules.Rows(Snapshot(), Iberia)[0]));
        (string heading, ImmutableArray<string> lines) = ChartsText.StanceTooltip(RelationshipRules.Strip(Snapshot(), Human), 1, seat => "S" + seat.Number);
        Assert.Equal("Turn 11", heading);
        Assert.Equal(["S2: wary (from an earlier turn)", "S3: hostile (reported this turn)"], lines);
    }
}
