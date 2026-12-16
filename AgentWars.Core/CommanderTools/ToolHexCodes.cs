using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Text;

namespace AgentWars.Core.CommanderTools;

/// <summary>Reads the hex codes in the arguments of a tool call.</summary>
/// <remarks>
/// <para>Purpose: A model names a hex by its two-character code, and the host turns it into a cell. The reference turns a code into latitude and longitude, and the port goes straight to the cell.</para>
/// <para>When to use: Called by the commander tools before they run.</para>
/// <para>Expected outcome: A gate that refuses an unknown code, and a reader for a hex argument.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ToolHexCodes
{
    /// <summary>The message of a call that names a code the map does not have.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model that the code is wrong.</para>
    /// <para>When to use: Returned by <c>Gate</c>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string InvalidCode = "Invalid briefing hex code in tool arguments.";

    /// <summary>The message of a hex argument that is not a code.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model how to name a hex.</para>
    /// <para>When to use: Returned by <c>Read</c>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotACode = "hex must be provided as a two-character briefing code from the operational map per the tool schema (decoded to a map cell before this check).";

    /// <summary>The arguments that hold a hex code, by tool.</summary>
    /// <remarks>
    /// <para>Purpose: The reference decodes these keys and no others.</para>
    /// <para>When to use: Read by <c>Gate</c>.</para>
    /// <para>Expected outcome: The tool names and their keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string[]> KeysByTool = new(StringComparer.Ordinal)
    {
        ["plan_route"] = ["destination"],
        ["check_distance"] = ["from", "to"],
        ["get_map"] = ["center"],
        ["assess_hex"] = ["position"],
        ["estimate_combat"] = ["targetHex"],
        ["set_build_queue"] = ["hex"],
        ["query_production"] = ["hex"],
        ["query_mercenaries"] = ["hex"],
        ["hire_mercenaries"] = ["hex"],
    };

    /// <summary>Tells whether a text has the shape of a hex code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference decodes only text of that shape.</para>
    /// <para>When to use: Called by <c>Gate</c> and <c>Read</c>.</para>
    /// <para>Expected outcome: True for two upper-case letters or digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text</param>
    public static bool HasCodeShape(string text) => text.Length == 2 && text.All(character => character is >= 'A' and <= 'Z' or >= '0' and <= '9');

    /// <summary>Checks the hex codes of a call.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses the whole call when a code of the right shape is not on the map.</para>
    /// <para>When to use: Called before a tool runs.</para>
    /// <para>Expected outcome: The error answer, or null when the call may run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="toolName">The tool</param>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="codes">The codes of the map</param>
    public static JsonObject? Gate(string toolName, JsonNode? arguments, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        return Gate(toolName, arguments, codes.IsValid);
    }

    /// <summary>Checks the hex codes of a call against any rule of validity.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has its own codes, so the check takes a test for a code instead of a map's codes.</para>
    /// <para>When to use: Called before a tool runs.</para>
    /// <para>Expected outcome: The error answer, or null when the call may run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="toolName">The tool</param>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="isValid">Tells whether a code of the right shape is on the map</param>
    public static JsonObject? Gate(string toolName, JsonNode? arguments, Func<string, bool> isValid)
    {
        ArgumentNullException.ThrowIfNull(isValid);
        GameLog.Trace("Checking the hex codes of {0}", toolName);
        if (arguments is not JsonObject || !KeysByTool.TryGetValue(toolName, out string[]? keys))
        {
            return null;
        }

        foreach (string key in keys)
        {
            if (ToolArguments.Text(arguments, key) is { } code && HasCodeShape(code) && !isValid(code))
            {
                return ToolArguments.Error(InvalidCode);
            }
        }

        return null;
    }

    /// <summary>Reads the hex argument of a call.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a tool the cell, or the reference's error.</para>
    /// <para>When to use: Called by the tools that take a hex.</para>
    /// <para>Expected outcome: The cell, or null with the message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="codes">The codes of the map</param>
    /// <param name="error">The message when there is no cell</param>
    public static HexCell? Read(JsonNode? arguments, MapCodes codes, out string? error)
    {
        ArgumentNullException.ThrowIfNull(codes);
        error = null;
        if (ToolArguments.Text(arguments, "hex") is { } code && HasCodeShape(code) && codes.TryCell(code) is { } cell)
        {
            return cell;
        }

        error = NotACode;
        return null;
    }

    /// <summary>Writes a cell as its code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference turns every position in an answer back into a code.</para>
    /// <para>When to use: Called by the tools when they write an answer.</para>
    /// <para>Expected outcome: The code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The codes of the map</param>
    /// <param name="cell">The cell</param>
    public static string Code(MapCodes codes, HexCell cell) => codes.Code(cell);

    /// <summary>Finds the hex that the reference shows for a position it never stored.</summary>
    /// <remarks>
    /// <para>Purpose: The reference fills a missing next move of a stored route with the point 0, 0, and then turns that point into the nearest map hex. A model sees that hex's code as the next move of an order that stays put, so the port shows the same code.</para>
    /// <para>When to use: By the tool that lists standing orders, for an order with a stored route and no next move.</para>
    /// <para>Expected outcome: The map hex whose rounded center is nearest to latitude 0 and longitude 0, the first in cell order on a tie.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    public static HexCell NearestToOrigin(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Trace("Finding the hex nearest to latitude 0 and longitude 0");
        HexCell best = map.Hexes.Keys.First();
        double bestDistance = double.PositiveInfinity;
        foreach (HexCell cell in map.Hexes.Keys)
        {
            LatLng center = HexGrid.Center(cell);
            double latitude = ReferenceNumbers.Round(center.Latitude * 1000) / 1000;
            double longitude = ReferenceNumbers.Round(center.Longitude * 1000) / 1000;
            double distance = (latitude * latitude) + (longitude * longitude);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = cell;
            }
        }

        return best;
    }
}
