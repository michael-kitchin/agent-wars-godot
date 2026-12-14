using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Diplomacy;

/// <summary>Cleans the trust and threat scores of a stance.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>cleanRelationshipScore</c>: a score is a whole number from 0 to 4, written as a number or as numeric text, and anything else is null.</para>
/// <para>When to use: When a reply's stance is read.</para>
/// <para>Expected outcome: The score, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class RelationshipScores
{
    /// <summary>The highest score.</summary>
    /// <remarks>
    /// <para>Purpose: Names the limit of the scale.</para>
    /// <para>When to use: By <see cref="Clean"/>.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Max = 4;

    /// <summary>Matches the text of a decimal number that JavaScript's <c>Number</c> accepts.</summary>
    /// <remarks>
    /// <para>Purpose: Reads numeric text the way the reference does.</para>
    /// <para>When to use: By <see cref="ParseText"/>.</para>
    /// <para>Expected outcome: A match for an optional sign, digits with an optional fraction or exponent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^[+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DecimalText();

    /// <summary>Cleans a score.</summary>
    /// <remarks>
    /// <para>Purpose: A number or numeric text that is a whole number from 0 to 4 counts, and the rest is null.</para>
    /// <para>When to use: When a stance is read from a reply.</para>
    /// <para>Expected outcome: The score, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The value of the reply's field, or null.</param>
    public static int? Clean(JsonNode? raw)
    {
        string? text = JsValues.Text(raw);
        double? numeric = text is null ? JsValues.Number(raw) : ReplyJsonText.JsTrim(text).Length > 0 ? ParseText(text) : null;
        return numeric is { } number && Math.Floor(number) == number && number >= 0 && number <= Max ? (int)number : null;
    }

    /// <summary>Converts text to a number as JavaScript's <c>Number</c> does, for the forms that can be a score.</summary>
    /// <remarks>
    /// <para>Purpose: Reads decimal, hexadecimal, octal and binary text after the white space is trimmed.</para>
    /// <para>When to use: By <see cref="Clean"/>.</para>
    /// <para>Expected outcome: The number, or null for text that is not a number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static double? ParseText(string text)
    {
        string trimmed = ReplyJsonText.JsTrim(text);
        if (trimmed.Length > 2 && trimmed[0] == '0' && "xXoObB".Contains(trimmed[1], StringComparison.Ordinal))
        {
            int radix = char.ToLowerInvariant(trimmed[1]) switch { 'x' => 16, 'o' => 8, _ => 2 };
            double total = 0;
            foreach (char digit in trimmed.AsSpan(2))
            {
                int place = digit is >= '0' and <= '9' ? digit - '0' : digit is >= 'a' and <= 'f' ? digit - 'a' + 10 : digit is >= 'A' and <= 'F' ? digit - 'A' + 10 : 99;
                if (place >= radix)
                {
                    return null;
                }

                total = (total * radix) + place;
            }

            return total;
        }

        return DecimalText().IsMatch(trimmed) && double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : null;
    }
}
