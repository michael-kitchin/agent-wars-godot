using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Writes the table of the seat's own callback subscriptions.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>activeCallbacksSection.ts</c>. The commander sees which triggers it set and when a timer fires.</para>
/// <para>When to use: Once for each briefing, under the Active Callbacks heading.</para>
/// <para>Expected outcome: A table with one row for each subscription, or one row that says none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ActiveCallbacksSection
{
    /// <summary>The header row of the callbacks table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the two columns, the event and its details.</para>
    /// <para>When to use: By <see cref="Build"/> as the first line of the table.</para>
    /// <para>Expected outcome: A markdown table row with the Event and Details columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Header = "| Event | Details |";

    /// <summary>The separator row under the callbacks table header.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the lines a markdown table by giving each of the two columns its divider.</para>
    /// <para>When to use: By <see cref="Build"/> as the second line of the table.</para>
    /// <para>Expected outcome: A markdown separator row for two columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Separator = "| --- | --- |";

    /// <summary>Writes the table.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each subscription, in the order they were made.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The table text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subscriptions">The seat's subscriptions.</param>
    /// <param name="codes">The hex codes of the map.</param>
    public static string Build(IReadOnlyList<CallbackSubscription> subscriptions, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        return Build(subscriptions, cell => CodeOf(codes, cell));
    }

    /// <summary>Writes the table with any source of hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: A tactical battle names its cells with the codes of its own area, so the table takes the lookup instead of the strategic map's codes.</para>
    /// <para>When to use: By the battle briefing, and by the map form of <see cref="Build(IReadOnlyList{CallbackSubscription}, MapCodes)"/>.</para>
    /// <para>Expected outcome: The table text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subscriptions">The seat's subscriptions.</param>
    /// <param name="codeOf">Gives the code of a cell, or null when the cell has none.</param>
    public static string Build(IReadOnlyList<CallbackSubscription> subscriptions, Func<HexCell, string?> codeOf)
    {
        ArgumentNullException.ThrowIfNull(subscriptions);
        ArgumentNullException.ThrowIfNull(codeOf);
        return subscriptions.Count == 0
            ? $"{Header}\n{Separator}\n| — | None. |"
            : string.Join('\n', [Header, Separator, .. subscriptions.Select(sub => $"| {sub.EventType} | {Line(sub, codeOf)} |")]);
    }

    /// <summary>Writes the details of one subscription.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCallbackLine</c>: a timer says when it fires, a unit event names its unit and a hex event names its hex in the map's code.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The details text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sub">The subscription.</param>
    /// <param name="codes">The hex codes of the map.</param>
    public static string Line(CallbackSubscription sub, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        return Line(sub, cell => CodeOf(codes, cell));
    }

    /// <summary>Writes the details of one subscription with any source of hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: The core of <see cref="Line(CallbackSubscription, MapCodes)"/>, so a battle can name cells in its own codes.</para>
    /// <para>When to use: By <see cref="Build(IReadOnlyList{CallbackSubscription}, Func{HexCell, string?})"/>.</para>
    /// <para>Expected outcome: The details text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sub">The subscription.</param>
    /// <param name="codeOf">Gives the code of a cell, or null when the cell has none.</param>
    public static string Line(CallbackSubscription sub, Func<HexCell, string?> codeOf)
    {
        ArgumentNullException.ThrowIfNull(sub);
        JsonObject parameters = ParseParameters(sub.Parameters);
        string? Param(string name) => parameters[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
        string Any(string name) => parameters[name] is { } node ? Coerce(node) : string.Empty;
        switch (sub.EventType)
        {
            case "turns" when parameters["n"] is JsonValue { } turns && turns.GetValueKind() == JsonValueKind.Number:
                return $"turns({ReferenceNumbers.ToText(TurnCount(turns))}) → fires turn {ReferenceNumbers.ToText(sub.SubscribedTurn + TurnCount(turns))}";
            case "unit_engaged" or "unit_destroyed" or "unit_arrived":
                return $"{sub.EventType}({Param("unitId") ?? Param("side") ?? "?"})";
            case "threat_escalation":
                return $"threat_escalation({Param("unitId") ?? "?"}, {Param("severity") ?? string.Empty})";
            case "territory_changed":
                string hexId = Any("hexId");
                return hexId.Length > 0 ? $"territory_changed({Territory(hexId, codeOf)})" : "territory_changed";
            case "infrastructure_destroyed":
                string targetType = Any("targetType");
                string h3 = Any("h3Index");
                string cell = h3.Length > 0 ? Territory(h3, codeOf) : string.Empty;
                if (targetType.Length > 0 && cell.Length > 0)
                {
                    return $"infrastructure_destroyed({targetType}, {cell})";
                }

                return targetType.Length > 0 ? $"infrastructure_destroyed({targetType})"
                    : cell.Length > 0 ? $"infrastructure_destroyed({cell})"
                    : "unfiltered (any targetType, any hex) — re-subscribe with event infrastructure_destroyed and no params";
            default:
                return $"{sub.EventType}({ReferenceJson.Write(Sanitize(parameters, codeOf))})";
        }
    }

    /// <summary>Reads a numeric parameter.</summary>
    /// <remarks>
    /// <para>Purpose: A parsed number may be held as an integer or a double.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The numeric value.</param>
    private static double TurnCount(JsonValue value) => double.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Parses the stored parameters.</summary>
    /// <remarks>
    /// <para>Purpose: The table stores them as JSON text.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The object, or an empty object when the text is not an object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static JsonObject ParseParameters(string text)
    {
        try
        {
            return JsonNode.Parse(text) as JsonObject ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Writes a parameter as JavaScript's <c>String</c> would.</summary>
    /// <remarks>
    /// <para>Purpose: Numbers and texts print plain.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The parameter.</param>
    private static string Coerce(JsonNode node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : ReferenceJson.Write(node);

    /// <summary>Names a territory by code.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTerritoryTarget</c>. A code stays, and a stored hex becomes its code.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The code, or the text <c>specified territory</c> when the hex is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexId">The stored hex or code.</param>
    /// <param name="codeOf">Gives the code of a cell, or null when the cell has none.</param>
    private static string Territory(string hexId, Func<HexCell, string?> codeOf) => hexId.Length == 2 && hexId.All(character => character is >= 'A' and <= 'Z' or >= '0' and <= '9') ? hexId : CodeOf(hexId, codeOf) ?? "specified territory";

    /// <summary>Finds the code of a stored hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>briefingCodeForStoredHex</c>.</para>
    /// <para>When to use: By the sanitising and <see cref="Territory"/>.</para>
    /// <para>Expected outcome: The code, or null when the text is not a hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    /// <param name="codeOf">Gives the code of a cell, or null when the cell has none.</param>
    private static string? CodeOf(string text, Func<HexCell, string?> codeOf) =>
        HexCell.TryParse(text) is { } cell ? codeOf(cell) : null;

    /// <summary>Finds the code of a cell on the strategic map.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the map's codes, which throw for a cell the map does not have.</para>
    /// <para>When to use: By the map forms of <see cref="Build(IReadOnlyList{CallbackSubscription}, MapCodes)"/> and <see cref="Line(CallbackSubscription, MapCodes)"/>.</para>
    /// <para>Expected outcome: The code, or null when the map has no such cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The hex codes of the map.</param>
    /// <param name="cell">The cell.</param>
    private static string? CodeOf(MapCodes codes, HexCell cell)
    {
        try
        {
            return codes.Code(cell);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Replaces each stored hex in the parameters by its code.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sanitizeCallbackParamsForPrompt</c>, which walks arrays and objects.</para>
    /// <para>When to use: By <see cref="Line"/> for events with no special line.</para>
    /// <para>Expected outcome: A copy of the parameters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The parameter.</param>
    /// <param name="codeOf">Gives the code of a cell, or null when the cell has none.</param>
    private static JsonNode? Sanitize(JsonNode? node, Func<HexCell, string?> codeOf)
    {
        switch (node)
        {
            case JsonObject obj:
                var copy = new JsonObject();
                foreach (KeyValuePair<string, JsonNode?> pair in obj)
                {
                    copy[pair.Key] = Sanitize(pair.Value, codeOf);
                }

                return copy;
            case JsonArray array:
                return new JsonArray([.. array.Select(item => Sanitize(item, codeOf))]);
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                return JsonValue.Create(CodeOf(value.GetValue<string>(), codeOf) ?? value.GetValue<string>());
            default:
                return node?.DeepClone();
        }
    }
}
