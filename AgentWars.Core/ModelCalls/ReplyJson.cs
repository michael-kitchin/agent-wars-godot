using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Parses JSON that a model or a provider wrote.</summary>
/// <remarks>
/// <para>Purpose: A model that stops at its reply size can end in the middle of a character that JSON writes as two escapes, such as an emoji. JavaScript reads the half that is left, while .NET throws <see cref="InvalidOperationException"/> when the text is read. This parser replaces such a half with U+FFFD, so the rest of the reply is not lost.</para>
/// <para>When to use: For every body from OpenRouter, instead of <see cref="JsonDocument.Parse(string, JsonDocumentOptions)"/>, and for every JSON text a model wrote inside one, instead of <see cref="JsonNode.Parse(string, JsonNodeOptions?, JsonDocumentOptions)"/>.</para>
/// <para>Expected outcome: A document or a node whose strings can all be read and whose objects name each key once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ReplyJson
{
    /// <summary>Parses a text.</summary>
    /// <remarks>
    /// <para>Purpose: One place that repairs half characters before parsing.</para>
    /// <para>When to use: On a whole reply body, or on JSON inside one of its strings.</para>
    /// <para>Expected outcome: The document. The caller disposes it.</para>
    /// </remarks>
    /// <param name="text">The JSON text.</param>
    /// <exception cref="JsonException">The text is not JSON.</exception>
    public static JsonDocument Parse(string text)
    {
        GameLog.Trace("Parsing reply JSON of {0} characters", text.Length);
        string whole = LoneSurrogate().Replace(text, "\ufffd");
        return JsonDocument.Parse(EscapePattern().Replace(whole, match => match.Groups["half"].Success ? @"\ufffd" : match.Value));
    }

    /// <summary>Parses a text into nodes that can be read and changed.</summary>
    /// <remarks>
    /// <para>Purpose: A model sometimes writes one key twice in an object. JavaScript keeps the last value, while a <see cref="JsonObject"/> parsed by .NET throws <see cref="ArgumentException"/> when it is first read, which would lose the whole consultation.</para>
    /// <para>When to use: On the JSON of a final reply and on the arguments of a tool call.</para>
    /// <para>Expected outcome: The nodes, or null for the text <c>null</c>. A repeated key keeps its first place and its last value, as in JavaScript.</para>
    /// </remarks>
    /// <param name="text">The JSON text.</param>
    /// <exception cref="JsonException">The text is not JSON.</exception>
    public static JsonNode? ParseNode(string text)
    {
        using JsonDocument document = Parse(text);
        return NodeOf(document.RootElement);
    }

    /// <summary>Copies an element into a node.</summary>
    /// <remarks>
    /// <para>Purpose: Sets each key by name, so a repeated one replaces the earlier value.</para>
    /// <para>When to use: By <see cref="ParseNode"/>, for the root and each value below it. The parser limits how deep a text can nest.</para>
    /// <para>Expected outcome: A node that does not need the document any more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="element">The element.</param>
    private static JsonNode? NodeOf(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var record = new JsonObject();
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    record[property.Name] = NodeOf(property.Value);
                }

                return record;
            case JsonValueKind.Array:
                return new JsonArray([.. element.EnumerateArray().Select(NodeOf)]);
            case JsonValueKind.Null:
                return null;
            default:
                return JsonValue.Create(element.Clone());
        }
    }

    /// <summary>Matches a UTF-16 surrogate that has no partner in the text itself.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript reads a raw half of a pair, while .NET throws <see cref="ArgumentException"/> when it turns such a text into bytes. A model that stops at its reply size can leave one.</para>
    /// <para>When to use: By <see cref="Parse"/>, before the escapes are read.</para>
    /// <para>Expected outcome: One match for each half without its pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]", RegexOptions.CultureInvariant)]
    private static partial Regex LoneSurrogate();

    /// <summary>Matches a JSON escape, and names the group <c>half</c> when it is one half of a pair without the other.</summary>
    /// <remarks>
    /// <para>Purpose: Reads escapes from left to right, so a whole pair and an escaped backslash before the letter u are passed over.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: One match for each pair, half or other escape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"\\u[dD][89abAB][0-9a-fA-F]{2}\\u[dD][c-fC-F][0-9a-fA-F]{2}|(?<half>\\u[dD][89a-fA-F][0-9a-fA-F]{2})|\\.", RegexOptions.CultureInvariant)]
    private static partial Regex EscapePattern();
}
