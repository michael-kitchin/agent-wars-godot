using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the client's store of side statistics.</summary>
/// <remarks>
/// <para>Purpose: Checks that updates merge by key whatever their order and that a restart empties the store.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StatisticsRecordTests
{
    /// <summary>A restart and a merge.</summary>
    /// <remarks>
    /// <para>Purpose: A later record wins for its key, and a restart drops what came before.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The merged store holds the later record, and the restarted store holds only the new part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUpdateMergesByKeyAndARestartEmptiesTheStore()
    {
        StatisticsHistory first = new() { Sides = [ChartsTestData.Row(1, 1), ChartsTestData.Row(1, 2)] };
        StatisticsHistory changed = new() { Sides = [ChartsTestData.Row(1, 2) with { Hexes = 99 }], Taken = [new HexesTaken(2, new SeatId(1), new SeatId(2), 3)] };

        StatisticsRecord merged = StatisticsRecord.Empty.Apply(true, first).Apply(false, changed);
        StatisticsRecord restarted = merged.Apply(true, new StatisticsHistory { Sides = [ChartsTestData.Row(5, 1)] });

        Assert.Equal([11, 99], merged.History.Sides.Select(row => row.Hexes).Order());
        Assert.Single(merged.History.Taken);
        Assert.Equal([5], restarted.History.Sides.Select(row => row.TurnNumber));
        Assert.Empty(restarted.History.Taken);
    }

    /// <summary>The order of updates.</summary>
    /// <remarks>
    /// <para>Purpose: Updates may arrive in any order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two orders give the same store.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOrderOfPartsDoesNotMatter()
    {
        StatisticsHistory one = new() { Sides = [ChartsTestData.Row(1, 1)] };
        StatisticsHistory two = new() { Sides = [ChartsTestData.Row(2, 1)] };

        StatisticsRecord forward = StatisticsRecord.Empty.Apply(false, one).Apply(false, two);
        StatisticsRecord backward = StatisticsRecord.Empty.Apply(false, two).Apply(false, one);

        Assert.Equal(forward.History.Sides, backward.History.Sides);
    }
}
