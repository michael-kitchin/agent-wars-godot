using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>The get_map tool of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>executeGetMap</c> in its tactical form: the map around one cell of the battle, clipped to the battle's cells.</para>
/// <para>When to use: When a battle consultation calls get_map.</para>
/// <para>Expected outcome: The center, the radius, the cell count and the fenced grid, or an error that names the radius or the cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleMapTool
{
    /// <summary>The largest radius the tool accepts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>GET_MAP_RADIUS_MAX</c>.</para>
    /// <para>When to use: When the radius is checked.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RadiusMax = 8;

    /// <summary>Answers a get_map call in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the radius and the center and draws the disk.</para>
    /// <para>When to use: When a battle consultation calls get_map.</para>
    /// <para>Expected outcome: The answer, or an error object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="view">The battle view</param>
    public static JsonObject Run(JsonNode? arguments, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Answering a get_map call in battle {0}", view.Battle.Id);
        if (Radius(arguments) is not { } radius)
        {
            return ToolArguments.Error($"radius must be an integer from 0 to {RadiusMax}.");
        }

        const string offMap = "That cell is not on this battle map.";
        HexCell? center = ToolArguments.Text(arguments, "center") is { } code && ToolHexCodes.HasCodeShape(code) ? view.Area.TryCell(code) : null;
        if (center is not { } cell)
        {
            return ToolArguments.Error(offMap);
        }

        ImmutableArray<HexCell> disk = [.. HexGrid.Disk(cell, radius).Where(view.Area.Contains)];
        return new JsonObject
        {
            ["status"] = "ok",
            ["center"] = view.Area.TryCode(cell),
            ["radius"] = radius,
            ["cellCount"] = disk.Length,
            ["map"] = BattleMapWindow.Fenced(view, disk),
        };
    }

    /// <summary>Reads the radius argument.</summary>
    /// <remarks>
    /// <para>Purpose: A missing radius means the window's own, and a value that is not a whole number from 0 to 8 is refused.</para>
    /// <para>When to use: Before the center is read.</para>
    /// <para>Expected outcome: The radius, or null when the argument is illegal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    private static int? Radius(JsonNode? arguments)
    {
        if (!ToolArguments.Has(arguments, "radius"))
        {
            return BattleMapWindow.Radius;
        }

        return ToolArguments.Find(arguments, "radius") is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out double number) && ToolArguments.IsWholeIn(number, 0, RadiusMax)
            ? (int)number
            : null;
    }
}
