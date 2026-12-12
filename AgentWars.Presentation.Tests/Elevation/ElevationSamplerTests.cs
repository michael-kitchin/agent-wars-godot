using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Elevation;

/// <summary>Tests sampling of an elevation pack.</summary>
/// <remarks>
/// <para>Purpose: Proves that both sampling modes are exact on a tilted plane, that the world wraps at 180 degrees, that points beyond the Mercator limit take the nearest row, and that missing tiles fall back to the strategic zoom.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ElevationSamplerTests
{
    /// <summary>Gives the latitude and longitude of a point given in zoom 1 pixel coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests place samples exactly on the pixel grid.</para>
    /// <para>When to use: By the plane test.</para>
    /// <para>Expected outcome: Degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="px">The pixel column, in pixels from the west edge.</param>
    /// <param name="py">The pixel row, in pixels from the north edge.</param>
    private static (double Latitude, double Longitude) Place(double px, double py)
    {
        double mercator = (1.0 - (2.0 * py / 512.0)) * Math.PI;
        return (Math.Atan(Math.Sinh(mercator)) * 180.0 / Math.PI, (px / 512.0 * 360.0) - 180.0);
    }

    /// <summary>Writes the four zoom 1 tiles from two functions of the world pixel.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a world whose heights and water a test defines.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A pack folder with tiles 1/0/0 to 1/1/1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="root">The folder to write into.</param>
    /// <param name="height">The height at a world pixel.</param>
    /// <param name="water">Whether a world pixel is water.</param>
    private static void WriteWorld(string root, Func<int, int, int> height, Func<int, int, bool> water)
    {
        Dictionary<string, byte[]> tiles = [];
        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 2; x++)
            {
                int tileX = x;
                int tileY = y;
                tiles[$"1/{x}/{y}"] = TestPackBuilder.Encode((c, r) => height((tileX * 256) + c, (tileY * 256) + r), (c, r) => water((tileX * 256) + c, (tileY * 256) + r));
            }
        }

        TestPackBuilder.Write(root, "plane", (1, 1), tiles, []);
    }

    /// <summary>A tilted plane is sampled exactly in both modes.</summary>
    /// <remarks>
    /// <para>Purpose: Bilinear and Catmull-Rom both reproduce a plane, so any offset of half a pixel or a swapped axis shows.</para>
    /// <para>When to use: Run after a change to sampling.</para>
    /// <para>Expected outcome: The plane's value within 1e-6 meters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="smooth">Whether to use Catmull-Rom.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TiltedPlaneIsExact(bool smooth)
    {
        string root = TestPackBuilder.NewFolder();
        try
        {
            WriteWorld(root, (c, r) => (2 * c) + (3 * r) + 10, (_, _) => false);
            using ElevationPack pack = ElevationPack.Open(root, "plane");
            var sampler = new ElevationSampler(pack, 1);
            for (int i = 0; i < 40; i++)
            {
                double px = 3.0 + (i * 12.37 % 505.0);
                double py = 3.0 + (i * 7.91 % 505.0);
                (double latitude, double longitude) = Place(px, py);
                ElevationSample sample = sampler.SampleAt(latitude, longitude, smooth);
                Assert.Equal((2 * (px - 0.5)) + (3 * (py - 0.5)) + 10, sample.Meters, 6);
                Assert.Equal(0, sample.WaterShare, 9);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The world wraps at 180 degrees and the rows clamp at the poles.</summary>
    /// <remarks>
    /// <para>Purpose: Points on both sides of 180 degrees read neighbors across the seam, and a latitude beyond 85.05 degrees takes the nearest row.</para>
    /// <para>When to use: Run after a change to sampling.</para>
    /// <para>Expected outcome: Equal heights across the seam and at and beyond the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WorldWrapsAndRowsClamp()
    {
        string root = TestPackBuilder.NewFolder();
        try
        {
            WriteWorld(root, (_, r) => 5 * r, (c, _) => c is 0 or 511);
            using ElevationPack pack = ElevationPack.Open(root, "plane");
            var sampler = new ElevationSampler(pack, 1);
            ElevationSample east = sampler.SampleAt(10, 179.9999, smooth: false);
            ElevationSample west = sampler.SampleAt(10, -179.9999, smooth: false);
            Assert.Equal(east.Meters, west.Meters, 6);
            Assert.Equal(1.0, east.WaterShare, 2);
            Assert.Equal(1.0, west.WaterShare, 2);
            double top = sampler.SampleAt(WebMercator.MaxAbsLatitude, 0, smooth: false).Meters;
            Assert.Equal(0, top, 6);
            Assert.Equal(0, sampler.SampleAt(89.9, 0, smooth: false).Meters, 6);
            Assert.Equal(0, sampler.SampleAt(90, 0, smooth: false).Meters, 6);
            Assert.Equal(5 * 511, sampler.SampleAt(-90, 0, smooth: false).Meters, 6);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>A missing battle tile reads from the strategic zoom, and a missing strategic tile is sea.</summary>
    /// <remarks>
    /// <para>Purpose: The fallback chain of the plan.</para>
    /// <para>When to use: Run after a change to the fallback.</para>
    /// <para>Expected outcome: 100 m from the coarse tile, 200 m from the fine tile, and 0 m of water where neither exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingTilesFallBack()
    {
        string root = TestPackBuilder.NewFolder();
        try
        {
            var tiles = new Dictionary<string, byte[]>
            {
                ["1/0/0"] = TestPackBuilder.Encode((_, _) => 100, (_, _) => false),
                ["2/3/3"] = TestPackBuilder.Encode((_, _) => 200, (_, _) => false),
            };
            TestPackBuilder.Write(root, "fallback", (1, 2), tiles, []);
            using ElevationPack pack = ElevationPack.Open(root, "fallback");
            var sampler = new ElevationSampler(pack, 2);
            Assert.Equal(100, sampler.SampleAt(60, -135, smooth: false).Meters, 6);
            Assert.Equal(200, sampler.SampleAt(-80, 135, smooth: false).Meters, 6);
            ElevationSample nothing = sampler.SampleAt(-30, -90, smooth: false);
            Assert.Equal(0, nothing.Meters, 6);
            Assert.Equal(1.0, nothing.WaterShare, 6);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The committed Western Europe pack shows Mont Blanc, the Netherlands and Lake Geneva.</summary>
    /// <remarks>
    /// <para>Purpose: Checks real data end to end, at the battle zoom: Mont Blanc is above 3,500 m, land in the Netherlands is below sea level, and Lake Geneva is water at about 372 m.</para>
    /// <para>When to use: Run after a change to the sampler or the pack.</para>
    /// <para>Expected outcome: The three sample facts, for both sampling modes where they apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CommittedPackShowsKnownPlaces()
    {
        using ElevationPack pack = ElevationPack.Open(AgentWars.Core.Tests.Support.PackFolder.Root(), "western_europe");
        var sampler = new ElevationSampler(pack, pack.Manifest.BattleZoom);
        Assert.True(sampler.SampleAt(45.833, 6.865, smooth: false).Meters > 3500);
        Assert.True(sampler.SampleAt(45.833, 6.865, smooth: true).Meters > 3500);
        ElevationSample netherlands = sampler.SampleAt(51.99, 4.64, smooth: false);
        Assert.True(netherlands.Meters < 0);
        Assert.True(netherlands.WaterShare < 0.5);
        ElevationSample lake = sampler.SampleAt(46.45, 6.55, smooth: false);
        Assert.InRange(lake.Meters, 360, 385);
        Assert.True(lake.WaterShare > 0.9);
        ElevationSample sea = new ElevationSampler(pack, pack.Manifest.StrategicZoom).SampleAt(52.5, 2.0, smooth: false);
        Assert.Equal(0, sea.Meters, 6);
        Assert.True(sea.WaterShare > 0.9);
    }
}
