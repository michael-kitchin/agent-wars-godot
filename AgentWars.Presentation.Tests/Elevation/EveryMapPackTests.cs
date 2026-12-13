using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Elevation;

/// <summary>Tests the committed elevation pack of every map in the catalog.</summary>
/// <remarks>
/// <para>Purpose: Proves that each map has a pack that opens, that its zooms fit the map's resolution, and that every strategic hex within 85 degrees of the equator has a strategic and a battle tile, stored or named as ocean. It builds no surface, which would be slow.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EveryMapPackTests : IClassFixture<MapFixture>
{
    /// <summary>The loaded maps.</summary>
    /// <remarks>
    /// <para>Purpose: Shares each map between tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Set by the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Creates the test class.</summary>
    /// <remarks>
    /// <para>Purpose: Receives the shared fixture.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public EveryMapPackTests(MapFixture maps) => _maps = maps;

    /// <summary>Gives every map ID of the catalog.</summary>
    /// <remarks>
    /// <para>Purpose: Runs each test for every map.</para>
    /// <para>When to use: As member data.</para>
    /// <para>Expected outcome: The global map and every region.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> MapIds => [.. MapCatalog.Ids];

    /// <summary>Gives the zooms for a strategic resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Resolutions 1, 2 and 3 use zooms 5 and 6, 5 and 7, and 6 and 8.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The strategic and battle zooms.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for another resolution.</para>
    /// </remarks>
    /// <param name="resolution">The strategic resolution.</param>
    private static (int Strategic, int Battle) ZoomsFor(int resolution) => resolution switch
    {
        1 => (5, 6),
        2 => (5, 7),
        3 => (6, 8),
        _ => throw new ArgumentOutOfRangeException(nameof(resolution)),
    };

    /// <summary>Gives the tile that holds a place at a zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Web Mercator tile arithmetic with the column wrapped and the row clamped.</para>
    /// <para>When to use: By the coverage test.</para>
    /// <para>Expected outcome: The address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">The place.</param>
    /// <param name="zoom">The zoom.</param>
    private static TileAddress TileOf(LatLng place, int zoom)
    {
        int count = 1 << zoom;
        double radians = place.Latitude * Math.PI / 180.0;
        int column = (int)Math.Floor((place.Longitude + 180.0) / 360.0 * count);
        int row = (int)Math.Floor((1.0 - (Math.Log(Math.Tan((Math.PI / 4.0) + (radians / 2.0))) / Math.PI)) / 2.0 * count);
        return new TileAddress(zoom, ((column % count) + count) % count, Math.Clamp(row, 0, count - 1));
    }

    /// <summary>The pack opens and its zooms fit the map's resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a map with no pack, a pack of another map or zooms that do not match the resolution.</para>
    /// <para>When to use: Run after a change to the packs.</para>
    /// <para>Expected outcome: The manifest opens and has the zooms of the resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [MemberData(nameof(MapIds))]
    public void ManifestOpensWithTheZoomsOfItsResolution(string mapId)
    {
        using ElevationPack pack = ElevationPack.Open(AgentWars.Core.Tests.Support.PackFolder.Root(), mapId);
        (int strategic, int battle) = ZoomsFor(_maps.Map(mapId).Profile.Resolutions.Strategic);
        Assert.Equal((strategic, battle), (pack.Manifest.StrategicZoom, pack.Manifest.BattleZoom));
    }

    /// <summary>Every strategic hex within 85 degrees has a tile at both zooms.</summary>
    /// <remarks>
    /// <para>Purpose: A hex center must fall in a stored tile or one named as ocean, so that no land is drawn from nothing.</para>
    /// <para>When to use: Run after a change to the packs or the coverage.</para>
    /// <para>Expected outcome: No center without a tile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [MemberData(nameof(MapIds))]
    public void EveryHexCenterHasAStrategicAndABattleTile(string mapId)
    {
        using ElevationPack pack = ElevationPack.Open(AgentWars.Core.Tests.Support.PackFolder.Root(), mapId);
        var missing = new List<string>();
        foreach (HexCell cell in _maps.Map(mapId).Hexes.Keys)
        {
            LatLng center = HexGrid.Center(cell);
            if (Math.Abs(center.Latitude) > 85.0)
            {
                continue;
            }

            if (pack.TileAt(TileOf(center, pack.Manifest.StrategicZoom)) is null || pack.TileAt(TileOf(center, pack.Manifest.BattleZoom)) is null)
            {
                missing.Add(cell.ToString());
            }
        }

        Assert.Empty(missing);
    }
}
