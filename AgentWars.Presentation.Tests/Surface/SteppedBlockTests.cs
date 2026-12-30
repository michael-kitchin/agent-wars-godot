using System.Collections.Immutable;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Battles;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>The stepped top of a city's high blocks.</summary>
public sealed class SteppedBlockTests
{
    /// <summary>A stepped block is as tall as a plain one, full below the step and narrower above it.</summary>
    [Fact]
    public void TheSteppedBlockKeepsItsHeightAndNarrowsAbove()
    {
        ImmutableArray<HintPoint> corners = HintMeshData.SteppedBlock();

        Assert.Equal(1.0, corners.Max(point => point.Y), 9);
        Assert.Equal(0.0, corners.Min(point => point.Y), 9);
        Assert.Equal(0.5, corners.Where(point => point.Y < 0.72 - 1e-9).Max(point => Math.Abs(point.X)), 9);
        Assert.Equal(0.31, corners.Where(point => point.Y > 0.72 + 1e-9).Max(point => Math.Abs(point.X)), 9);
        Assert.Equal(0.31, corners.Where(point => point.Y > 0.72 + 1e-9).Max(point => Math.Abs(point.Z)), 9);
    }

    /// <summary>Only a high cell's blocks are stepped.</summary>
    [Fact]
    public void OnlyHighBlocksAreStepped()
    {
        var spot = new HintSpot(new WorldPoint(0.0, 0.0), 0.0, 0.5, 0.0);
        foreach (HintLevel level in Enum.GetValues<HintLevel>())
        {
            int expected = level == HintLevel.High ? HintMeshData.SteppedVariant : 0;
            Assert.All(BattleCityCluster.Blocks(spot, BattleSamples.Cells[0], level, 0.0), block => Assert.Equal(expected, block.Variant));
        }
    }
}
