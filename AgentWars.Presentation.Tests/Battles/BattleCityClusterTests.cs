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

    /// <summary>A cell of any level fills about nine in ten of its street squares that are clear of its middle, with blocks apart.</summary>
    /// <param name="level">The cell's level.</param>
    [Theory]
    [InlineData(HintLevel.Low)]
    [InlineData(HintLevel.Medium)]
    [InlineData(HintLevel.High)]
    public void CellsFillMostOfTheirClearSquares(HintLevel level)
    {
        (MapSurface surface, StreetLattice grid) = Ground();
        (int filled, int clear) = (0, 0);
        foreach (HexCell cell in BattleSamples.Cells)
        {
            ImmutableArray<WorldPoint> squares = BattleCityCluster.Squares(surface, grid, cell, level);
            ImmutableArray<HintSpot> blocks = BattleCityCluster.Blocks(grid, cell, level, squares);
            WorldPoint middle = surface.Frame.WorldAt(HexGrid.Center(cell));
            ImmutableArray<WorldPoint> all = grid.SquaresIn(cell);
            bool[] open = [.. all.Select(square => Math.Sqrt(Math.Pow(square.X - middle.X, 2) + Math.Pow(square.Z - middle.Z, 2)) >= BattleCityCluster.ClearRadius)];
            int expected = Enumerable.Range(0, all.Length).Count(number => open[number] && UrbanDensity.Fills(cell, number));
            (filled, clear) = (filled + blocks.Length, clear + open.Count(item => item));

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

        Assert.InRange((double)filled / clear, 0.8, 0.97);
    }

    /// <summary>Half the blocks of a high cell keep its height band with a stepped top, and the other half are low and not stepped.</summary>
    [Fact]
    public void HalfTheBlocksOfADenseCellAreLow()
    {
        (MapSurface surface, StreetLattice grid) = Ground();
        HexCell cell = BattleSamples.Cells[0];
        ImmutableArray<HintSpot> blocks = BattleCityCluster.Blocks(grid, cell, HintLevel.High, BattleCityCluster.Squares(surface, grid, cell, HintLevel.High));

        for (int index = 0; index < blocks.Length; index++)
        {
            HintLevel tall = UrbanDensity.HeightOf(cell, HintLevel.High, index);
            Assert.Equal(tall == HintLevel.High ? HintMeshData.SteppedVariant : 0, blocks[index].Variant);
            Assert.InRange(blocks[index].Scale, UrbanHeights.Block(tall, 0.0, UrbanHeights.BattleTop), UrbanHeights.Block(tall, 1.0, UrbanHeights.BattleTop));
        }

        Assert.InRange(blocks.Count(block => block.Variant == HintMeshData.SteppedVariant), blocks.Length / 2, (blocks.Length + 1) / 2);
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
