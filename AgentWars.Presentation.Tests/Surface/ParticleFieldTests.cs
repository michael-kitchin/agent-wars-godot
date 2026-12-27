using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Map;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests where the falling particles are.</summary>
/// <remarks>
/// <para>Purpose: The window covers the view, the counts and the places.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ParticleFieldTests
{
    /// <summary>The window covers the whole view at the farthest distance that shows particles, on the widest map and a very wide window.</summary>
    /// <remarks>
    /// <para>Purpose: No bare edge at the zoom where particles begin.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every corner of the view lies within the window's reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowCoversTheViewWhereParticlesBegin()
    {
        const double aspect = 21.0 / 9.0;
        SurfaceFrame frame = SurfaceFrames.ForMap(new MapFixture().Map("global"), new MillerProjection(), 5);
        double max = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, aspect).MaxDistance;
        double widest = WeatherZoom.HexesAcross(max, aspect);
        double across = widest * Math.Pow(WeatherZoom.FullHexes / widest, WeatherZoom.MotionStart);
        double distance = max * across / widest;
        var pose = new CameraPose(0.0, 0.0, distance, 0.0);
        double farthest = CameraFootprint.Corners(pose, aspect).Max(corner => Math.Max(Math.Abs(corner.X), Math.Abs(corner.Z)));
        double reach = (ParticleField.Tiles / 2) * ParticleField.TileSize;

        Assert.Equal(WeatherZoom.MotionStart, WeatherZoom.Closeness(distance, max, aspect), 6);
        Assert.True(farthest <= reach, $"The view reaches {farthest:0.0} units and the window {reach:0.0}.");
    }

    /// <summary>A tile holds the particles of the hexes it covers, at the same places each time, inside it.</summary>
    /// <remarks>
    /// <para>Purpose: Counts and places.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: About 1,109 streaks and 1,724 flakes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATileHoldsItsShareOfParticles()
    {
        Assert.Equal(1109, ParticleField.CountPerTile(WeatherLook.RainPerHex));
        Assert.Equal(1724, ParticleField.CountPerTile(WeatherLook.SnowPerHex));
        var spots = ParticleField.Offsets("rain", 100);
        Assert.Equal(spots, ParticleField.Offsets("rain", 100));
        Assert.NotEqual(spots, ParticleField.Offsets("snow", 100));
        Assert.All(spots, spot => Assert.True(spot.X is >= 0 and < ParticleField.TileSize && spot.Z is >= 0 and < ParticleField.TileSize && spot.Seed is >= 0 and < 1));
    }

    /// <summary>The window's corner snaps to tiles, two before the look's tile.</summary>
    /// <remarks>
    /// <para>Purpose: Particles do not slide with the camera.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowSnapsToTiles()
    {
        Assert.Equal((-80.0, -80.0), ParticleField.WindowOrigin(0.0, 39.9));
        Assert.Equal((-120.0, 0.0), ParticleField.WindowOrigin(-0.1, 80.0));
    }
}
