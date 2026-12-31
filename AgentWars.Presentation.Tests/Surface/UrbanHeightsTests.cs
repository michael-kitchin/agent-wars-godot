using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the height bands of the urban blocks.</summary>
/// <remarks>
/// <para>Purpose: Every high block stands above every medium one and every medium above every low one, and both maps keep the same proportions.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanHeightsTests
{
    /// <summary>A unit just under one, the largest a hash gives.</summary>
    private const double AlmostOne = 1.0 - 1e-12;

    /// <summary>The bands do not overlap with either top.</summary>
    /// <remarks>
    /// <para>Purpose: A level must be readable from any two blocks.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each level's tallest is below the next level's shortest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="top">The map's top height.</param>
    [Theory]
    [InlineData(UrbanHeights.WorldTop)]
    [InlineData(UrbanHeights.BattleTop)]
    public void TheBandsDoNotOverlap(double top)
    {
        Assert.True(UrbanHeights.Block(HintLevel.Low, AlmostOne, top) < UrbanHeights.Block(HintLevel.Medium, 0.0, top));
        Assert.True(UrbanHeights.Block(HintLevel.Medium, AlmostOne, top) < UrbanHeights.Block(HintLevel.High, 0.0, top));
    }

    /// <summary>The world map's bands are the chosen units.</summary>
    /// <remarks>
    /// <para>Purpose: The bands are written as shares.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Low 0.20 to 0.34, medium 0.36 to 0.63 and high 0.64 to 0.96.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level.</param>
    /// <param name="from">The band's lower end.</param>
    /// <param name="to">The band's upper end.</param>
    [Theory]
    [InlineData(HintLevel.Low, 0.20, 0.34)]
    [InlineData(HintLevel.Medium, 0.36, 0.63)]
    [InlineData(HintLevel.High, 0.64, 0.96)]
    public void TheWorldBands(HintLevel level, double from, double to)
    {
        Assert.Equal(from, UrbanHeights.Block(level, 0.0, UrbanHeights.WorldTop), 9);
        Assert.Equal(to, UrbanHeights.Block(level, 1.0, UrbanHeights.WorldTop), 9);
    }

    /// <summary>A battle's bands are the world map's times one ratio.</summary>
    /// <remarks>
    /// <para>Purpose: Both maps keep the same proportions, and a battle keeps its tallest block.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The same ratio for every level and both ends, and the battle top is four fifths of the tallest block that a battle drew before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMapsKeepTheSameProportions()
    {
        Assert.Equal(0.4 * 1.15 * HintKinds.BattleBlockScale, UrbanHeights.BattleTop, 9);
        double ratio = UrbanHeights.BattleTop / UrbanHeights.WorldTop;
        foreach (HintLevel level in Enum.GetValues<HintLevel>())
        {
            foreach (double unit in new[] { 0.0, 1.0 })
            {
                Assert.Equal(ratio, UrbanHeights.Block(level, unit, UrbanHeights.BattleTop) / UrbanHeights.Block(level, unit, UrbanHeights.WorldTop), 9);
            }
        }
    }
}
