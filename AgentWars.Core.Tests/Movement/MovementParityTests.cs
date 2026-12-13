using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Compares one-turn destinations with the reference's.</summary>
/// <remarks>
/// <para>Purpose: Runs every exported case of infantry, armor and ships on the global map and two regional maps.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All 570 destination lists are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MovementParityTests
{
    /// <summary>The maps that the export has moves for.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the theory with one case for each map.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: Three IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> MapIds => new(StrategicRulesGolden.Destinations().Select(entry => entry.Text(0)).Distinct(StringComparer.Ordinal));

    /// <summary>Checks the destinations of every exported unit on one map.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the map once and lists the first cases that differ.</para>
    /// <para>When to use: One case for each map.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [MemberData(nameof(MapIds))]
    public void DestinationsEqualTheReferences(string mapId)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
        var ground = new MovementGround(map, ImmutableDictionary<HexCell, HexInfrastructure>.Empty);
        List<string> differences = [];
        foreach (GoldenCase entry in StrategicRulesGolden.Destinations().Where(entry => entry.Text(0) == mapId))
        {
            UnitType type = Enum.Parse<UnitType>(entry.Text(1), ignoreCase: true);
            HexCell origin = HexCell.Parse(entry.Text(2));
            string[] expected = [.. entry.Answer.EnumerateArray().Select(cell => cell.GetString() ?? "")];
            string[] actual = [.. OneTurnMoves.Destinations(ground, type, origin, OneTurnMoves.RangeOf(type)).Select(cell => cell.ToString())];
            if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
            {
                differences.Add($"{type} {origin}: {actual.Length} found, {expected.Length} expected");
            }
        }

        Assert.True(differences.Count == 0, $"{mapId}: {differences.Count} differences. First: " + string.Join("; ", differences.Take(5)));
    }
}
