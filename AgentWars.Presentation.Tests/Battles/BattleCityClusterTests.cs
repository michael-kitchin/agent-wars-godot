using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the cluster of blocks on a battle's urban cell.</summary>
/// <remarks>
/// <para>Purpose: Proves that a battle city is many small blocks that leave the coin's place clear.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleCityClusterTests
{
    /// <summary>A cell's blocks ring its middle, stay inside the cell and vary in height.</summary>
    /// <remarks>
    /// <para>Purpose: The coin stands in the middle of a cell, so no block may stand there, and the blocks must not reach a neighboring cell.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Six blocks between 1.5 and 3 units from the middle, with more than one height, none taller than the battle's top.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlocksRingTheMiddleOfTheCell()
    {
        var spot = new HintSpot(new WorldPoint(10.0, -4.0), 0.3, 0.5, 0.02);

        var blocks = BattleCityCluster.Blocks(spot, BattleSamples.Cells[0], HintLevel.High, 0.0);

        Assert.Equal(BattleCityCluster.Count, blocks.Length);
        Assert.All(blocks, block =>
        {
            double away = Math.Sqrt(Math.Pow(block.Point.X - 10.0, 2) + Math.Pow(block.Point.Z + 4.0, 2));
            Assert.InRange(away, 1.5, 3.0);
            Assert.InRange(block.Scale, 0.0, UrbanHeights.BattleTop);
            Assert.Equal(0.02, block.Shade);
        });
        Assert.True(blocks.Select(block => block.Scale).Distinct().Count() > 1);
    }

    /// <summary>All six blocks take the battle hex's turn, and each is a rectangle.</summary>
    [Fact]
    public void BlocksShareTheCityTurn()
    {
        var spot = new HintSpot(new WorldPoint(0.0, 0.0), 0.3, 0.5, 0.0);
        foreach (var cell in BattleSamples.Cells)
        {
            var blocks = BattleCityCluster.Blocks(spot, cell, HintLevel.Medium, 1.25);
            Assert.All(blocks, block =>
            {
                Assert.Equal(1.25, block.Yaw);
                Assert.Equal(1.0, Math.Max(block.StretchX, block.StretchZ));
            });
        }
    }

    /// <summary>The six places stay on the ring, and the hash deals them differently in different cells.</summary>
    /// <remarks>
    /// <para>Purpose: A block and its heap move to another place of the same ring.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same two ring radii in every cell, and at least two deals among the sample cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellsDealTheSameRingDifferently()
    {
        var spot = new HintSpot(new WorldPoint(0.0, 0.0), 0.3, 0.5, 0.0);
        HashSet<string> deals = [];
        foreach (var cell in BattleSamples.Cells)
        {
            var blocks = BattleCityCluster.Blocks(spot, cell, HintLevel.Low, 0.0);
            Assert.All(blocks, block =>
            {
                double away = Math.Sqrt(Math.Pow(block.Point.X, 2) + Math.Pow(block.Point.Z, 2));
                Assert.True(Math.Abs(away - 1.9) < 1e-6 || Math.Abs(away - 2.7) < 1e-6);
            });
            Assert.Equal(BattleCityCluster.Count, blocks.Select(block => block.Point).Distinct().Count());
            deals.Add(string.Join(';', blocks.Select(block => $"{block.Point.X:F3},{block.Point.Z:F3}")));
        }

        Assert.True(deals.Count > 1);
    }
}
