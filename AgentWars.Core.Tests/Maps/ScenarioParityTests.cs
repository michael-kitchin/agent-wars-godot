using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Compares the port's loaded maps with the maps that the reference itself loaded.</summary>
/// <remarks>
/// <para>Purpose: Runs the loader on every map and compares the profile, homes, strategic hexes, infrastructure and the feature hash with the golden file, and reports the first different hexes by cell.</para>
/// <para>When to use: Runs with the core tests and takes about a minute.</para>
/// <para>Expected outcome: All 24 maps equal the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ScenarioParityTests
{
    /// <summary>The most differences to print for one map.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a failure message short.</para>
    /// <para>When to use: By the comparison.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxShown = 5;

    /// <summary>The map IDs of the golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the theory with one case for each map.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: 24 IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> MapIds => new(ScenarioGolden.Maps().Select(entry => entry.Text(0)));

    /// <summary>Loads one map and compares it with the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the map once, then lists every difference found.</para>
    /// <para>When to use: One case for each of the 24 maps.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [MemberData(nameof(MapIds))]
    public void LoadedMapEqualsTheReferences(string mapId)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
        JsonElement golden = ScenarioGolden.Maps().Single(entry => entry.Text(0) == mapId).Answer;

        List<string> differences = [.. ProfileDifferences(map.Profile, golden.GetProperty("profile")), .. HomeDifferences(map, golden.GetProperty("homes")),
            .. HexDifferences(map, golden.GetProperty("hexes")), .. FeatureDifferences(map, golden.GetProperty("features"))];
        foreach (GoldenCase start in ScenarioGolden.Starts().Where(entry => entry.Text(0) == mapId))
        {
            differences.AddRange(ScenarioStartComparison.Differences(map, start).Select(difference => $"start {start.Args[1]}: {difference}"));
        }

        Assert.True(differences.Count == 0, $"{mapId}: {differences.Count} differences. First: " + string.Join("; ", differences.Take(MaxShown)));
    }

    /// <summary>Compares the profile.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the names, resolutions, home loss share, economy and scaleranks.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: A list of differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="profile">The port's profile.</param>
    /// <param name="golden">The reference's profile.</param>
    private static List<string> ProfileDifferences(MapProfile profile, JsonElement golden)
    {
        JsonElement rules = golden.GetProperty("rules");
        JsonElement ranks = golden.GetProperty("scaleranks");
        (string Name, double Expected, double Actual)[] numbers =
        [
            ("strategicResolution", golden.GetProperty("strategicResolution").GetDouble(), profile.Resolutions.Strategic),
            ("tacticalResolution", golden.GetProperty("tacticalResolution").GetDouble(), profile.Resolutions.Tactical),
            ("controlWinMinUrbanShare", golden.GetProperty("controlWinMinUrbanShare").GetDouble(), profile.HomeLossShare),
            ("infantryCost", rules.GetProperty("infantryCost").GetDouble(), profile.Rules.InfantryCost),
            ("armorCost", rules.GetProperty("armorCost").GetDouble(), profile.Rules.ArmorCost),
            ("navalCost", rules.GetProperty("navalCost").GetDouble(), profile.Rules.NavalCost),
            ("airCost", rules.GetProperty("airCost").GetDouble(), profile.Rules.AirCost),
            ("missileCost", rules.GetProperty("missileCost").GetDouble(), profile.Rules.MissileCost),
            ("missileRangeHexes", rules.GetProperty("missileRangeHexes").GetDouble(), profile.Rules.MissileRangeHexes),
            ("armorMinUrbanCells", rules.GetProperty("armorMinUrbanCells").GetDouble(), profile.Rules.ArmorMinUrbanCells),
            ("airMinUrbanCells", rules.GetProperty("airMinUrbanCells").GetDouble(), profile.Rules.AirMinUrbanCells),
            ("navalMinUrbanCells", rules.GetProperty("navalMinUrbanCells").GetDouble(), profile.Rules.NavalMinUrbanCells),
            ("advancedMinUrbanCells", rules.GetProperty("advancedMinUrbanCells").GetDouble(), profile.Rules.AdvancedMinUrbanCells),
            ("strategicStrikeUrbanCells", rules.GetProperty("strategicStrikeUrbanCells").GetDouble(), profile.Rules.StrategicStrikeUrbanCells),
            ("urbanOverlay", ranks.GetProperty("urbanOverlay").GetDouble(), profile.Scaleranks.UrbanOverlay),
            ("airport", ranks.GetProperty("airport").GetDouble(), profile.Scaleranks.Airport),
            ("seaport", ranks.GetProperty("seaport").GetDouble(), profile.Scaleranks.Seaport),
            ("cityLabel", ranks.GetProperty("cityLabel").GetDouble(), profile.Scaleranks.CityLabel),
        ];
        List<string> differences = [.. numbers.Where(number => number.Expected != number.Actual).Select(number => $"profile {number.Name} {number.Actual} not {number.Expected}")];
        string name = golden.GetProperty("displayName").GetString() ?? string.Empty;
        if (!string.Equals(name, profile.DisplayName, StringComparison.Ordinal))
        {
            differences.Add($"profile name '{profile.DisplayName}' not '{name}'");
        }

        return differences;
    }

    /// <summary>Compares the home regions.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the IDs, names and sorted hexes of each home, in order.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: A list of differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="golden">The reference's homes.</param>
    private static List<string> HomeDifferences(GameMap map, JsonElement golden)
    {
        List<string> differences = [];
        JsonElement[] homes = [.. golden.EnumerateArray()];
        if (homes.Length != map.Homes.Length)
        {
            return [$"{map.Homes.Length} homes, not {homes.Length}"];
        }

        for (int index = 0; index < homes.Length; index++)
        {
            string id = homes[index].GetProperty("id").GetString() ?? string.Empty;
            HomeRegion home = map.Homes[index];
            string[] expected = [.. homes[index].GetProperty("hexes").EnumerateArray().Select(cell => cell.GetString() ?? string.Empty)];
            string[] actual = [.. home.Hexes.Select(cell => cell.ToString())];
            if (id != home.Id || homes[index].GetProperty("displayName").GetString() != home.DisplayName || !expected.SequenceEqual(actual))
            {
                differences.Add($"home {home.Id} differs from {id}: {actual.Length} hexes, not {expected.Length}");
            }
        }

        return differences;
    }

    /// <summary>Compares the strategic hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Checks each hex's terrain, role and infrastructure, and that no hex is missing or extra.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: A list of differences by cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="golden">The reference's hexes.</param>
    private static List<string> HexDifferences(GameMap map, JsonElement golden)
    {
        List<string> differences = [];
        JsonElement[] rows = [.. golden.EnumerateArray()];
        if (rows.Length != map.Hexes.Count)
        {
            differences.Add($"{map.Hexes.Count} hexes, not {rows.Length}");
        }

        foreach (JsonElement row in rows)
        {
            string cellText = row[0].GetString() ?? string.Empty;
            if (!map.Hexes.TryGetValue(HexCell.Parse(cellText), out StrategicHex? hex))
            {
                differences.Add($"hex {cellText} is missing");
                continue;
            }

            string? role = row[2].ValueKind == JsonValueKind.Null ? null : row[2].GetString();
            string actualRole = hex.Role switch { HexRole.None => string.Empty, HexRole.MemberLand => "member_land", HexRole.Sea => "sea", _ => "neutral_border" };
            int[] counts = [row[3].GetInt32(), row[4].GetInt32(), row[5].GetInt32()];
            if (TerrainKindNames.Of(hex.Terrain) != row[1].GetString() || actualRole != (role ?? string.Empty)
                || !counts.SequenceEqual([hex.Infrastructure.UrbanCells, hex.Infrastructure.Airports, hex.Infrastructure.Seaports]))
            {
                differences.Add($"hex {cellText} is {TerrainKindNames.Of(hex.Terrain)}/{actualRole}/{hex.Infrastructure} and not {row}");
            }
        }

        return differences;
    }

    /// <summary>Compares the feature count and hash.</summary>
    /// <remarks>
    /// <para>Purpose: Builds one line for each tactical cell that is urban or has an airport or seaport, sorted by cell, and compares the count and the SHA-256.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: A list of differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="golden">The reference's count and hash.</param>
    private static List<string> FeatureDifferences(GameMap map, JsonElement golden)
    {
        string[] lines =
        [
            .. map.TacticalCells
                .Where(pair => pair.Value.IsUrban || pair.Value.IsAirport || pair.Value.IsSeaport)
                .OrderBy(pair => pair.Key)
                .Select(pair => string.Create(CultureInfo.InvariantCulture,
                    $"{pair.Key},{TerrainKindNames.Of(pair.Value.Terrain)},{(pair.Value.IsUrban ? 1 : 0)},{(pair.Value.IsAirport ? 1 : 0)},{(pair.Value.IsSeaport ? 1 : 0)}\n")),
        ];
        string hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(lines))));
        List<string> differences = [];
        if (lines.Length != golden.GetProperty("count").GetInt32())
        {
            differences.Add($"{lines.Length} feature cells, not {golden.GetProperty("count").GetInt32()}");
        }

        if (hash != golden.GetProperty("sha256").GetString())
        {
            differences.Add($"feature hash {hash} is not {golden.GetProperty("sha256").GetString()}");
        }

        return differences;
    }
}
