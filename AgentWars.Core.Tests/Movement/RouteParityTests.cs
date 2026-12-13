using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Compares planned routes with the reference's.</summary>
/// <remarks>
/// <para>Purpose: Runs every exported route of infantry, armor and ships on the global map and two regional maps, without avoiding enemies.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All 2964 routes equal the reference's in cells, turns, first move, warnings, turn ends and refusal text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RouteParityTests
{
    /// <summary>The maps that the export has routes for.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the theory with one case for each map.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: Three IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> MapIds => new(StrategicRulesGolden.Routes().Select(entry => entry.Text(0)).Distinct(StringComparer.Ordinal));

    /// <summary>Checks every exported route of one map.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the map once and lists the first routes that differ.</para>
    /// <para>When to use: One case for each map.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [MemberData(nameof(MapIds))]
    public void RoutesEqualTheReferences(string mapId)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
        var ground = new MovementGround(map, ImmutableDictionary<HexCell, HexInfrastructure>.Empty);
        List<string> differences = [];
        foreach (GoldenCase entry in StrategicRulesGolden.Routes().Where(entry => entry.Text(0) == mapId))
        {
            UnitType type = Enum.Parse<UnitType>(entry.Text(1), ignoreCase: true);
            RouteResult result = RoutePlanner.Plan(ground, new RouteRequest(type, HexCell.Parse(entry.Text(2)), HexCell.Parse(entry.Text(3))) { Range = OneTurnMoves.RangeOf(type) });
            string? difference = Difference(entry.Answer, result);
            if (difference is not null)
            {
                differences.Add($"{type} {entry.Text(2)} to {entry.Text(3)}: {difference}");
            }
        }

        Assert.True(differences.Count == 0, $"{mapId}: {differences.Count} differences. First: " + string.Join("; ", differences.Take(5)));
    }

    /// <summary>Compares one route with the exported answer.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first field that differs.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="golden">The exported answer.</param>
    /// <param name="result">The port's result.</param>
    private static string? Difference(JsonElement golden, RouteResult result)
    {
        if (golden.TryGetProperty("error", out JsonElement error))
        {
            return string.Equals(error.GetString(), result.Problem, StringComparison.Ordinal) ? null : $"error '{result.Problem}' not '{error.GetString()}'";
        }

        if (result.Route is not { } route)
        {
            return $"refused with '{result.Problem}'";
        }

        string[] cells = [.. golden.GetProperty("cells").EnumerateArray().Select(cell => cell.GetString() ?? "")];
        string[] ends = [.. golden.GetProperty("ends").EnumerateArray().Select(cell => cell.GetString() ?? "")];
        string[] warnings = [.. golden.GetProperty("warnings").EnumerateArray().Select(text => text.GetString() ?? "")];
        if (!cells.SequenceEqual(route.Cells.Select(cell => cell.ToString()), StringComparer.Ordinal))
        {
            return "cells";
        }

        if (!ends.SequenceEqual(route.TurnEnds.Select(cell => cell.ToString()), StringComparer.Ordinal) || golden.GetProperty("turns").GetInt32() != route.Turns)
        {
            return "turns";
        }

        if (!string.Equals(golden.GetProperty("next").GetString(), route.NextMove.ToString(), StringComparison.Ordinal))
        {
            return "next move";
        }

        return warnings.SequenceEqual(route.Warnings, StringComparer.Ordinal) ? null : "warnings";
    }
}
