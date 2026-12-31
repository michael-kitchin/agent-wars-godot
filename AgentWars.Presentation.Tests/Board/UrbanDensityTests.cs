using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Which street squares hold a block, and which blocks are tall.</summary>
public sealed class UrbanDensityTests
{
    /// <summary>Some cells of one region, enough for a share to settle.</summary>
    private static readonly HexCell[] Cells = [.. HexGrid.Disk(HexGrid.CellAt(new LatLng(48.85, 2.35), 9), 6)];

    /// <summary>About nine squares in ten hold a block, the same every time.</summary>
    [Fact]
    public void AboutNineSquaresInTenHoldABlock()
    {
        bool[] filled = [.. Cells.SelectMany(cell => Enumerable.Range(0, 4).Select(number => UrbanDensity.Fills(cell, number)))];

        Assert.Equal(0.9, UrbanDensity.FillShare);
        Assert.InRange(filled.Count(item => item) / (double)filled.Length, 0.85, 0.95);
        Assert.Equal(filled, Cells.SelectMany(cell => Enumerable.Range(0, 4).Select(number => UrbanDensity.Fills(cell, number))));
    }

    /// <summary>A low cell's blocks are all low, and every other block of a medium or high cell takes its level.</summary>
    [Fact]
    public void DenseCellsMixTallAndLowBlocks()
    {
        foreach (HexCell cell in Cells)
        {
            Assert.All(Enumerable.Range(0, 4), index => Assert.Equal(HintLevel.Low, UrbanDensity.HeightOf(cell, HintLevel.Low, index)));
            foreach (HintLevel level in (HintLevel[])[HintLevel.Medium, HintLevel.High])
            {
                HintLevel[] heights = [.. Enumerable.Range(0, 4).Select(index => UrbanDensity.HeightOf(cell, level, index))];
                Assert.Equal(2, heights.Count(height => height == level));
                Assert.All(Enumerable.Range(1, 3), index => Assert.NotEqual(heights[index - 1], heights[index]));
            }
        }

        Assert.Contains(Cells, cell => UrbanDensity.HeightOf(cell, HintLevel.High, 0) == HintLevel.Low);
        Assert.Contains(Cells, cell => UrbanDensity.HeightOf(cell, HintLevel.High, 0) == HintLevel.High);
    }
}
