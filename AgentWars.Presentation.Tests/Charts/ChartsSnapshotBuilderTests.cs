using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the snapshot that every chart reads.</summary>
/// <remarks>
/// <para>Purpose: Checks the turn shift for stances and postures, the opening postures, the difference between "not recorded" and no entry, which seats are line-chart sides, and when a turn's captures are known.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChartsSnapshotBuilderTests
{
    /// <summary>The first AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 2, which reports stances and postures in the cases.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Two = new(2);

    /// <summary>The second AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 3, the subject of seat 2's stance and the loser of its capture.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Three = new(3);

    /// <summary>Makes a client's statistics record from some side rows.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rows as a restart, as the first part a client receives.</para>
    /// <para>When to use: For the statistics passed to the builder.</para>
    /// <para>Expected outcome: A record that holds the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The side rows.</param>
    private static StatisticsRecord Statistics(params SideStatistics[] rows) => StatisticsRecord.Empty.Apply(true, new StatisticsHistory { Sides = [.. rows] });

    /// <summary>Makes a client's relations record from a history.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the history as a restart, as the first part a client receives.</para>
    /// <para>When to use: For the relations passed to the builder.</para>
    /// <para>Expected outcome: A record that holds the history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="history">The relations history.</param>
    private static RelationsRecord Relations(RelationsHistory history) => RelationsRecord.Empty.Apply(true, history);

    /// <summary>The turn shift.</summary>
    /// <remarks>
    /// <para>Purpose: The relations history keeps the turn that ended, so column T shows the entries of turn T − 1.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Turn 3 shows the stance and posture of turn 2, and turn 1 shows none of the stances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StancesAndPosturesOfTheTurnBeforeShowInTheColumn()
    {
        RelationsHistory history = new()
        {
            Stances = [new StanceEntry(Two, Three, 2, Stance.Wary, 2)],
            Postures = [new PostureEntry(Two, 2, Posture.Maritime, true, true), new PostureEntry(Two, 3, Posture.Blitz, true, true)],
        };

        ChartsSnapshot snapshot = ChartsSnapshotBuilder.Build(ChartsTestData.Seats("HAA"), Statistics(ChartsTestData.Row(1, 1), ChartsTestData.Row(2, 1), ChartsTestData.Row(3, 1)), Relations(history), 3);

        Assert.Equal([1, 2, 3], snapshot.Turns.Select(turn => turn.TurnNumber));
        Assert.Empty(snapshot.Turns[0].Stances);
        Assert.Empty(snapshot.Turns[1].Stances);
        Assert.Equal(Stance.Wary, Assert.Single(snapshot.Turns[2].Stances).Stance);
        Assert.Equal(Posture.Maritime, Assert.Single(snapshot.Turns[2].Postures!.Value).Posture);
    }

    /// <summary>The opening postures.</summary>
    /// <remarks>
    /// <para>Purpose: The first column shows the default posture the host records at turn 0.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Column 1 holds the turn-0 posture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpeningPosturesShowInColumnOne()
    {
        RelationsHistory history = new() { Postures = [new PostureEntry(Two, 0, Posture.Overland, false, false)] };

        ChartsSnapshot snapshot = ChartsSnapshotBuilder.Build(ChartsTestData.Seats("HA"), Statistics(ChartsTestData.Row(1, 1)), Relations(history), 1);

        Assert.Equal(Posture.Overland, Assert.Single(snapshot.Turns[0].Postures!.Value).Posture);
    }

    /// <summary>A turn with no posture entry.</summary>
    /// <remarks>
    /// <para>Purpose: A live turn with no entry is an empty list, which reads "out of the match" or "no report". Only a turn that the caller names has no list at all, which reads "not recorded".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An empty list, or null for a named turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithNoPostureEntryIsAnEmptyListUnlessItIsNamedAsUnrecorded()
    {
        StatisticsRecord statistics = Statistics(ChartsTestData.Row(1, 1), ChartsTestData.Row(2, 1));

        ChartsSnapshot live = ChartsSnapshotBuilder.Build(ChartsTestData.Seats("HA"), statistics, RelationsRecord.Empty, 2);
        ChartsSnapshot recorded = ChartsSnapshotBuilder.Build(ChartsTestData.Seats("HA"), statistics, RelationsRecord.Empty, 2, new HashSet<int> { 2 });

        Assert.All(live.Turns, turn => Assert.Empty(turn.Postures!.Value));
        Assert.Equal([false, true], recorded.Turns.Select(turn => turn.Postures is null));
    }

    /// <summary>A seat with no records.</summary>
    /// <remarks>
    /// <para>Purpose: A hidden human is still a seat, so the stacks and dropdowns can name it, but it is not a line-chart side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three seats and records of two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithNoRecordsIsASeatButHasNoSide()
    {
        ChartsSnapshot snapshot = ChartsSnapshotBuilder.Build(ChartsTestData.Seats("HHA"), Statistics(ChartsTestData.Row(1, 1), ChartsTestData.Row(1, 3)), RelationsRecord.Empty, 1);

        Assert.Equal(3, snapshot.Seats.Length);
        Assert.Equal([1, 3], snapshot.Turns[0].Sides.Select(side => side.Seat.Number));
    }

    /// <summary>When captures are known.</summary>
    /// <remarks>
    /// <para>Purpose: The recorder fills the losses and the captures from the same comparison.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Known only for the turn whose records have losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnsHexesTakenAreKnownOnlyWhenItsLossesAre()
    {
        StatisticsRecord statistics = StatisticsRecord.Empty.Apply(true, new StatisticsHistory
        {
            Sides = [ChartsTestData.Row(1, 2, null), ChartsTestData.Row(2, 2, 1)],
            Taken = [new HexesTaken(2, Two, Three, 4)],
        });

        ChartsSnapshot snapshot = ChartsSnapshotBuilder.Build(ChartsTestData.Seats("HAA"), statistics, RelationsRecord.Empty, 2);

        Assert.Equal([false, true], snapshot.Turns.Select(turn => turn.TakenKnown));
        Assert.Equal(4, Assert.Single(snapshot.Turns[1].Taken).Hexes);
    }
}
