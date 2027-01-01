using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the change between merge steps.</summary>
/// <remarks>
/// <para>Purpose: Proves that a change takes time, goes to the newest wanted step and never shows more or less than one city.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityMergeBlendTests
{
    /// <summary>The first call shows its step at once.</summary>
    [Fact]
    public void TheFirstStepShowsAtOnce()
    {
        var blend = new CityMergeBlend();
        blend.Advance(4, 5.0, reduced: false);

        Assert.Equal((4, null, 1.0), (blend.Shown, blend.Leaving, blend.PresenceOf(4)));
        Assert.Equal(0.0, blend.PresenceOf(1));
    }

    /// <summary>A change never ends in one call, and the two presences add up to 1.</summary>
    /// <param name="reduced">Whether motion is reduced.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeTakesTime(bool reduced)
    {
        var blend = new CityMergeBlend();
        blend.Advance(1, 0.0, reduced);
        blend.Advance(2, 10.0, reduced);
        Assert.Equal((2, 1, 0.0), (blend.Shown, blend.Leaving, blend.Progress));

        blend.Advance(2, 10.0, reduced);
        Assert.Equal(1, blend.Leaving);
        Assert.Equal(1.0, blend.PresenceOf(2) + blend.PresenceOf(1), 10);

        int calls = 1;
        while (blend.Leaving is not null)
        {
            blend.Advance(2, 0.02, reduced);
            Assert.Equal(1.0, blend.PresenceOf(blend.Shown) + (blend.Leaving is { } leaving ? blend.PresenceOf(leaving) : 0.0), 10);
            Assert.True(++calls < 100);
        }

        Assert.Equal(1.0, blend.PresenceOf(2));
    }

    /// <summary>A step wanted during a change waits, and then the newest one is taken.</summary>
    [Fact]
    public void ANewStepWaitsForTheChangeToEnd()
    {
        var blend = new CityMergeBlend();
        blend.Advance(1, 0.0, reduced: false);
        blend.Advance(2, 0.1, reduced: false);
        blend.Advance(3, 0.1, reduced: false);
        blend.Advance(6, 0.1, reduced: false);
        Assert.Equal((2, 1), (blend.Shown, blend.Leaving));

        blend.Advance(6, 0.1, reduced: false);
        Assert.Null(blend.Leaving);
        blend.Advance(6, 0.1, reduced: false);
        Assert.Equal((6, 2), (blend.Shown, blend.Leaving));
    }
}
