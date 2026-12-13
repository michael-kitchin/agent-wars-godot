using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Parses JSON that a model or a provider wrote.</summary>
/// <remarks>
/// <para>Purpose: A model that stops at its reply size can end in the middle of a character that JSON writes as two escapes, such as an emoji. JavaScript reads the half that is left, while .NET throws <see cref="InvalidOperationException"/> when the text is read. This parser replaces such a half with U+FFFD, so the rest of the reply is not lost.</para>
/// <para>When to use: For every body from OpenRouter, instead of <see cref="JsonDocument.Parse(string, JsonDocumentOptions)"/>.</para>
/// <para>Expected outcome: A document whose strings can all be read.</para>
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
        return JsonDocument.Parse(EscapePattern().Replace(text, match => match.Groups["half"].Success ? @"\ufffd" : match.Value));
    }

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
