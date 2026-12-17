using System.IO.Compression;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Checks the optional pack of road and railway sides.</summary>
/// <remarks>
/// <para>Purpose: Proves that the loader reads the pack for the global map and a region, that its sides agree with the battles that the reference exported, and that a map without the pack still loads.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cell counts measured on the shipped packs, and the exported sides equal to the loaded ones.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RoadRailSidesTests
{
    /// <summary>The global map and Western Europe load the cells that their packs hold.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the number of cells with sides, which was counted once with Python on each zip.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 18,761 cells on the global map and 19,560 on Western Europe, each with the same cells in both dictionaries and six flags on a cell with a known road.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Theory]
    [InlineData("global", 18761, "8401205ffffffff", "010010")]
    [InlineData("western_europe", 19560, "86182980fffffff", "000101")]
    public void ThePackLoadsItsCells(string mapId, int cells, string cell, string roadSides)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);

        Assert.Equal(cells, map.RoadSides.Count);
        Assert.Equal(map.RoadSides.Keys.Order(), map.RailSides.Keys.Order());
        Assert.Equal(roadSides, Text(map.RoadSides[HexCell.Parse(cell)]));
    }

    /// <summary>The exported battles hold the sides that the loader reads.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order of the flags and the choice of cells against the reference itself.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: For every start case, the road and railway side strings of the exported snapshot equal the loaded ones, and the snapshot lists exactly the footprint cells that the pack covers.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheExportedBattlesHoldTheLoadedSides()
    {
        var maps = new Dictionary<string, GameMap>(StringComparer.Ordinal);
        int checkedCells = 0;
        foreach (GoldenCase start in ExportedBattles.Starts().Where(start => start.Result is { } result && result.GetProperty("snapshot").ValueKind == JsonValueKind.Object))
        {
            string mapId = start.Args[0].GetProperty("mapId").GetString()!;
            if (!maps.TryGetValue(mapId, out GameMap? map))
            {
                map = maps[mapId] = GameMapLoader.Load(PackFolder.Root(), mapId);
            }

            JsonElement snapshot = start.Result!.Value.GetProperty("snapshot");
            Dictionary<string, string> road = Pairs(snapshot.GetProperty("tacticalRoadSidesByH3"));
            Dictionary<string, string> rail = Pairs(snapshot.GetProperty("tacticalRailSidesByH3"));
            foreach (string name in snapshot.GetProperty("tacticalChildH3Indexes").EnumerateArray().Select(item => item.GetString()!))
            {
                HexCell cell = HexCell.Parse(name);
                Assert.Equal(map.RoadSides.ContainsKey(cell), road.ContainsKey(name));
                if (road.TryGetValue(name, out string? exported))
                {
                    Assert.Equal(Text(map.RoadSides[cell]), exported);
                    Assert.Equal(Text(map.RailSides[cell]), rail[name]);
                    checkedCells++;
                }
            }
        }

        Assert.True(checkedCells > 1000, $"Only {checkedCells} cells were compared.");
    }

    /// <summary>A map without the pack loads with no sides.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the pack stays optional, as in the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Western Europe loads from a copy of its folder without the road and railway side pack, with empty dictionaries and its other data intact.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMapWithoutThePackLoadsWithNoSides()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("agent-wars-no-sides-");
        try
        {
            string source = Path.Combine(PackFolder.Root(), "regions", "western_europe");
            string target = Directory.CreateDirectory(Path.Combine(root.FullName, "regions", "western_europe")).FullName;
            foreach (string file in Directory.GetFiles(source, "*.zip").Where(file => !Path.GetFileName(file).Contains("road_rail_sides", StringComparison.Ordinal)))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
            }

            GameMap map = GameMapLoader.Load(root.FullName, "western_europe");

            Assert.Empty(map.RoadSides);
            Assert.Empty(map.RailSides);
            Assert.NotEmpty(map.Hexes);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A damaged pack gives no sides instead of stopping the load.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reference's choice to log and go on when the pack cannot be read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Building from a pack whose masks differ in length throws <see cref="InvalidDataException"/>, and the loader turns that into empty sides.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADamagedPackGivesNoSides()
    {
        var bad = new RoadRailSidesPackJson("1.1.0", 6, [new RoadRailSidesRecordJson("86182980fffffff", [true, false, false, false, false, false], [false, false, false, false, false])]);
        Assert.Throws<InvalidDataException>(() => RoadRailSidesReader.Build(bad, "test", 6));
        Assert.Throws<InvalidDataException>(() => RoadRailSidesReader.Build(bad with { Resolution = 5 }, "test", 6));

        DirectoryInfo root = Directory.CreateTempSubdirectory("agent-wars-bad-sides-");
        try
        {
            string source = Path.Combine(PackFolder.Root(), "regions", "western_europe");
            string target = Directory.CreateDirectory(Path.Combine(root.FullName, "regions", "western_europe")).FullName;
            foreach (string file in Directory.GetFiles(source, "*.zip").Where(file => !Path.GetFileName(file).Contains("road_rail_sides", StringComparison.Ordinal)))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
            }

            using (ZipArchive archive = ZipFile.Open(Path.Combine(target, "terrain_res_t_road_rail_sides.json.zip"), ZipArchiveMode.Create))
            using (var writer = new StreamWriter(archive.CreateEntry("terrain_res_t_road_rail_sides.json").Open()))
            {
                writer.Write("{ \"schema_version\": \"1.1.0\", \"resolution\": 6, \"records\": [ { \"h3_index\": \"86182980fffffff\", \"road_sides\": [true], \"rail_sides\": [true] } ] }");
            }

            GameMap map = GameMapLoader.Load(root.FullName, "western_europe");
            Assert.Empty(map.RoadSides);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Writes the flags of one cell as a string of 0 and 1.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the sides in the form that the battle export uses.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: One character for each side, in the pack's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The flags of a cell.</param>
    private static string Text(RoadRailSides sides) => string.Concat(sides.Flags.Select(flag => flag ? '1' : '0'));

    /// <summary>Reads a list of <c>[cell, sides]</c> pairs into a dictionary.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the exported snapshot easy to look up by cell.</para>
    /// <para>When to use: By <see cref="TheExportedBattlesHoldTheLoadedSides"/>.</para>
    /// <para>Expected outcome: One entry for each pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pairs">The exported pairs.</param>
    private static Dictionary<string, string> Pairs(JsonElement pairs) =>
        pairs.EnumerateArray().ToDictionary(pair => pair[0].GetString()!, pair => pair[1].GetString()!, StringComparer.Ordinal);
}
