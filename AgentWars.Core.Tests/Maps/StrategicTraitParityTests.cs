using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Compares the movement traits and sea access of every loaded map with the reference's.</summary>
/// <remarks>
/// <para>Purpose: Loads each of the 24 maps and checks the rugged, arctic, city and sea access hex lists against the exported ones.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The four lists of every map are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrategicTraitParityTests
{
    /// <summary>The map IDs of the golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the theory with one case for each map.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: 24 IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> MapIds => new(StrategicRulesGolden.Terrain().Select(entry => entry.Text(0)));

    /// <summary>Loads one map and compares its four hex lists.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the first cells that differ in each list.</para>
    /// <para>When to use: One case for each map.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [MemberData(nameof(MapIds))]
    public void TraitsEqualTheReferences(string mapId)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
        JsonElement golden = StrategicRulesGolden.Terrain().Single(entry => entry.Text(0) == mapId).Answer;
        Compare(golden, "rugged", [.. map.Hexes.Values.Where(hex => hex.Traits.IsRugged).Select(hex => hex.Cell.ToString())]);
        Compare(golden, "arctic", [.. map.Hexes.Values.Where(hex => hex.Traits.IsArctic).Select(hex => hex.Cell.ToString())]);
        Compare(golden, "city", [.. map.Hexes.Values.Where(hex => hex.Traits.IsCity).Select(hex => hex.Cell.ToString())]);
        Compare(golden, "seaAccess", [.. map.Hexes.Values.Where(hex => hex.HasSeaAccess).Select(hex => hex.Cell.ToString())]);
    }

    /// <summary>Compares one list.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the cells that only one side has.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: Returns when the lists are equal.</para>
    /// <para>Exceptions: Fails the test with the first differing cells.</para>
    /// </remarks>
    /// <param name="golden">The exported answer of the map.</param>
    /// <param name="name">The list name.</param>
    /// <param name="actual">The port's cells.</param>
    private static void Compare(JsonElement golden, string name, string[] actual)
    {
        HashSet<string> expected = [.. golden.GetProperty(name).EnumerateArray().Select(cell => cell.GetString() ?? "")];
        string[] missing = [.. expected.Except(actual).Order(StringComparer.Ordinal).Take(5)];
        string[] extra = [.. actual.Except(expected).Order(StringComparer.Ordinal).Take(5)];
        Assert.True(missing.Length == 0 && extra.Length == 0 && expected.Count == actual.Length, $"{name}: missing {string.Join(",", missing)}; extra {string.Join(",", extra)}; {expected.Count} expected, {actual.Length} found.");
    }
}
