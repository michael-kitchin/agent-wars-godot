using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds a small map in code.</summary>
/// <remarks>
/// <para>Purpose: Gives every test that does not need a real map one with real cells at resolutions 3 and 6, home regions of three or more hexes with urban cells, an airport and some coast.</para>
/// <para>When to use: Call <see cref="Create"/>.</para>
/// <para>Expected outcome: A map that is quick to make.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TestMaps
{
    /// <summary>The hex around which the map is built.</summary>
    /// <remarks>
    /// <para>Purpose: A valid resolution 3 cell on land near the equator.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The center hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Center = HexCell.Parse("83391afffffffff");

    /// <summary>Makes a test map.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the 19 hexes within two steps of the center. The first hexes in disk order form the homes, three hexes each. Every home's first hex is coastal with an airport and a seaport, and the others are plains. The rest are sea. Home hexes get tactical cells, the first of which are urban.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: A map whose profile allows as many sides as there are homes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="urbanCellsPerHex">The urban cells that each home hex has, from 0 to 343.</param>
    /// <param name="homes">The number of homes, from 2 to 6.</param>
    /// <param name="hexesPerHome">The number of hexes in each home.</param>
    public static GameMap Create(int urbanCellsPerHex = 4, int homes = 4, int hexesPerHome = 3)
    {
        MapResolutions resolutions = new(3, 6);
        ImmutableArray<HexCell> disk = HexGrid.Disk(Center, 2);
        int homeHexCount = homes * hexesPerHome;
        var strategic = new Dictionary<HexCell, StrategicHex>();
        var tactical = new Dictionary<HexCell, TacticalCell>();
        List<HomeRegion> homeRegions = [];
        for (int index = 0; index < disk.Length; index++)
        {
            HexCell cell = disk[index];
            if (index >= homeHexCount)
            {
                strategic[cell] = new StrategicHex(cell, TerrainKind.Water, HexRole.Sea, new LandMass(100, [], []), default);
                continue;
            }

            bool isFirstOfHome = index % hexesPerHome == 0;
            ImmutableArray<HexCell> children = HexGrid.Children(cell, resolutions.Tactical);
            for (int child = 0; child < children.Length; child++)
            {
                tactical[children[child]] = new TacticalCell(
                    isFirstOfHome && child == 1 ? TerrainKind.Coastal : TerrainKind.Plains, child < urbanCellsPerHex, isFirstOfHome && child == 0, isFirstOfHome && child == 1);
            }

            strategic[cell] = new StrategicHex(
                cell, isFirstOfHome ? TerrainKind.Coastal : TerrainKind.Plains, HexRole.MemberLand, new LandMass(10, [1], []),
                new HexInfrastructure(urbanCellsPerHex, isFirstOfHome ? 1 : 0, isFirstOfHome ? 1 : 0));
        }

        for (int home = 0; home < homes; home++)
        {
            homeRegions.Add(new HomeRegion($"home{home + 1}", $"Home {home + 1}", [.. disk.Skip(home * hexesPerHome).Take(hexesPerHome).Order()]));
        }

        var profile = new MapProfile("test_map", "Test Map", resolutions, MapCatalog.Global.Rules, MapCatalog.Global.Scaleranks, homes);
        return new GameMap(
            profile, [.. homeRegions], strategic.ToImmutableSortedDictionary(), tactical.ToFrozenDictionary(),
            FrozenDictionary<HexCell, BirthCountry>.Empty, FrozenDictionary<HexCell, OriginArea>.Empty)
        {
            FeatureCells = FeatureCellIndex.Build(tactical, resolutions),
        };
    }

    /// <summary>Makes a copy of a map in which every home hex has one terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test have a home with only land or only sea.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: A map whose home hexes all have the given terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map to copy.</param>
    /// <param name="terrain">The terrain of every home hex.</param>
    public static GameMap WithHomeTerrain(GameMap map, TerrainKind terrain)
    {
        ArgumentNullException.ThrowIfNull(map);
        HashSet<HexCell> homeHexes = [.. map.Homes.SelectMany(home => home.Hexes)];
        return map with
        {
            Hexes = map.Hexes.ToImmutableSortedDictionary(pair => pair.Key, pair => homeHexes.Contains(pair.Key) ? pair.Value with { Terrain = terrain } : pair.Value),
        };
    }
}
