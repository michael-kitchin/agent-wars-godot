using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the bands of the map's lighting effects.</summary>
/// <remarks>
/// <para>Purpose: The occlusion must switch off beyond its band, and fade out beyond the farthest ground of every view in it. The shadow blur must be positive.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapLookBandsTests
{
    /// <summary>The ends of the occlusion's band.</summary>
    /// <remarks>
    /// <para>Purpose: On at the edge of the band and nearer, off beyond it.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBandHasEnds()
    {
        double edge = 400.0 * MapLookBands.AmbientOcclusionUntil;
        Assert.True(MapLookBands.AmbientOcclusionOn(20.0, 400.0));
        Assert.True(MapLookBands.AmbientOcclusionOn(edge, 400.0));
        Assert.False(MapLookBands.AmbientOcclusionOn(edge + 1.0, 400.0));
    }

    /// <summary>The materials are on up to 60 percent of the largest distance and off beyond.</summary>
    /// <remarks>
    /// <para>Purpose: The widest views average the pattern to its mean anyway.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: On at the edge and nearer, off beyond.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMaterialsBandHasEnds()
    {
        Assert.True(MapLookBands.MaterialsOn(10.0, 400.0));
        Assert.True(MapLookBands.MaterialsOn(400.0 * MapLookBands.MaterialsUntil, 400.0));
        Assert.False(MapLookBands.MaterialsOn((400.0 * MapLookBands.MaterialsUntil) + 1.0, 400.0));
    }

    /// <summary>The fade-out lies beyond the farthest ground of every view in the band.</summary>
    /// <remarks>
    /// <para>Purpose: A fade inside the picture would hide the occlusion in the far part of the view.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The fade starts beyond each view's farthest ground, and ends after it starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="aspect">The window's shape.</param>
    [Theory]
    [InlineData(16.0 / 9.0)]
    [InlineData(1.0)]
    [InlineData(21.0 / 9.0)]
    public void TheFadeLiesBeyondEveryViewInTheBand(double aspect)
    {
        const double max = 380.0;
        for (double distance = CameraPose.MinDistance; distance <= max * MapLookBands.AmbientOcclusionUntil; distance += 20.0)
        {
            Assert.True(MapLookBands.AmbientOcclusionFadeStart(max, aspect) >= CameraFootprint.FarthestDistance(distance, aspect));
        }

        Assert.True(MapLookBands.AmbientOcclusionFadeEnd(max, aspect) > MapLookBands.AmbientOcclusionFadeStart(max, aspect));
    }

    /// <summary>The shadow numbers are usable.</summary>
    /// <remarks>
    /// <para>Purpose: The blur is positive and the reach is more than the camera's distance.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Both hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheShadowNumbersAreUsable()
    {
        Assert.True(MapLight.ShadowBlur > 0.0);
        Assert.True(MapLight.ShadowReach > 1.0);
    }
}
