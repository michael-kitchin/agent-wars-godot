using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentWars.Core.Text;

/// <summary>Writes JSON as JavaScript's <c>JSON.stringify</c> does.</summary>
/// <remarks>
/// <para>Purpose: Tool answers and prompts hold JSON that the reference wrote with <c>JSON.stringify</c>, and the model, the exported golden data and the save file compare it as text. It leaves out fields that are <c>undefined</c>, keeps <c>null</c>, writes <c>5</c> for <c>5.0</c>, keeps the order of an object's fields, and does not escape <c>é</c>, <c>'</c>, <c>&lt;</c> or <c>/</c>.</para>
/// <para>When to use: Wherever the reference calls <c>JSON.stringify</c> for text that a model or a test reads. Use <c>System.Text.Json</c> for data the port alone reads.</para>
/// <para>Expected outcome: The text that Node 24 gives, with no spaces, or with the indent that <c>JSON.stringify(value, null, indent)</c> gives.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> for a value with no JSON form.</para>
/// </remarks>
public static class ReferenceJson
{
    /// <summary>Marks a field that JavaScript would hold as <c>undefined</c>.</summary>
    /// <remarks>
    /// <para>Purpose: <c>JSON.stringify</c> leaves such a field out of an object and writes <c>null</c> in an array.</para>
    /// <para>When to use: As the value of an object entry that is optional.</para>
    /// <para>Expected outcome: No text for an object entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static object Undefined { get; } = new();

    /// <summary>Writes a value.</summary>
    /// <remarks>
    /// <para>Purpose: The text of <c>JSON.stringify</c>.</para>
    /// <para>When to use: For a value that is null, a bool, a string, a number, a <see cref="JsonNode"/>, a <see cref="JsonElement"/>, a list of values, or a list of <see cref="KeyValuePair{TKey, TValue}"/> of text and value, which is an object.</para>
    /// <para>Expected outcome: The JSON text.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for any other type.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    /// <param name="indent">The spaces for each level, or 0 for one line.</param>
    public static string Write(object? value, int indent = 0)
    {
        StringBuilder text = new();
        Append(text, value, indent, 0);
        return text.ToString();
    }

    /// <summary>Writes one value.</summary>
    /// <remarks>
    /// <para>Purpose: The recursion of <see cref="Write"/>.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: The text is appended.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for a type with no JSON form.</para>
    /// </remarks>
    /// <param name="text">The text so far.</param>
    /// <param name="value">The value.</param>
    /// <param name="indent">The spaces for each level.</param>
    /// <param name="depth">The level.</param>
    private static void Append(StringBuilder text, object? value, int indent, int depth)
    {
        switch (value)
        {
            case null:
                text.Append("null");
                break;
            case JsonNode node:
                Append(text, FromNode(node), indent, depth);
                break;
            case JsonElement element:
                Append(text, FromElement(element), indent, depth);
                break;
            case bool flag:
                text.Append(flag ? "true" : "false");
                break;
            case string content:
                AppendString(text, content);
                break;
            case double number:
                text.Append(double.IsFinite(number) ? ReferenceNumbers.ToText(number) : "null");
                break;
            case float number:
                text.Append(float.IsFinite(number) ? ReferenceNumbers.ToText(number) : "null");
                break;
            case sbyte or byte or short or ushort or int or uint or long or ulong or decimal:
                text.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                break;
            case IEnumerable<KeyValuePair<string, object?>> fields:
                AppendObject(text, fields, indent, depth);
                break;
            case IEnumerable items:
                AppendArray(text, items.Cast<object?>().ToList(), indent, depth);
                break;
            default:
                throw new ArgumentException($"{value.GetType().Name} has no JSON form.", nameof(value));
        }
    }

    /// <summary>Writes an object.</summary>
    /// <remarks>
    /// <para>Purpose: Fields keep their order, and a field that is <see cref="Undefined"/> is left out.</para>
    /// <para>When to use: By <see cref="Append"/>.</para>
    /// <para>Expected outcome: Braces, or <c>{}</c> with no field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text so far.</param>
    /// <param name="fields">The fields.</param>
    /// <param name="indent">The spaces for each level.</param>
    /// <param name="depth">The level.</param>
    private static void AppendObject(StringBuilder text, IEnumerable<KeyValuePair<string, object?>> fields, int indent, int depth)
    {
        List<KeyValuePair<string, object?>> kept = [.. fields.Where(field => !ReferenceEquals(field.Value, Undefined))];
        if (kept.Count == 0)
        {
            text.Append("{}");
            return;
        }

        text.Append('{');
        for (int index = 0; index < kept.Count; index++)
        {
            text.Append(index > 0 ? "," : string.Empty).Append(Break(indent, depth + 1));
            AppendString(text, kept[index].Key);
            text.Append(indent > 0 ? ": " : ":");
            Append(text, kept[index].Value, indent, depth + 1);
        }

        text.Append(Break(indent, depth)).Append('}');
    }

