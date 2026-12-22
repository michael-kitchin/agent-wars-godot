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
    /// <para>Expected outcome: The palette's shallow strength, falling with the square of the distance, then 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheShallowMixFallsToNothingAtTheBandsWidth()
    {
        Assert.Equal(SeaLook.ShallowStrength, SeaLook.ShallowMix(0.0), 9);
        Assert.Equal(SeaLook.ShallowStrength * 0.25, SeaLook.ShallowMix(SeaLook.ShallowWidth / 2.0), 9);
        Assert.Equal(0.0, SeaLook.ShallowMix(SeaLook.ShallowWidth), 9);
        Assert.Equal(0.0, SeaLook.ShallowMix(100.0), 9);
    }

    /// <summary>The wave band is full up to 26 units and gone at 36.</summary>
    /// <remarks>
    /// <para>Purpose: The band's ends.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 1 at 26 and nearer, 0 at 36 and beyond.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWaveBandHasItsEnds()
    {
        Assert.Equal(1.0, SeaLook.WaveStrength(26.0), 9);
        Assert.Equal(1.0, SeaLook.WaveStrength(5.0), 9);
        Assert.Equal(0.0, SeaLook.WaveStrength(36.0), 9);
        Assert.Equal(0.0, SeaLook.WaveStrength(200.0), 9);
        Assert.InRange(SeaLook.WaveStrength(31.0), 0.49, 0.51);
    }

    /// <summary>The waves move the vertices only where the mesh is fine enough.</summary>
    /// <remarks>
    /// <para>Purpose: At least 8 vertices along the shortest wave.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: True at 0.29 and below, false above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaveHeightNeedsAFineMesh()
    {
        Assert.True(SeaLook.WaveHeightOn(0.29));
        Assert.True(SeaLook.WaveHeightOn(0.1));
        Assert.False(SeaLook.WaveHeightOn(0.291));
        Assert.False(SeaLook.WaveHeightOn(0.5));
    }

    /// <summary>On a wrapping world each wave has the same height at X and at X plus the width, and the waves stay low.</summary>
    /// <remarks>
    /// <para>Purpose: The mesh must not crack in the Pacific, where the world joins.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Equal heights within 1e-9 at 20 points and several times, and no height above 0.12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WavesJoinAtTheSeamOfAWrappingWorld()
    {
        const double width = 479.37;
        IReadOnlyList<SeaLook.Wave> waves = SeaLook.Waves(width, true);

        for (int index = 0; index < 20; index++)
        {
            double x = (index * 23.7) - 200.0;
            double z = (index * 7.3) - 70.0;
            double seconds = index * 1.3;
            Assert.Equal(SeaLook.WaveHeight(waves, x, z, seconds), SeaLook.WaveHeight(waves, x + width, z, seconds), 9);
            Assert.InRange(Math.Abs(SeaLook.WaveHeight(waves, x, z, seconds)), 0.0, 0.12);
        }

        Assert.All(waves, wave => Assert.True(Math.Abs((wave.Kx * width / (2.0 * Math.PI)) - Math.Round(wave.Kx * width / (2.0 * Math.PI))) < 1e-9));
        Assert.Equal(0.12, waves.Sum(wave => wave.Amplitude), 9);
    }
}

