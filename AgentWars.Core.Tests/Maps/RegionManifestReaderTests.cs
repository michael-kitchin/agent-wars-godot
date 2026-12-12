using System.Globalization;
using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the map catalog and the regional manifest reader.</summary>
/// <remarks>
/// <para>Purpose: Guards this behavior: tests the map catalog and the regional manifest reader.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The assertions hold.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RegionManifestReaderTests
{
    /// <summary>The infantry cost of each shipped regional manifest, from the reference's own test.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the infantry cost of each shipped regional manifest, from the reference's own test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, int> ExpectedInfantry = new(StringComparer.Ordinal)
    {
        ["australia_new_zealand"] = 9, ["caribbean"] = 12, ["central_america"] = 11, ["central_asia"] = 18, ["eastern_asia"] = 30,
        ["eastern_europe"] = 17, ["horn_and_great_lakes"] = 11, ["libya_egypt_sudan"] = 14, ["maghreb"] = 19, ["middle_africa_north"] = 9,
        ["middle_africa_south"] = 8, ["northern_america"] = 20, ["northern_europe"] = 25, ["south_america"] = 10, ["south_eastern_asia"] = 9,
        ["southern_africa"] = 17, ["southern_east_africa"] = 10, ["southern_asia_east"] = 20, ["southern_asia_west"] = 35, ["southern_europe"] = 40, ["west_africa_coast"] = 16,
        ["western_asia_north"] = 20, ["western_europe"] = 60,
    };

    /// <summary>The passage IDs that each regional manifest must carry, from the reference's own test.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the passage IDs that each regional manifest must carry, from the reference's own test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string[]> ExpectedPassages = new(StringComparer.Ordinal)
    {
        ["horn_and_great_lakes"] = ["bab_el_mandeb"], ["libya_egypt_sudan"] = ["suez_canal"], ["maghreb"] = ["strait_of_gibraltar"],
        ["northern_america"] = ["hudson_strait"], ["south_america"] = ["panama_canal"], ["southern_asia_west"] = ["strait_of_hormuz"],
        ["southern_europe"] = ["strait_of_gibraltar"], ["western_asia_north"] = ["turkish_straits"],
        ["western_europe"] = ["danish_straits", "st_georges_channel"],
    };

    /// <summary>The maximum number of sides of each map, from the table in the multiplayer document.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the maximum number of sides of each map, from the table in the multiplayer document.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, int> ExpectedMaxSides = new(StringComparer.Ordinal)
    {
        ["global"] = 6, ["northern_america"] = 6, ["southern_europe"] = 6, ["eastern_europe"] = 5, ["south_america"] = 5,
        ["australia_new_zealand"] = 3, ["central_asia"] = 3, ["libya_egypt_sudan"] = 3, ["maghreb"] = 3, ["middle_africa_south"] = 3,
        ["northern_europe"] = 3, ["southern_asia_west"] = 3,
        ["caribbean"] = 4, ["central_america"] = 4, ["eastern_asia"] = 4, ["horn_and_great_lakes"] = 4, ["middle_africa_north"] = 4,
        ["south_eastern_asia"] = 4, ["southern_africa"] = 4, ["southern_asia_east"] = 4, ["southern_east_africa"] = 4,
        ["west_africa_coast"] = 4, ["western_asia_north"] = 4, ["western_europe"] = 4,
    };

    /// <summary>Makes the JSON of a small manifest and lets a test change it.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: makes the JSON of a small manifest and lets a test change it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RegionManifestJson Manifest(string schema = "1.2.0", int armorCost = 20, Action<JsonObject>? change = null)
    {
        var document = new JsonObject
        {
            ["schema_version"] = schema, ["region_id"] = "western_europe", ["display_name"] = "Western Europe", ["res_s"] = 3, ["res_t"] = 6,
            ["scalerank_policy"] = new JsonObject { ["urban_overlay_max"] = 7, ["major_airport_max"] = 5, ["major_seaport_max"] = 5, ["city_label_max"] = 6 },
            ["hexes"] = new JsonArray(
                new JsonObject { ["h3_index"] = "83391afffffffff", ["role"] = "sea" },
                new JsonObject { ["h3_index"] = "8339adfffffffff", ["role"] = "land", ["side_group_id"] = "a" }),
            ["side_groups"] = new JsonArray(
                new JsonObject { ["id"] = "a", ["display_name"] = "A" }, new JsonObject { ["id"] = "b", ["display_name"] = "B" }),
            ["economy"] = new JsonObject
            {
                ["infantry_cost"] = 10, ["armor_cost"] = armorCost, ["naval_cost"] = 50, ["air_cost"] = 30, ["missile_cost"] = 100,
                ["armor_min_urban_cells"] = 2, ["air_min_urban_cells"] = 4, ["naval_min_urban_cells"] = 5,
                ["advanced_min_urban_cells"] = 10, ["strategic_strike_urban_cells"] = 4, ["missile_range_hexes"] = 5,
            },
        };
        change?.Invoke(document);
        return PackReader.Parse<RegionManifestJson>(document.ToJsonString(), "sample");
    }

    /// <summary>Reads the shipped manifests that exist, without the folder of notes that has none.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: reads the shipped manifests that exist, without the folder of notes that has none.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<(string Id, string Zip)> ShippedManifests() =>
        Directory.GetDirectories(Path.Combine(PackFolder.Root(), "regions"))
            .Select(folder => (Id: Path.GetFileName(folder), Zip: Path.Combine(folder, "region_manifest.json.zip")))
            .Where(entry => File.Exists(entry.Zip))
            .OrderBy(entry => entry.Id, StringComparer.Ordinal);

    /// <summary>A manifest without naval passages has none.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a manifest without naval passages has none.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AManifestWithoutPassagesHasNone() => Assert.Empty(RegionManifestReader.Check(Manifest(), "sample").NavalPassages);

    /// <summary>Naval passages are read with their hexes in order.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: naval passages are read with their hexes in order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PassagesKeepTheirHexOrder()
    {
        RegionManifest manifest = RegionManifestReader.Check(Manifest(change: json => json["naval_passages"] = new JsonArray(
            new JsonObject { ["id"] = "strait", ["display_name"] = "Strait", ["hexes"] = new JsonArray("8339adfffffffff", "83391afffffffff") })), "sample");

        NavalPassage passage = Assert.Single(manifest.NavalPassages);
        Assert.Equal("strait", passage.Id);
        Assert.Equal(["8339adfffffffff", "83391afffffffff"], passage.Hexes.Select(cell => cell.ToString()));
    }

    /// <summary>A passage with a hex off the map, or without an ID, is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a passage with a hex off the map, or without an ID, is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadPassagesAreRefused()
    {
        InvalidDataException offMap = Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(change: json =>
            json["naval_passages"] = new JsonArray(new JsonObject { ["id"] = "strait", ["display_name"] = "Strait", ["hexes"] = new JsonArray("8339a0fffffffff") })), "sample"));
        Assert.Contains("is not on the map", offMap.Message, StringComparison.Ordinal);
        InvalidDataException noId = Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(change: json =>
            json["naval_passages"] = new JsonArray(new JsonObject { ["id"] = "", ["display_name"] = "Strait", ["hexes"] = new JsonArray("8339adfffffffff") })), "sample"));
        Assert.Contains("needs an id", noId.Message, StringComparison.Ordinal);
    }

    /// <summary>Schema versions compare as integers, and a bad part is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: schema versions compare as integers, and a bad part is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SchemaVersionsCompareAsIntegers()
    {
        Assert.True(RegionManifestReader.CompareSchemaVersions("1.1.0", "1.2.0") < 0);
        Assert.True(RegionManifestReader.CompareSchemaVersions("1.2.0", "1.10.0") < 0);
        Assert.Equal(0, RegionManifestReader.CompareSchemaVersions("1.2.0", "1.2"));
        Assert.Throws<FormatException>(() => RegionManifestReader.CompareSchemaVersions("1.2.beta", "1.2.0"));
    }

    /// <summary>A manifest older than 1.2.0 is out of date.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a manifest older than 1.2.0 is out of date.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOldManifestIsOutOfDate()
    {
        Assert.Contains("regional pack is out of date (schema 1.1.0)", Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest("1.1.0"), "sample")).Message, StringComparison.Ordinal);
        Assert.Contains("sample: schema_version", Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest("1.x"), "sample")).Message, StringComparison.Ordinal);
    }

    /// <summary>Armor that is not twice infantry is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: armor that is not twice infantry is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorMustCostTwiceInfantry() =>
        Assert.Contains("economy.armor_cost must be 2 × infantry_cost", Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(armorCost: 19), "sample")).Message, StringComparison.Ordinal);

    /// <summary>A missile cost that is not ten times infantry is refused, and the missile range is read.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a missile cost that is not ten times infantry is refused, and the missile range is read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissileCostAndRangeAreChecked()
    {
        RegionManifest manifest = RegionManifestReader.Check(Manifest(), "sample");
        Assert.Equal(100, manifest.Rules.MissileCost);
        Assert.Equal(5, manifest.Rules.MissileRangeHexes);
        Assert.Contains("missile_cost must be 10 × infantry_cost", Assert.Throws<InvalidDataException>(() =>
            RegionManifestReader.Check(Manifest(change: json => json["economy"]?["missile_cost"] = 90), "sample")).Message, StringComparison.Ordinal);
    }

    /// <summary>Roles map to the port's roles, and an unknown role is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: roles map to the port's roles, and an unknown role is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RolesAreMapped()
    {
        RegionManifest manifest = RegionManifestReader.Check(Manifest(), "sample");
        Assert.Equal([HexRole.Sea, HexRole.MemberLand], manifest.Hexes.Select(hex => hex.Role));
        Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(change: json => json["hexes"]?[0]?["role"] = "swamp"), "sample"));
    }

    /// <summary>Fewer than two side groups, or a repeated group ID, is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: fewer than two side groups, or a repeated group ID, is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideGroupsAreChecked()
    {
        Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(change: json => json["side_groups"] = new JsonArray(new JsonObject { ["id"] = "a", ["display_name"] = "A" })), "sample"));
        Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(change: json => json["side_groups"] = new JsonArray(
            new JsonObject { ["id"] = "a", ["display_name"] = "A" }, new JsonObject { ["id"] = "a", ["display_name"] = "B" })), "sample"));
    }

    /// <summary>A blank region ID, a missing field and a bad zip all fail with a message that names the file.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a blank region ID, a missing field and a bad zip all fail with a message that names the file.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlankAndMissingFieldsAreRefused()
    {
        Assert.Throws<InvalidDataException>(() => RegionManifestReader.Check(Manifest(change: json => json["region_id"] = "  "), "sample"));
        Assert.Throws<InvalidDataException>(() => Manifest(change: json => json.Remove("economy")));
        string missing = Path.Combine(Path.GetTempPath(), "no-such-pack.json.zip");
        Assert.Contains("no-such-pack.json.zip", Assert.Throws<InvalidDataException>(() => RegionManifestReader.Read(missing)).Message, StringComparison.Ordinal);
    }

    /// <summary>Every catalog region has a manifest folder, and every manifest folder is in the catalog.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: every catalog region has a manifest folder, and every manifest folder is in the catalog.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CatalogAndFoldersAgree()
    {
        string[] folders = [.. ShippedManifests().Select(entry => entry.Id)];
        Assert.Equal(MapCatalog.Ids.Skip(1).Order(StringComparer.Ordinal), folders);
        Assert.Equal("global", MapCatalog.Ids[0]);
        Assert.Equal(24, MapCatalog.Ids.Length);
        Assert.False(MapCatalog.Exists("../global"));
        Assert.False(MapCatalog.Exists(null));
    }

    /// <summary>Every shipped manifest reads, matches its folder and the catalog, and has the expected infantry cost and passages.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: every shipped manifest reads, matches its folder and the catalog, and has the expected infantry cost and passages.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShippedManifestsAreValid()
    {
        foreach ((string id, string zip) in ShippedManifests())
        {
            RegionManifest manifest = RegionManifestReader.Read(zip);
            Assert.Equal(id, manifest.Id);
            Assert.Equal(MapCatalog.TryGetResolutions(id), manifest.Resolutions);
            Assert.Equal(ExpectedInfantry[id], manifest.Rules.InfantryCost);
            Assert.Equal(ExpectedPassages.GetValueOrDefault(id, []), manifest.NavalPassages.Select(passage => passage.Id));
            foreach (NavalPassage passage in manifest.NavalPassages)
            {
                for (int index = 1; index < passage.Hexes.Length; index++)
                {
                    Assert.Contains(passage.Hexes[index], HexGrid.Disk(passage.Hexes[index - 1], 1));
                }
            }

            Assert.Equal(manifest.Hexes.Select(hex => hex.Cell).Order(), manifest.Hexes.Select(hex => hex.Cell));
            Assert.InRange(manifest.Hexes.Length, 242, 608);
        }
    }

    /// <summary>Every map's maximum number of sides equals the table in the multiplayer document.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: every map's maximum number of sides equals the table in the multiplayer document.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MaxSidesMatchTheDocument()
    {
        Dictionary<string, int> actual = new(StringComparer.Ordinal) { [MapCatalog.GlobalId] = MapCatalog.Global.MaxSides };
        foreach ((string id, string zip) in ShippedManifests())
        {
            actual[id] = RegionManifestReader.Read(zip).ToProfile().MaxSides;
        }

        Assert.Equal(24, ExpectedMaxSides.Count);
        Assert.Equal(ExpectedMaxSides.OrderBy(pair => pair.Key, StringComparer.Ordinal), actual.OrderBy(pair => pair.Key, StringComparer.Ordinal));
    }

    /// <summary>The global profile holds the reference's economy, and the home loss shares are 0.8 and 0.9.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the global profile holds the reference's economy, and the home loss shares are 0.8 and 0.9.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGlobalProfileHoldsTheReferencesNumbers()
    {
        MapProfile global = MapCatalog.Global;
        Assert.Equal([20, 40, 100, 60, 200, 12], [global.Rules.InfantryCost, global.Rules.ArmorCost, global.Rules.NavalCost, global.Rules.AirCost, global.Rules.MissileCost, global.Rules.MissileRangeHexes]);
        Assert.Equal([2, 5, 10, 21, 9], [global.Rules.ArmorMinUrbanCells, global.Rules.AirMinUrbanCells, global.Rules.NavalMinUrbanCells, global.Rules.AdvancedMinUrbanCells, global.Rules.StrategicStrikeUrbanCells]);
        Assert.Equal(new MapScaleranks(5, 5, 5, 6), global.Scaleranks);
        Assert.Equal(0.8, global.HomeLossShare);
        Assert.Equal(0.9, RegionManifestReader.Check(Manifest(), "sample").ToProfile().HomeLossShare);
        Assert.Equal(2, RegionManifestReader.Check(Manifest(), "sample").ToProfile().MaxSides);
        Assert.Equal("6", global.MaxSides.ToString(CultureInfo.InvariantCulture));
    }
}