    /// <summary>Writes an array.</summary>
    /// <remarks>
    /// <para>Purpose: An <see cref="Undefined"/> item becomes <c>null</c>, as in JavaScript.</para>
    /// <para>When to use: By <see cref="Append"/>.</para>
    /// <para>Expected outcome: Brackets, or <c>[]</c> with no item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text so far.</param>
    /// <param name="items">The items.</param>
    /// <param name="indent">The spaces for each level.</param>
    /// <param name="depth">The level.</param>
    private static void AppendArray(StringBuilder text, List<object?> items, int indent, int depth)
    {
        if (items.Count == 0)
        {
            text.Append("[]");
            return;
        }

        text.Append('[');
        for (int index = 0; index < items.Count; index++)
        {
            text.Append(index > 0 ? "," : string.Empty).Append(Break(indent, depth + 1));
            Append(text, ReferenceEquals(items[index], Undefined) ? null : items[index], indent, depth + 1);
        }

        text.Append(Break(indent, depth)).Append(']');
    }

    /// <summary>Gives the line break and the indent before an item.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing at all when the text is on one line.</para>
    /// <para>When to use: By the object and array writers.</para>
    /// <para>Expected outcome: A newline and spaces, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="indent">The spaces for each level.</param>
    /// <param name="depth">The level.</param>
    private static string Break(int indent, int depth) => indent > 0 ? "\n" + new string(' ', indent * depth) : string.Empty;

    /// <summary>Writes a string as <c>JSON.stringify</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: Only the quote, the backslash and the control characters are escaped, a lone surrogate is written as <c>\udXXX</c> in lower case, and every other character is kept as it is.</para>
    /// <para>When to use: By the writers.</para>
    /// <para>Expected outcome: The quoted text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text so far.</param>
    /// <param name="content">The string.</param>
    private static void AppendString(StringBuilder text, string content)
    {
        text.Append('"');
        for (int index = 0; index < content.Length; index++)
        {
            char character = content[index];
            switch (character)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\b': text.Append("\\b"); break;
                case '\f': text.Append("\\f"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                case < ' ':
                    text.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    break;
                default:
                    if (char.IsHighSurrogate(character) && index + 1 < content.Length && char.IsLowSurrogate(content[index + 1]))
                    {
                        text.Append(character).Append(content[++index]);
                    }
                    else if (char.IsSurrogate(character))
                    {
                        text.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        text.Append(character);
                    }

                    break;
            }
        }

        text.Append('"');
    }

    /// <summary>Turns a JSON node into plain values.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the writer treat parsed JSON like any value.</para>
    /// <para>When to use: By <see cref="Append"/>.</para>
    /// <para>Expected outcome: Values of the kinds that the writer knows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    private static object? FromNode(JsonNode node) => node switch
    {
        JsonObject fields => fields.Select(field => KeyValuePair.Create(field.Key, field.Value is null ? null : (object?)field.Value)).ToList(),
        JsonArray items => items.Select(item => item is null ? null : (object?)item).ToList(),
        _ => FromElement(JsonDocument.Parse(node.ToJsonString()).RootElement),
    };

    /// <summary>Turns a JSON element into plain values.</summary>
    /// <remarks>
    /// <para>Purpose: A number is read as a double and written again like JavaScript, as <c>JSON.parse</c> followed by <c>JSON.stringify</c> would do.</para>
    /// <para>When to use: By <see cref="Append"/>.</para>
    /// <para>Expected outcome: Values of the kinds that the writer knows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="element">The element.</param>
    private static object? FromElement(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().Select(field => KeyValuePair.Create(field.Name, (object?)field.Value)).ToList(),
        JsonValueKind.Array => element.EnumerateArray().Select(item => (object?)item).ToList(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };
}
