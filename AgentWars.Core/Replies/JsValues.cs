using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentWars.Core.Replies;

/// <summary>Reads JSON values the way the reference's JavaScript does.</summary>
/// <remarks>
/// <para>Purpose: The reader checks <c>typeof x === 'string'</c> and prints <c>String(x)</c> in drop reasons. This keeps those checks in one place.</para>
/// <para>When to use: By the readers of a reply.</para>
/// <para>Expected outcome: Null for a value of another kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class JsValues
{
    /// <summary>Gives the text of a string value.</summary>
    /// <remarks>
    /// <para>Purpose: <c>typeof x === 'string'</c>.</para>
    /// <para>When to use: Before reading a field as text.</para>
    /// <para>Expected outcome: The text, or null when the node is missing or not a string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    public static string? Text(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    /// <summary>Tells whether JavaScript counts a value as true.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads some flags of a reply with <c>??</c> and a truthiness test, so a string or a number can stand for a flag.</para>
    /// <para>When to use: For a flag the reference does not compare with <c>true</c>.</para>
    /// <para>Expected outcome: False for null, false, zero, not a number and the empty string. True for everything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The value.</param>
    public static bool Truthy(JsonNode? node) => node switch
    {
        null => false,
        JsonValue value when value.GetValueKind() == JsonValueKind.False => false,
        JsonValue value when value.GetValueKind() == JsonValueKind.Null => false,
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>().Length > 0,
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => value.GetValue<double>() != 0,
        _ => true,
    };

    /// <summary>Gives the trimmed text of a string value, or an empty string.</summary>
    /// <remarks>
    /// <para>Purpose: <c>typeof x === 'string' ? x.trim() : ''</c>.</para>
    /// <para>When to use: For ID fields.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    public static string Trimmed(JsonNode? node) => Text(node) is { } text ? ReplyJsonText.JsTrim(text) : string.Empty;

    /// <summary>Gives a number value.</summary>
    /// <remarks>
    /// <para>Purpose: <c>typeof x === 'number'</c>.</para>
    /// <para>When to use: For counts.</para>
    /// <para>Expected outcome: The number, or null for a missing or other value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    public static double? Number(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number ? double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture) : null;

    /// <summary>Writes a value the way <c>String(x)</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: Drop reasons name an action that may be missing or not a string.</para>
    /// <para>When to use: In a drop reason.</para>
    /// <para>Expected outcome: <c>undefined</c> for a missing field, <c>null</c>, the text, the number or boolean, <c>[object Object]</c> for an object, and the joined items of an array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    public static string Show(JsonNode? node) => node switch
    {
        null => "null",
        JsonObject => "[object Object]",
        JsonArray array => string.Join(',', array.Select(item => item is null ? string.Empty : Show(item))),
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        JsonValue value => value.ToJsonString(),
        _ => node.ToJsonString(),
    };

    /// <summary>Writes a field the way <c>String(row.field)</c> does, with a missing field as <c>undefined</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Separates a missing field from a field that is null.</para>
    /// <para>When to use: For the action of an order row.</para>
    /// <para>Expected outcome: The shown value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field.</param>
    public static string ShowField(JsonObject row, string name) => row.ContainsKey(name) ? Show(row[name]) : "undefined";
}
