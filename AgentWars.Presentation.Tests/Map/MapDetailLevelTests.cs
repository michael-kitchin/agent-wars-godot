using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests what the map shows at each camera distance.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's border-group rules and pins the limits of the table of what shows at each zoom, on both the global map and Western Europe.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MapDetailLevelTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public MapDetailLevelTests(MapFixture maps) => _maps = maps;

    /// <summary>Gives the frame of a map as the client draws it.</summary>
    /// <remarks>
    /// <para>Purpose: Its units per meter set the zoom, and its hexes set the span.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The map's ID.</param>
    private SurfaceFrame FrameOf(string id) => SurfaceFrames.ForMap(_maps.Map(id), new MillerProjection(), id == "global" ? 5 : 6);

    /// <summary>Ports the reference's test that borders follow the label kinds.</summary>
    /// <remarks>
    /// <para>Purpose: No borders below the country zoom, the country groups from it, and all four groups in the detail view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reference's lists. The reference's tests of the label kinds wait for the names, and its test that greps a source file has no counterpart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BordersFollowTheLevel()
    {
        Assert.Empty(new MapDetailLevel(3.0, false).BorderGroups);
        Assert.Equal([AdminBorderGroup.Country, AdminBorderGroup.CountryDisputed], new MapDetailLevel(5.0, false).BorderGroups);
        Assert.Equal([AdminBorderGroup.Country, AdminBorderGroup.CountryDisputed], new MapDetailLevel(4.0, false).BorderGroups);
        Assert.Equal(
            [AdminBorderGroup.Country, AdminBorderGroup.CountryDisputed, AdminBorderGroup.State, AdminBorderGroup.StateDisputed],
            new MapDetailLevel(3.0, true).BorderGroups);
    }

    /// <summary>Each kind of line follows the flag of its group.</summary>
    /// <remarks>
    /// <para>Purpose: The coastline is always on, national borders follow the country zoom, and the rest follow the detail view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The set of shown kinds at a far, a middle and a detail level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachKindFollowsItsGroup()
    {
        static GroundLineKind[] Shown(MapDetailLevel level) => [.. Enum.GetValues<GroundLineKind>().Where(level.ShowsKind)];

        Assert.Equal([GroundLineKind.Coastline], Shown(new MapDetailLevel(3.0, false)));
        Assert.Equal([GroundLineKind.Coastline, GroundLineKind.NationalBorder, GroundLineKind.DisputedNationalBorder], Shown(new MapDetailLevel(5.0, false)));
        Assert.Equal([.. Enum.GetValues<GroundLineKind>()], Shown(new MapDetailLevel(3.0, true)));
    }

    /// <summary>One switch, the reference's detail view, governs every feature that the user named.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the mapping of the reference's <c>shouldRenderTacticalHexes</c> onto the port's level: roads, railways, state borders and city disks and names need the detail view at any zoom, national borders need it or country zoom 4, and the coastline is always drawn. A battle is always at the detail view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Below zoom 4 and at zoom 4 without the detail view, no road, railway, state border or city. With it, all of them at any zoom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(2.0)]
    [InlineData(3.9)]
    [InlineData(4.0)]
    [InlineData(6.5)]
    public void TheDetailViewAloneSwitchesRoadsRailwaysStateBordersAndCities(double zoom)
    {
        var outside = new MapDetailLevel(zoom, false);
        var inside = new MapDetailLevel(zoom, true);

        Assert.False(outside.ShowsRoadsAndRailways);
        Assert.False(outside.ShowsStateBorders);
        Assert.False(outside.ShowsCities);
        Assert.False(outside.ShowsKind(GroundLineKind.Road));
        Assert.False(outside.ShowsKind(GroundLineKind.Railway));
        Assert.True(inside.ShowsRoadsAndRailways);
        Assert.True(inside.ShowsStateBorders);
        Assert.True(inside.ShowsCities);
        Assert.True(inside.ShowsKind(GroundLineKind.Road));
        Assert.True(inside.ShowsKind(GroundLineKind.Railway));
        Assert.True(outside.ShowsKind(GroundLineKind.Coastline));
        Assert.Equal(zoom >= MapZoom.CountryZoom, outside.ShowsKind(GroundLineKind.NationalBorder));
        Assert.True(inside.ShowsKind(GroundLineKind.NationalBorder));
    }

    /// <summary>Hiding the city names leaves the disks.</summary>
    /// <remarks>
    /// <para>Purpose: Holding T hides only the city names, so the hex codes can show. The yellow disks, which follow the cities flag, stay.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Names need the detail view and the names switched on, and the disks need only the detail view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HidingCityNamesLeavesTheDisks()
    {
        var detail = new MapDetailLevel(3.0, true);
        var far = new MapDetailLevel(3.0, false);

        Assert.True(detail.ShowsCityNames(true));
        Assert.False(detail.ShowsCityNames(false));
        Assert.True(detail.ShowsCities);
        Assert.False(far.ShowsCityNames(true));
    }

    /// <summary>Each limit holds just inside and just outside it.</summary>
    /// <remarks>
    /// <para>Purpose: National borders start at zoom 4, which is a distance of about 141 on the global map, and the detail view alone adds the other kinds.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Borders at 140 and none at 143 on the global map without the detail view, and the other kinds only with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachLimitHoldsJustInsideAndOutside()
    {
        double units = FrameOf("global").UnitsPerMeter;
        Assert.True(MapDetailLevel.At(140.0, units, false).ShowsNationalBorders);
        Assert.False(MapDetailLevel.At(143.0, units, false).ShowsNationalBorders);
        Assert.True(MapDetailLevel.At(143.0, units, true).ShowsNationalBorders);
        foreach (bool detail in new[] { false, true })
        {
            MapDetailLevel level = MapDetailLevel.At(60.0, units, detail);
            Assert.Equal(detail, level.ShowsStateBorders);
            Assert.Equal(detail, level.ShowsRoadsAndRailways);
            Assert.Equal(detail, level.ShowsCities);
        }

        double europe = FrameOf("western_europe").UnitsPerMeter;
        Assert.True(MapDetailLevel.At(220.0, europe, false).ShowsNationalBorders);
    }

    /// <summary>Every kind at the four named distances of both maps, at three window shapes.</summary>
    /// <remarks>
    /// <para>Purpose: The table of what shows at wide, middle, close and closest: only the closest view is the detail view, and national borders show everywhere on Western Europe but not at the global map's wide view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The planned flags for each map, distance and shape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("global", 1.6)]
    [InlineData("global", 1.78)]
    [InlineData("global", 2.1)]
    [InlineData("western_europe", 1.6)]
    [InlineData("western_europe", 1.78)]
    [InlineData("western_europe", 2.1)]
    public void EveryKindAtTheFourViews(string id, double aspect)
    {
        SurfaceFrame frame = FrameOf(id);
        var limits = new CameraLimits(frame.WorldWidth, frame.WorldDepth, frame.Wraps, aspect);
        double median = HexSpan.Median(frame, _maps.Map(id).Hexes.Keys);
        foreach (string view in new[] { "wide", "middle", "close", "closest" })
        {
            double distance = CameraPose.ForView(view, limits, 0, 0).Distance;
            var detailView = new DetailView(median);
            bool detail = detailView.Update(null, distance, aspect);
            MapDetailLevel level = MapDetailLevel.At(distance, frame.UnitsPerMeter, detail);
            string text = $"{id} {view} at {distance:0.0}, zoom {level.Zoom:0.00}, shape {aspect}";
            Assert.True(detail == (view == "closest"), text);
            Assert.True(level.ShowsStateBorders == detail && level.ShowsRoadsAndRailways == detail && level.ShowsCities == detail, text);
            bool national = id != "global" || view != "wide";
            Assert.True(level.ShowsNationalBorders == national, text);
        }
    }
}
