using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests surface frames and the world scale.</summary>
/// <remarks>
/// <para>Purpose: Proves texel and world round trips, the frames of maps that cross 180 degrees or are almost a full turn wide, the scale of battles, and the width of hexes in world units.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class SurfaceFrameTests
{
    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps map loading to once for the run.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Takes the shared fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public SurfaceFrameTests(MapFixture maps) => _maps = maps;

    /// <summary>Gives the projections that the map can use.</summary>
    /// <remarks>
    /// <para>Purpose: Runs a test in both.</para>
    /// <para>When to use: As member data.</para>
    /// <para>Expected outcome: Web Mercator and Miller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> ProjectionNames => ["mercator", "miller"];

    /// <summary>Makes a projection from its name.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a theory pass a plain string.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: The projection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name, <c>mercator</c> or <c>miller</c>.</param>
    internal static IMapProjection Named(string name) => name == "mercator" ? new WebMercatorProjection() : new MillerProjection();

    /// <summary>The scale gives about 10 units for the average hex width at each resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Units per kilometer is 10 divided by the width.</para>
    /// <para>When to use: Run after a change to the table.</para>
    /// <para>Expected outcome: 836.7 km is 10 units at resolution 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScaleIsTenUnitsForAnAverageHex()
    {
        Assert.Equal(10.0, 836.7 * MapScale.UnitsPerKilometer(1), 9);
        Assert.Equal(10.0, 6.45 * MapScale.UnitsPerKilometer(6), 9);
        Assert.Throws<ArgumentOutOfRangeException>(() => MapScale.UnitsPerKilometer(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MapScale.UnitsPerKilometer(7));
    }

    /// <summary>A global frame has the planned size and wraps.</summary>
    /// <remarks>
    /// <para>Purpose: 8,192 columns at zoom 5, and 6,006 rows in Miller.</para>
    /// <para>When to use: Run after a change to the frame.</para>
    /// <para>Expected outcome: The planned numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GlobalFrameIsAWorldWide()
    {
        SurfaceFrame miller = SurfaceFrames.ForMap(_maps.Map("global"), new MillerProjection(), 5);
        Assert.Equal(8192, miller.Columns);
        Assert.InRange(miller.Rows, 6000, 6010);
        Assert.True(miller.Wraps);
        SurfaceFrame mercator = SurfaceFrames.ForMap(_maps.Map("global"), new WebMercatorProjection(), 5);
        Assert.Equal(8192, mercator.Columns);
        Assert.InRange(mercator.Rows, 8190, 8194);
        Assert.Equal(miller.WorldWidth, mercator.WorldWidth, 6);
    }

    /// <summary>Texel, world and latitude conversions round trip.</summary>
    /// <remarks>
    /// <para>Purpose: Places points through <see cref="SurfaceFrame.TexelAt"/>, <see cref="SurfaceFrame.WorldAt"/> and their inverses.</para>
    /// <para>When to use: Run after a change to the frame.</para>
    /// <para>Expected outcome: The same point within 1e-6 degrees, in both projections and on a regional and the global frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The projection name.</param>
    [Theory]
    [MemberData(nameof(ProjectionNames))]
    public void ConversionsRoundTrip(string name)
    {
        foreach (string mapId in new[] { "global", "western_europe" })
        {
            SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map(mapId), Named(name), 5);
            LatLng start = mapId == "global" ? new LatLng(-33.5, 151.2) : new LatLng(48.2, 8.7);
            TexelPoint texel = frame.TexelAt(start);
            LatLng viaTexel = frame.LatLngAt(texel.Column, texel.Row);
            Assert.Equal(start.Latitude, viaTexel.Latitude, 6);
            Assert.Equal(start.Longitude, viaTexel.Longitude, 6);
            WorldPoint world = frame.WorldAt(start);
            LatLng viaWorld = frame.LatLngAtWorld(world.X, world.Z);
            Assert.Equal(start.Latitude, viaWorld.Latitude, 6);
            Assert.Equal(start.Longitude, viaWorld.Longitude, 6);
        }
    }

    /// <summary>The frame of Australia and New Zealand crosses 180 degrees without a break.</summary>
    /// <remarks>
    /// <para>Purpose: Points on both sides of 180 degrees land next to each other and come back with their own longitude.</para>
    /// <para>When to use: Run after a change to alignment.</para>
    /// <para>Expected outcome: Texel columns that differ by about one degree's worth, and exact longitudes back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The projection name.</param>
    [Theory]
    [MemberData(nameof(ProjectionNames))]
    public void AustraliaAndNewZealandCrossTheAntimeridian(string name)
    {
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map("australia_new_zealand"), Named(name), 5);
        Assert.False(frame.Wraps);
        TexelPoint west = frame.TexelAt(new LatLng(-40, 179));
        TexelPoint east = frame.TexelAt(new LatLng(-40, -179));
        double degreeInTexels = Math.PI / 180.0 / frame.TexelSize;
        Assert.Equal(2 * degreeInTexels, east.Column - west.Column, 3);
        Assert.InRange(east.Column, 0, frame.Columns);
        LatLng back = frame.LatLngAt(east.Column, east.Row);
        Assert.Equal(-179, back.Longitude, 6);
    }

    /// <summary>The frame of Eastern Europe is at most a full turn wide and inside the latitude limit.</summary>
    /// <remarks>
    /// <para>Purpose: Eastern Europe is 352 degrees wide, so its grown frame must be capped at 360 degrees, or part of the world shows twice.</para>
    /// <para>When to use: Run after a change to the frame.</para>
    /// <para>Expected outcome: A width of at most 360 degrees and rows inside the projection's limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The projection name.</param>
    [Theory]
    [MemberData(nameof(ProjectionNames))]
    public void EasternEuropeIsAtMostATurnWide(string name)
    {
        IMapProjection projection = Named(name);
        SurfaceFrame frame = SurfaceFrames.ForMap(_maps.Map("eastern_europe"), projection, 5);
        double widthDegrees = frame.Columns * frame.TexelSize * 180.0 / Math.PI;
        Assert.InRange(widthDegrees, 300.0, 360.0 + 0.1);
        Assert.False(frame.Wraps);
        double top = frame.LatLngAt(0, 0).Latitude;
        double bottom = frame.LatLngAt(0, frame.Rows).Latitude;
        Assert.True(top <= projection.MaxAbsLatitude + 1e-9);
        Assert.True(bottom >= -projection.MaxAbsLatitude - 1e-9);
    }

    /// <summary>A battle hex is about as wide near 60 degrees as near the equator.</summary>
    /// <remarks>
    /// <para>Purpose: The azimuthal frame is true to scale at its center, so a cell is about 10 units wide whatever the latitude.</para>
    /// <para>When to use: Run after a change to the battle frame.</para>
    /// <para>Expected outcome: Both widths within 6 to 14 units and within 15% of each other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleCellsAreTenUnitsWide()
    {
        GameMap map = _maps.Map("western_europe");
        double[] widths = [BattleCellWidth(map, new LatLng(0.2, 10)), BattleCellWidth(map, new LatLng(60, 10))];
        Assert.All(widths, width => Assert.InRange(width, 6.0, 14.0));
        Assert.InRange(widths[1] / widths[0], 0.85, 1.15);
    }

    /// <summary>Hexes near the middle latitude of both maps are 6 to 14 units wide.</summary>
    /// <remarks>
    /// <para>Purpose: The world unit is a tenth of the average hex width, on a global and on a regional frame.</para>
    /// <para>When to use: Run after a change to the scale.</para>
    /// <para>Expected outcome: A width from 6 to 14 units in both projections.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The projection name.</param>
    [Theory]
    [MemberData(nameof(ProjectionNames))]
    public void StrategicHexesAreAboutTenUnitsWide(string name)
    {
        foreach ((string mapId, LatLng near) in new[] { ("global", new LatLng(0, 20)), ("western_europe", new LatLng(48.5, 8)) })
        {
            GameMap map = _maps.Map(mapId);
            SurfaceFrame frame = SurfaceFrames.ForMap(map, Named(name), 5);
            HexCell cell = HexGrid.CellAt(near, map.Profile.Resolutions.Strategic);
            double[] xs = [.. HexGrid.Boundary(cell).Select(corner => frame.WorldAt(corner).X)];
            Assert.InRange(xs.Max() - xs.Min(), 6.0, 14.0);
        }
    }

    /// <summary>Endless scrolling moves a column by whole world widths to the nearest place.</summary>
    /// <remarks>
    /// <para>Purpose: Tests <see cref="SurfaceFrame.WrapOffset"/>, which each terrain column uses.</para>
    /// <para>When to use: Run after a change to the formula.</para>
    /// <para>Expected outcome: Multiples of the width on a wrapping frame, and 0 on another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WrapOffsetPicksTheNearestWorld()
    {
        SurfaceFrame global = SurfaceFrames.ForMap(_maps.Map("global"), new MillerProjection(), 5);
        double width = global.WorldWidth;
        Assert.Equal(0, global.WrapOffset(10, 10), 9);
        Assert.Equal(0, global.WrapOffset(0, 0.4 * width), 9);
        Assert.Equal(width, global.WrapOffset(0, 0.6 * width), 9);
        Assert.Equal(-width, global.WrapOffset(0, -0.6 * width), 9);
        Assert.Equal(2 * width, global.WrapOffset(0, 2.2 * width), 9);
        Assert.Equal(0, SurfaceFrames.ForMap(_maps.Map("western_europe"), new MillerProjection(), 5).WrapOffset(0, 9999), 9);
    }

    /// <summary>A strategic frame refuses a projection that is not cylindrical.</summary>
    /// <remarks>
    /// <para>Purpose: Battles use the azimuthal projection through their own method.</para>
    /// <para>When to use: Run after a change to the builders.</para>
    /// <para>Expected outcome: An <see cref="ArgumentException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StrategicFrameNeedsACylindricalProjection() =>
        Assert.Throws<ArgumentException>(() => SurfaceFrames.ForMap(_maps.Map("western_europe"), new AzimuthalProjection(new LatLng(0, 0)), 5));

    /// <summary>Measures the east-west width of one battle cell in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a battle frame around a hex and measures the middle tactical cell.</para>
    /// <para>When to use: By <see cref="BattleCellsAreTenUnitsWide"/>.</para>
    /// <para>Expected outcome: The width, from corner to corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">A regional map, which gives the tactical resolution.</param>
    /// <param name="near">A point inside the hex to open.</param>
    private static double BattleCellWidth(GameMap map, LatLng near)
    {
        MapResolutions resolutions = map.Profile.Resolutions;
        HexCell hex = resolutions.StrategicCellAt(near);
        var cells = resolutions.TacticalChildrenOf(hex);
        SurfaceFrame frame = SurfaceFrames.ForBattle(cells, HexGrid.Center(hex), resolutions.Tactical);
        double[] xs = [.. HexGrid.Boundary(HexGrid.CenterChild(hex, resolutions.Tactical)).Select(corner => frame.WorldAt(corner).X)];
        return xs.Max() - xs.Min();
    }
}
