using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the numbers of the sea's shallow band and glint.</summary>
/// <remarks>
/// <para>Purpose: The glint's band and the shallow mix must have the ends that the milestone chose.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaLookTests
{
    /// <summary>The glint is full up to 35 percent and gone at 50 percent.</summary>
    /// <remarks>
    /// <para>Purpose: The band's ends.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 1 at and below 35 percent, 0 at and above 50 percent, falling between, and 0 for no largest distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGlintBandHasItsEnds()
    {
        Assert.Equal(1.0, SeaLook.GlintStrength(35.0, 100.0), 9);
        Assert.Equal(1.0, SeaLook.GlintStrength(1.0, 100.0), 9);
        Assert.Equal(0.0, SeaLook.GlintStrength(50.0, 100.0), 9);
        Assert.Equal(0.0, SeaLook.GlintStrength(90.0, 100.0), 9);
        Assert.InRange(SeaLook.GlintStrength(42.5, 100.0), 0.49, 0.51);
        Assert.Equal(0.0, SeaLook.GlintStrength(10.0, 0.0), 9);
    }

    /// <summary>The shallow mix is 0.45 at the coast and nothing at the band's width.</summary>
    /// <remarks>
    /// <para>Purpose: Open sea keeps its colors.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 0.45, falling with the square of the distance, then 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheShallowMixFallsToNothingAtTheBandsWidth()
    {
        Assert.Equal(0.45, SeaLook.ShallowMix(0.0), 9);
        Assert.Equal(0.45 * 0.25, SeaLook.ShallowMix(SeaLook.ShallowWidth / 2.0), 9);
        Assert.Equal(0.0, SeaLook.ShallowMix(SeaLook.ShallowWidth), 9);
        Assert.Equal(0.0, SeaLook.ShallowMix(100.0), 9);
    }
}
