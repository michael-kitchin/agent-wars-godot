using System.Globalization;
using System.Text;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Seats;

/// <summary>Cleans the nicknames that players give to their sides.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>normalizeSideNickname</c> and <c>storedAiNickname</c>, so a nickname can never break a sentence in an update or a prompt.</para>
/// <para>When to use: Call <see cref="Normalize"/> on every nickname that comes from a client, and <see cref="ForAiSeat"/> when a match creates an AI seat.</para>
/// <para>Expected outcome: Text with only letters, marks, numbers, spaces and a few marks, at most 16 code points long, or an empty string.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Nicknames
{
    /// <summary>The most code points that a nickname may keep.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a nickname short enough to show in a label.</para>
    /// <para>When to use: By <see cref="Normalize"/>.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLength = 16;

    /// <summary>The right single quotation mark, which a nickname may contain.</summary>
    /// <remarks>
    /// <para>Purpose: Names the character U+2019, which is allowed beside the straight apostrophe.</para>
    /// <para>When to use: By <see cref="IsAllowed"/>.</para>
    /// <para>Expected outcome: The code point 0x2019.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RightSingleQuote = 0x2019;

    /// <summary>Cleans a nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Removes disallowed characters, collapses spaces, keeps 16 code points, and returns an empty string for words the update text already uses (<c>you</c>, <c>your</c>, <c>neutral</c>, and any name with <c> lost </c>, <c> took </c> or <c> and </c>).</para>
    /// <para>When to use: On every nickname before it is stored or shown.</para>
    /// <para>Expected outcome: The cleaned name, or an empty string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The text a player typed, or null.</param>
    public static string Normalize(string? value)
    {
        GameLog.Trace("Cleaning a nickname of {0} characters", value?.Length);
        if (value is null)
        {
            return string.Empty;
        }

        var kept = new StringBuilder();
        foreach (Rune rune in value.EnumerateRunes().Where(IsAllowed))
        {
            kept.Append(rune.ToString());
        }

        string cleaned = CollapseSpaces(kept.ToString()).Trim();
        var capped = new StringBuilder();
        foreach (Rune rune in cleaned.EnumerateRunes().Take(MaxLength))
        {
            capped.Append(rune.ToString());
        }

        string result = capped.ToString().Trim();
        string lower = result.ToLowerInvariant();
        bool reserved = lower is "you" or "your" or "neutral";
        bool breaksSentences = lower.Contains(" lost ", StringComparison.Ordinal)
            || lower.Contains(" took ", StringComparison.Ordinal)
            || lower.Contains(" and ", StringComparison.Ordinal);
        return reserved || breaksSentences ? string.Empty : result;
    }

    /// <summary>Decides which nickname an AI seat stores.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's screen fills in the home's short name, so a name equal to it was never chosen and is not stored.</para>
    /// <para>When to use: When a new match creates an AI seat.</para>
    /// <para>Expected outcome: The cleaned name, or null when it is empty or equals the cleaned short name of the home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The text a player typed, or null.</param>
    /// <param name="homeDisplayName">The display name of the seat's home.</param>
    public static string? ForAiSeat(string? value, string homeDisplayName)
    {
        GameLog.Trace("Choosing the stored nickname of an AI seat");
        string cleaned = Normalize(value);
        if (cleaned.Length == 0)
        {
            return null;
        }

        bool hasHome = !string.IsNullOrWhiteSpace(homeDisplayName);
        return hasHome && string.Equals(cleaned, Normalize(ShortSideName.Of(homeDisplayName)), StringComparison.Ordinal) ? null : cleaned;
    }

    /// <summary>Tells whether a nickname may keep a character.</summary>
    /// <remarks>
    /// <para>Purpose: Allows letters, marks, numbers, a space, a full stop, both apostrophes and a hyphen.</para>
    /// <para>When to use: By <see cref="Normalize"/>, for each code point.</para>
    /// <para>Expected outcome: True to keep the character.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rune">The code point to test.</param>
    private static bool IsAllowed(Rune rune)
    {
        if (rune.Value is ' ' or '.' or '\'' or '-' or RightSingleQuote)
        {
            return true;
        }

        return Rune.GetUnicodeCategory(rune) is
            UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
            or UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark
            or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber;
    }

    /// <summary>Turns each run of spaces into one space.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's whitespace collapse.</para>
    /// <para>When to use: By <see cref="Normalize"/>.</para>
    /// <para>Expected outcome: The text with single spaces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to collapse.</param>
    private static string CollapseSpaces(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            if (character != ' ' || result.Length == 0 || result[^1] != ' ')
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }
}
