using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the haze's numbers.</summary>
/// <remarks>
/// <para>Purpose: The haze must start at the middle of the view, rise toward the top and stay faint.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapHazeTests
{
    /// <summary>The amount is 0 at a ratio of 1 or less and the strength at 1.6 or more.</summary>
    /// <remarks>
    /// <para>Purpose: The ends of the smoothstep.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 0 and the strength.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAmountHasItsEnds()
    {
        Assert.Equal(0.0, MapHaze.Amount(1.0, 0.1), 12);
        Assert.Equal(0.0, MapHaze.Amount(0.4, 0.1), 12);
        Assert.Equal(0.1, MapHaze.Amount(1.6, 0.1), 12);
        Assert.Equal(0.1, MapHaze.Amount(3.0, 0.1), 12);
    }

    /// <summary>The amount rises with the ratio.</summary>
    /// <remarks>
    /// <para>Purpose: The top of the view is hazier than the middle.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each step is at least as high as the one before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAmountRisesWithTheRatio()
    {
        double last = -1.0;
        for (double ratio = 0.8; ratio <= 2.0; ratio += 0.05)
        {
            double amount = MapHaze.Amount(ratio, 0.1);
            Assert.True(amount >= last);
            last = amount;
        }
    }

    /// <summary>The strength stays between its ends and grows with the distance.</summary>
    /// <remarks>
    /// <para>Purpose: A wider view is hazier, and never more than 0.16.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The palette's near strength at none, its far strength at the largest distance and beyond, and a rise between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStrengthStaysBetweenItsEnds()
    {
        Assert.Equal(MapHaze.NearStrength, MapHaze.Strength(0.0, 100.0), 12);
        Assert.Equal(MapHaze.FarStrength, MapHaze.Strength(100.0, 100.0), 12);
        Assert.Equal(MapHaze.FarStrength, MapHaze.Strength(400.0, 100.0), 12);
        Assert.Equal(MapHaze.NearStrength, MapHaze.Strength(10.0, 0.0), 12);
        Assert.True(MapHaze.Strength(60.0, 100.0) > MapHaze.Strength(30.0, 100.0));
    }
}
