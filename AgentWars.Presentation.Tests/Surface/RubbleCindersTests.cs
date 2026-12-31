using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Checks the seeds of the glowing cinders.</summary>
public sealed class RubbleCindersTests
{
    /// <summary>A heap's seed comes from its place and shape, so the same heap glows the same way and others differ.</summary>
    /// <remarks>
    /// <para>Purpose: A hex looks the same whenever it is drawn.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A value from 0 up to 1, equal for equal heaps and different for another place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeedFollowsTheHeap()
    {
        var heap = new HintSpot(new WorldPoint(12.5, -3.25), 1.0, 0.1, 0.0) { Variant = 2 };
        double seed = RubbleCinders.Seed(heap);
        Assert.InRange(seed, 0.0, 0.999999999);
        Assert.Equal(seed, RubbleCinders.Seed(heap with { Yaw = 2.0 }));
        Assert.NotEqual(seed, RubbleCinders.Seed(heap with { Point = new WorldPoint(12.6, -3.25) }));
    }
}
