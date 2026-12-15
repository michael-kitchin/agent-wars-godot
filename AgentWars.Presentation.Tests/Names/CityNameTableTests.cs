using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the table of named city cells on a real map.</summary>
/// <remarks>
/// <para>Purpose: Every named cell of Western Europe gets a place and a span, only explored hexes give spots, and only cells near the view are kept.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class CityNameTableTests(MapFixture maps)
{
    /// <summary>The shared fixture of loaded maps.</summary>
    private readonly MapFixture _maps = maps;

    /// <summary>The table holds a span and a place for every named cell</summary>
    /// <remarks>
    /// <para>Purpose: The names of the detail view come from it</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The count equals the map's city names, and every span is above 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTableHoldsASpanAndAPlaceForEveryNamedCell()
    {
        AgentWars.Core.Maps.GameMap map = _maps.Map("western_europe");
        SurfaceFrame frame = SurfaceFrames.ForMap(map, new MillerProjection(), 5);
        var table = new CityNameTable(map, frame);
        Assert.Equal(map.CityNames.Count, table.Count);
        Assert.True(table.Count > 0);
        PlaceNameView view = new(1920, 1080);
        System.Collections.Immutable.ImmutableArray<CityNameSpot> all = table.Spots(_ => true, entry => (960, 540, 10.0), view);
        Assert.Equal(table.Count, all.Length);
        Assert.All(all, spot => Assert.True(spot.Span > 0));
    }

    /// <summary>Only explored hexes and cells near the view give spots</summary>
    /// <remarks>
    /// <para>Purpose: Fog hides names, and names far off screen are not worked out</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: None for an unexplored map, none for cells far outside the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyExploredHexesAndCellsNearTheViewGiveSpots()
    {
        AgentWars.Core.Maps.GameMap map = _maps.Map("western_europe");
        var table = new CityNameTable(map, SurfaceFrames.ForMap(map, new MillerProjection(), 5));
        var view = new PlaceNameView(1920, 1080);
        Assert.Empty(table.Spots(_ => false, entry => (960, 540, 10.0), view));
        Assert.Empty(table.Spots(_ => true, entry => (5000, 540, 10.0), view));
        Assert.Empty(table.Spots(_ => true, entry => null, view));
    }
}
