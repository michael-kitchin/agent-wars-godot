using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentWars.Core.Briefings;

/// <summary>Reads loosely typed fields of a tool answer.</summary>
/// <remarks>
/// <para>Purpose: The briefing sections read the answers of tools such as query_production the way the reference does, by checking the kind of each field.</para>
/// <para>When to use: By the briefing sections that read JSON rows.</para>
/// <para>Expected outcome: Static readers that return null or a default for a missing or mistyped field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class JsonFields
{
    /// <summary>Reads a text field.</summary>
    /// <remarks>
    /// <para>Purpose: Only a JSON string counts.</para>
    /// <para>When to use: For text fields.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object, or null.</param>
    /// <param name="name">The field name.</param>
    public static string? Text(JsonObject? row, string name) =>
        row?[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    /// <summary>Reads a numeric field.</summary>
    /// <remarks>
    /// <para>Purpose: A number may be held as an integer or a double, so it is read from its text.</para>
    /// <para>When to use: For numeric fields.</para>
    /// <para>Expected outcome: The number, or the fallback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object, or null.</param>
    /// <param name="name">The field name.</param>
    /// <param name="fallback">The value for a missing or mistyped field.</param>
    public static double Number(JsonObject? row, string name, double fallback = 0) =>
        row?[name] is JsonValue value && value.GetValueKind() == JsonValueKind.Number ? double.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture) : fallback;

    /// <summary>Reads a true flag.</summary>
    /// <remarks>
    /// <para>Purpose: Only a JSON true counts.</para>
    /// <para>When to use: For flags.</para>
    /// <para>Expected outcome: True or false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object, or null.</param>
    /// <param name="name">The field name.</param>
    public static bool Flag(JsonObject? row, string name) => row?[name] is JsonValue value && value.GetValueKind() == JsonValueKind.True;

    /// <summary>Reads an array of objects.</summary>
    /// <remarks>
    /// <para>Purpose: Rows of a table are objects.</para>
    /// <para>When to use: For array fields.</para>
    /// <para>Expected outcome: The objects, or none when the field is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object, or null.</param>
    /// <param name="name">The field name.</param>
    public static IReadOnlyList<JsonObject> Objects(JsonObject? row, string name) => row?[name] is JsonArray array ? [.. array.OfType<JsonObject>()] : [];

    /// <summary>Reads an array of texts.</summary>
    /// <remarks>
    /// <para>Purpose: Lists such as the available unit types are arrays of texts.</para>
    /// <para>When to use: For array fields.</para>
    /// <para>Expected outcome: The texts, or none when the field is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object, or null.</param>
    /// <param name="name">The field name.</param>
    public static IReadOnlyList<string> Texts(JsonObject? row, string name) =>
        row?[name] is JsonArray array ? [.. array.Select(node => node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : node?.ToJsonString() ?? string.Empty)] : [];
}
