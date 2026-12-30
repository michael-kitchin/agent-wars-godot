using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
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
    /// <summary>The battle's surface, grid and view.</summary>
    private static (MapSurface Surface, StreetLattice Grid) Ground()
    {
        MapSurface surface = BattleSamples.LocalSurface();
        return (surface, StreetLattice.ForBattle(surface.Frame, BattleSamples.View(1)));
    }

    /// <summary>A cell takes half as many blocks again or twice as many, in street squares clear of its middle and apart.</summary>
    [Theory]
    [InlineData(HintLevel.Low, 9)]
    [InlineData(HintLevel.Medium, 12)]
    [InlineData(HintLevel.High, 12)]
    public void CellsTakeMoreBlocksByLevelInTheirSquares(HintLevel level, int expected)
    {
        (MapSurface surface, StreetLattice grid) = Ground();
        foreach (HexCell cell in BattleSamples.Cells)
        {
            ImmutableArray<WorldPoint> squares = BattleCityCluster.Squares(surface, grid, cell, level);
            ImmutableArray<HintSpot> blocks = BattleCityCluster.Blocks(grid, cell, level, squares);
            WorldPoint middle = surface.Frame.WorldAt(HexGrid.Center(cell));

            Assert.Equal(expected, blocks.Length);
            Assert.Equal(squares, BattleCityCluster.Squares(surface, grid, cell, level));
            Assert.Equal(expected, squares.Distinct().Count());
            Assert.All(blocks, block =>
            {
                Assert.True(Math.Sqrt(Math.Pow(block.Point.X - middle.X, 2) + Math.Pow(block.Point.Z - middle.Z, 2)) >= BattleCityCluster.ClearRadius);
                (double u, double v) = grid.GridOf(block.Point);
                Assert.Equal(0.5, u - Math.Floor(u), 6);
                Assert.Equal(0.5, v - Math.Floor(v), 6);
                Assert.Equal(grid.Yaw, block.Yaw);
                Assert.Equal(1.0, Math.Max(block.StretchX, block.StretchZ));
                Assert.True(HintKinds.BlockWidth * HintKinds.BattleBlockScale * block.Width <= (StreetSizes.BlockFit * grid.Spacing) + 1e-9);
                Assert.InRange(block.Scale, 0.0, UrbanHeights.BattleTop);
            });
        }
    }

    /// <summary>The blocks of the cell's level keep its height band, and every added block is low and not stepped.</summary>
    [Fact]
    public void AddedBlocksAreLow()
    {
        (MapSurface surface, StreetLattice grid) = Ground();
        HexCell cell = BattleSamples.Cells[0];
        ImmutableArray<HintSpot> blocks = BattleCityCluster.Blocks(grid, cell, HintLevel.High, BattleCityCluster.Squares(surface, grid, cell, HintLevel.High));

        Assert.All(blocks.Take(BattleCityCluster.Count), block => Assert.Equal(HintMeshData.SteppedVariant, block.Variant));
        Assert.All(blocks.Skip(BattleCityCluster.Count), block =>
        {
            Assert.Equal(0, block.Variant);
            Assert.InRange(block.Scale, UrbanHeights.Block(HintLevel.Low, 0.0, UrbanHeights.BattleTop), UrbanHeights.Block(HintLevel.Low, 1.0, UrbanHeights.BattleTop));
        });
        Assert.True(blocks.Select(block => block.Scale).Distinct().Count() > 1);
    }

    /// <summary>A heap lies in each square where a block stood.</summary>
    [Fact]
    public void HeapsLieWhereBlocksStood()
    {
        (MapSurface surface, StreetLattice grid) = Ground();
        HexCell cell = BattleSamples.Cells[1];
        ImmutableArray<WorldPoint> squares = BattleCityCluster.Squares(surface, grid, cell, HintLevel.Medium);

        Assert.Equal(BattleCityCluster.Blocks(grid, cell, HintLevel.Medium, squares).Select(block => block.Point), BattleCityCluster.Heaps(grid, cell, HintLevel.Medium, squares).Select(heap => heap.Point));
    }
}
