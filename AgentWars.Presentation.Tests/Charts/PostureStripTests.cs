using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the posture strip rules and words.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's postureStrip.test.ts. Seat 1 is the human, seat 2 Iberia and seat 3 Levant, who is out on turn 7. The reference's cases on invalid stored entries do not apply, because the port holds typed entries.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PostureStripTests
{
    /// <summary>Makes a snapshot with one human and two AI sides, the second knocked out at turn 7.</summary>
    /// <remarks>
    /// <para>Purpose: The posture strip reads only the seats and the turns' postures.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A snapshot whose current turn is 9, with no agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The turns.</param>
    private static ChartsSnapshot Snapshot(params ChartTurn[] turns) => new(
        [.. ChartsTestData.Seats("HAA").Select(seat => seat.Seat.Number == 3 ? seat with { OutTurn = 7 } : seat)],
        [.. turns],
        9,
        []);

    /// <summary>Makes a turn that holds only its postures.</summary>
    /// <remarks>
    /// <para>Purpose: The strip cases need no numbers, stances or captures.</para>
    /// <para>When to use: Inside <see cref="Snapshot"/>.</para>
    /// <para>Expected outcome: The turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn number.</param>
    /// <param name="postures">The postures, or null for a turn that has no posture list.</param>
    private static ChartTurn Turn(int turn, ImmutableArray<PostureEntry>? postures) => new(turn, [], [], [], false, postures);

    /// <summary>Reference: turns without a posture list are not recorded.</summary>
    /// <remarks>
    /// <para>Purpose: A recording without postures.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No cell is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TurnsWithoutAPostureListAreNotRecorded() =>
        Assert.All(PostureStrips.Build(Snapshot(Turn(5, null), Turn(6, null))).Rows, row => Assert.Equal([false, false], row.Cells.Select(cell => cell.Recorded)));

    /// <summary>Reference: rows are the AI seats in seat order, and a side with no entry has the no-report cell.</summary>
    /// <remarks>
    /// <para>Purpose: Rows and cells.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seats 2 and 3, and a recorded empty cell for the side with no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsAreTheAiSeatsInSeatOrderAndASideWithNoEntryHasTheNoReportCell()
    {
        PostureStripData strip = PostureStrips.Build(Snapshot(Turn(5, [new PostureEntry(new SeatId(2), 5, Posture.Overland, true, true)]), Turn(6, [])));

        Assert.Equal([2, 3], strip.Rows.Select(row => row.Seat.Number));
        Assert.Equal([5, 6], strip.Turns);
        Assert.Equal(new PostureStripCell(true, Posture.Overland, true, true), strip.Rows[0].Cells[0]);
        Assert.Equal(new PostureStripCell(true, null, false, false), strip.Rows[1].Cells[0]);
    }

    /// <summary>Reference: a seat out on turn 7 reads out of the match afterwards and no report before.</summary>
    /// <remarks>
    /// <para>Purpose: The knocked-out wording.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatOutOnTurnSevenReadsOutOfTheMatchAfterwards()
    {
        PostureStripCell cell = PostureStrips.Build(Snapshot(Turn(6, []))).Rows[1].Cells[0];

        Assert.Equal("Levant: no report", PostureStrips.CellTooltip("Levant", cell, 7, 6));
        Assert.Equal("Levant: out of the match", PostureStrips.CellTooltip("Levant", cell, 7, 8));
    }

    /// <summary>Reference: tooltip lines use the specified wording.</summary>
    /// <remarks>
    /// <para>Purpose: The sentences.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The five sentences of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TooltipLinesUseTheSpecifiedWording()
    {
        Assert.Equal("Iberia: not recorded", PostureStrips.CellTooltip("Iberia", new PostureStripCell(false, null, false, false), null, 5));
        Assert.Equal("Iberia: overland by default, idle", PostureStrips.CellTooltip("Iberia", new PostureStripCell(true, Posture.Overland, false, false), null, 5));
        Assert.Equal("Iberia: overland by default, acting", PostureStrips.CellTooltip("Iberia", new PostureStripCell(true, Posture.Overland, false, true), null, 5));
        Assert.Equal("Iberia: maritime, acting", PostureStrips.CellTooltip("Iberia", new PostureStripCell(true, Posture.Maritime, true, true), null, 5));
        Assert.Equal("Iberia: blitz, idle", PostureStrips.CellTooltip("Iberia", new PostureStripCell(true, Posture.Blitz, true, false), null, 5));
    }
}
