using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings.Map;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>The get_map tool.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>executeGetMap</c>, strategic mode. It draws the same map as the briefing around a hex the commander names.</para>
/// <para>When to use: Called by the tool runner.</para>
/// <para>Expected outcome: The center, the radius, the number of hexes and the drawing, or the reference's error.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapTool
{
    /// <summary>The largest radius a call may ask for.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>GET_MAP_RADIUS_MAX</c>.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RadiusMax = 8;

    /// <summary>Answers a call of get_map.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the radius first and the center second, as the reference does.</para>
    /// <para>When to use: For each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering a get_map call");
        int? radius = Radius(arguments);
        if (radius is not { } steps)
        {
            return ToolArguments.Error($"radius must be an integer from 0 to {RadiusMax}.");
        }

        const string offMap = "That cell is not on the map.";
        HexCell? center = ToolArguments.Text(arguments, "center") is { } code && ToolHexCodes.HasCodeShape(code) ? workspace.View.Codes.TryCell(code) : null;
        if (center is not { } hex || !workspace.Map.Hexes.ContainsKey(hex))
        {
            return ToolArguments.Error(offMap);
        }

        ImmutableArray<HexCell> disk = [.. HexGrid.Disk(hex, steps).Where(workspace.Map.Hexes.ContainsKey)];
        (string blocks, _) = StrategicMapWindow.Render(workspace.View, disk);
        return new JsonObject { ["status"] = "ok", ["center"] = workspace.View.Codes.Code(hex), ["radius"] = steps, ["cellCount"] = disk.Length, ["map"] = blocks };
    }

    /// <summary>Reads the radius argument.</summary>
    /// <remarks>
    /// <para>Purpose: A missing radius is the default. Anything but a whole number from 0 to 8 is refused, a JSON null included.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The radius, or null for a bad one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments.</param>
    private static int? Radius(JsonNode? arguments)
    {
        if (!ToolArguments.Has(arguments, "radius"))
        {
            return StrategicMapWindow.Radius;
        }

        return ToolArguments.Find(arguments, "radius") is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out double number) && ToolArguments.IsWholeIn(number, 0, RadiusMax)
            ? (int)number
            : null;
    }
}
