using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Replies;

/// <summary>Finds the JSON object in the text of a model's reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>orderResponseJsonText.ts</c> and the candidate search of <c>parseOrdersResponse</c>: models wrap the envelope in prose, in a fence, or add comments, and the reader must still find it.</para>
/// <para>When to use: First, by <see cref="ReplyReader"/>.</para>
/// <para>Expected outcome: The first candidate that parses as an object, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class ReplyJsonText
{
    /// <summary>Matches a fenced code block, with or without a <c>json</c> tag.</summary>
    /// <remarks>
    /// <para>Purpose: Models often put the envelope in a fence, so the block's inner text is a candidate.</para>
    /// <para>When to use: By <see cref="Candidates"/>.</para>
    /// <para>Expected outcome: A regular expression whose first group is the text inside the fence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"```(?:json)?\s*([\s\S]*?)```", RegexOptions.CultureInvariant)]
    private static partial Regex Fence();

    /// <summary>Removes <c>//</c> and <c>/* */</c> comments that are outside strings.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's stripJsonLikeComments. Single and double quoted strings are both honored, and a backslash escapes the next character inside one.</para>
    /// <para>When to use: Before a candidate is parsed.</para>
    /// <para>Expected outcome: The text without comments. A line comment keeps its line feed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static string StripComments(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder output = new();
        char quote = '\0';
        bool escape = false;
        bool lineComment = false;
        bool blockComment = false;
        for (int index = 0; index < text.Length; index++)
        {
            char current = text[index];
            char next = index + 1 < text.Length ? text[index + 1] : '\0';
            if (lineComment)
            {
                if (current == '\n')
                {
                    lineComment = false;
                    output.Append(current);
                }

                continue;
            }

            if (blockComment)
            {
                if (current == '*' && next == '/')
                {
                    blockComment = false;
                    index++;
                }

                continue;
            }

            if (escape)
            {
                output.Append(current);
                escape = false;
                continue;
            }

            if (quote != '\0')
            {
                output.Append(current);
                if (current == '\\')
                {
                    escape = true;
                }
                else if (current == quote)
                {
                    quote = '\0';
                }

                continue;
            }

            if (current is '"' or '\'')
            {
                quote = current;
                output.Append(current);
            }
            else if (current == '/' && next == '/')
            {
                lineComment = true;
                index++;
            }
            else if (current == '/' && next == '*')
            {
                blockComment = true;
                index++;
            }
            else
            {
                output.Append(current);
            }
        }

        return output.ToString();
    }

    /// <summary>Cuts the balanced <c>{...}</c> object that starts at or after an index.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's extractBalancedJsonObjectFrom. Braces inside double quoted strings do not count.</para>
    /// <para>When to use: On each candidate.</para>
    /// <para>Expected outcome: The object text, or null when there is no opening brace or it is never closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="startIndex">Where to start looking for the opening brace.</param>
    public static string? BalancedObjectFrom(string text, int startIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        int start = text.IndexOf('{', startIndex);
        if (start < 0)
        {
            return null;
        }

        int depth = 0;
        bool inString = false;
        bool escape = false;
        for (int index = start; index < text.Length; index++)
        {
            char current = text[index];
            if (inString)
            {
                if (escape)
                {
                    escape = false;
                }
                else if (current == '\\')
                {
                    escape = true;
                }
                else if (current == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (current == '"')
            {
                inString = true;
            }
            else if (current == '{')
            {
                depth++;
            }
            else if (current == '}' && --depth == 0)
            {
                return text[start..(index + 1)];
            }
        }

        return null;
    }

    /// <summary>Lists the texts to try, in the order the reference tries them.</summary>
    /// <remarks>
    /// <para>Purpose: The whole reply, then each fenced block from the last to the first, then the text from the last opening brace unless the reply starts as a JSON array.</para>
    /// <para>When to use: By <see cref="FindEnvelope"/>.</para>
    /// <para>Expected outcome: The candidates, never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The reply text.</param>
    public static IReadOnlyList<string> Candidates(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        string trimmed = JsTrim(content);
        List<string> candidates = [trimmed];
        MatchCollection fences = Fence().Matches(trimmed);
        for (int index = fences.Count - 1; index >= 0; index--)
        {
            string block = JsTrim(fences[index].Groups[1].Value);
            if (block.Length > 0)
            {
                candidates.Add(block);
            }
        }

        int lastBrace = trimmed.LastIndexOf('{');
        if (lastBrace >= 0 && !trimmed.TrimStart().StartsWith('['))
        {
            candidates.Add(JsTrim(trimmed[lastBrace..]));
        }

        return candidates;
    }

    /// <summary>Lists every object a reply could be, in the order the reference tries them.</summary>
    /// <remarks>
    /// <para>Purpose: Tries each candidate: a top-level array is skipped, the first balanced object is cut out, comments are removed, and the text must parse to an object whose <c>orders</c> is absent, null or an array. The reader takes the first one it accepts, so a later candidate still gets its turn when an earlier object is refused for another reason.</para>
    /// <para>When to use: By <see cref="ReplyReader"/>.</para>
    /// <para>Expected outcome: The objects, lazily, in order. Empty when no candidate qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The reply text.</param>
    public static IEnumerable<JsonObject> Envelopes(string content)
    {
        foreach (string raw in Candidates(content))
        {
            if (raw.TrimStart().StartsWith('[') && ParsesAsArray(StripComments(JsTrim(raw))))
            {
                continue;
            }

            string json = raw;
            int firstBrace = json.IndexOf('{', StringComparison.Ordinal);
            if (firstBrace >= 0)
            {
                json = BalancedObjectFrom(json, firstBrace) ?? LastBraceSpan(json[firstBrace..]) ?? json;
            }

            if (Parse(StripComments(json)) is JsonObject envelope && envelope["orders"] is null or JsonArray)
            {
                yield return envelope;
            }
        }
    }

    /// <summary>Trims the way JavaScript's <c>trim</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: .NET's <c>Trim</c> and JavaScript's differ on a few characters, such as the byte order mark. A reply read from a file or a stream can start with one.</para>
    /// <para>When to use: On the reply and on each candidate.</para>
    /// <para>Expected outcome: The text without leading and trailing white space and byte order marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static string JsTrim(string text) => text.Trim(JsSpace);

    /// <summary>The characters JavaScript's <c>trim</c> removes.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the white space and line terminator characters of the language, plus the byte order mark, so <see cref="JsTrim"/> trims the same text as the reference.</para>
    /// <para>When to use: By <see cref="JsTrim"/>.</para>
    /// <para>Expected outcome: The array of those characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly char[] JsSpace = [.. "\t\n\v\f\r \u00a0\u1680\u2000\u2001\u2002\u2003\u2004\u2005\u2006\u2007\u2008\u2009\u200a\u2028\u2029\u202f\u205f\u3000\ufeff"];

    /// <summary>Cuts the text after its last closing brace.</summary>
    /// <remarks>
    /// <para>Purpose: A reply with no balanced object, such as one that was cut off or has a stray brace, may still hold an object that ends at its last closing brace.</para>
    /// <para>When to use: By <see cref="Envelopes"/>, when <see cref="BalancedObjectFrom"/> finds nothing.</para>
    /// <para>Expected outcome: The text up to and including the last closing brace, or null when it has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, starting at the first opening brace.</param>
    private static string? LastBraceSpan(string text)
    {
        int end = text.LastIndexOf('}');
        return end < 0 ? null : text[..(end + 1)];
    }

    /// <summary>Tells whether a text is a JSON array.</summary>
    /// <remarks>
    /// <para>Purpose: A reply that is a bare array is not an envelope, and the reference skips such a candidate.</para>
    /// <para>When to use: By <see cref="Envelopes"/>, on a candidate that starts with a bracket.</para>
    /// <para>Expected outcome: True when the text parses and its top level is an array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    private static bool ParsesAsArray(string text) => Parse(text) is JsonArray;

    /// <summary>Parses a text as JSON without throwing on bad input.</summary>
    /// <remarks>
    /// <para>Purpose: Model text is often not valid JSON, and a candidate that fails to parse simply is not an envelope.</para>
    /// <para>When to use: By <see cref="Envelopes"/> and <see cref="ParsesAsArray"/>.</para>
    /// <para>Expected outcome: The parsed node, or null when the text is not valid JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    private static JsonNode? Parse(string text)
    {
        try
        {
            return ReplyJson.ParseNode(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
