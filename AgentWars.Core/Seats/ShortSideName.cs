using System.Text;
using System.Text.RegularExpressions;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Seats;

/// <summary>Shortens a home region's display name for a side's label, as the reference's <c>shortSideName</c> does.</summary>
/// <remarks>
/// <para>Purpose: Gives an AI seat a default label that fits a prompt, such as <c>W. Turkey</c> for <c>Western Turkey</c>.</para>
/// <para>When to use: Call <see cref="Of"/> with a home's display name. <see cref="HomeKey"/> gives the name without a trailing abbreviation.</para>
/// <para>Expected outcome: The shortened name. Comparisons are ordinal, because model text depends on them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class ShortSideName
{
    /// <summary>The leading compass words and their short forms, longest first.</summary>
    /// <remarks>
    /// <para>Purpose: <c>Northern</c> becomes <c>N.</c> and so on. The order matters, because <c>Northern</c> must be tried before <c>North</c>.</para>
    /// <para>When to use: By <see cref="ShortenLeadingCompass"/>.</para>
    /// <para>Expected outcome: Nine pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Word, string Short)[] CompassPrefixes =
    [
        ("Northern", "N."), ("Southern", "S."), ("Eastern", "E."), ("Western", "W."), ("Central", "C."),
        ("North", "N."), ("South", "S."), ("East", "E."), ("West", "W."),
    ];

    /// <summary>The direction stems and their letters.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <c>northwestern</c> read as <c>NW</c> when a name is reduced to letters.</para>
    /// <para>When to use: By <see cref="CompassLetters"/>.</para>
    /// <para>Expected outcome: Five pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Stem, char Letter)[] DirectionStems =
        [("central", 'C'), ("north", 'N'), ("south", 'S'), ("east", 'E'), ("west", 'W')];

    /// <summary>The separators at which a name is cut.</summary>
    /// <remarks>
    /// <para>Purpose: <c>Levant &amp; Cyprus</c> becomes <c>Levant</c>.</para>
    /// <para>When to use: By <see cref="CutAtFirstSeparator"/>.</para>
    /// <para>Expected outcome: Three separators.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Separators = [" & ", ", ", " and "];

    /// <summary>Matches a trailing abbreviation such as <c> (SECT)</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The packs append the letter form to some names.</para>
    /// <para>When to use: By <see cref="HomeKey"/>.</para>
    /// <para>Expected outcome: A compiled pattern for two or more capital letters in parentheses at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@" \([A-Z]{2,}\)$", RegexOptions.CultureInvariant)]
    private static partial Regex TrailingAbbreviation();

    /// <summary>Strips the trailing abbreviation and trims the name.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's <c>sideHomeNameKey</c>, the name a seat's home is known by.</para>
    /// <para>When to use: Before comparing home names or shortening one.</para>
    /// <para>Expected outcome: The trimmed name without the abbreviation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="displayName">A home's display name.</param>
    public static string HomeKey(string displayName)
    {
        GameLog.Trace("Making the home name key of {0} characters", displayName?.Length);
        return TrailingAbbreviation().Replace((displayName ?? string.Empty).Trim(), string.Empty);
    }

    /// <summary>Shortens a home's display name.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts at the first separator, shortens a leading compass word, and falls back to a letter form for names that become only single letters or have an open parenthesis.</para>
    /// <para>When to use: When a side has no nickname of its own.</para>
    /// <para>Expected outcome: The short name, never longer than the home key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="displayName">A home's display name.</param>
    public static string Of(string displayName)
    {
        GameLog.Trace("Shortening a side name of {0} characters", displayName?.Length);
        string body = HomeKey(displayName ?? string.Empty);
        string shortened = ShortenLeadingCompass(CutAtFirstSeparator(body));
        string candidate = IsOnlySingleLetterWords(shortened) || HasUnclosedParenthesis(shortened)
            ? LetterFormOrBody(body, shortened)
            : shortened;
        return body.Length > 0 && candidate.Length > body.Length ? body : candidate;
    }

    /// <summary>Cuts a name before its first separator.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the first place of a compound name.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The name up to the earliest separator, or the whole name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name to cut.</param>
    private static string CutAtFirstSeparator(string name)
    {
        int[] found = [.. Separators.Select(separator => name.IndexOf(separator, StringComparison.Ordinal)).Where(index => index >= 0)];
        return found.Length == 0 ? name : name[..found.Min()];
    }

    /// <summary>Shortens a compass word at the start of a name.</summary>
    /// <remarks>
    /// <para>Purpose: <c>Western Turkey</c> becomes <c>W. Turkey</c>.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The name with its first compass word shortened, if it has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name to shorten.</param>
    private static string ShortenLeadingCompass(string name)
    {
        foreach ((string word, string abbreviation) in CompassPrefixes)
        {
            if (string.Equals(name, word, StringComparison.Ordinal))
            {
                return abbreviation;
            }

            if (name.StartsWith(word + " ", StringComparison.Ordinal))
            {
                return abbreviation + " " + name[(word.Length + 1)..];
            }
        }

        return name;
    }

    /// <summary>Tells whether every word of a name is one letter.</summary>
    /// <remarks>
    /// <para>Purpose: <c>S. E.</c> reads badly, so such a name gets its letter form instead.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: True for at least one word and only one-letter words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The name to test.</param>
    private static bool IsOnlySingleLetterWords(string value)
    {
        string[] words = [.. Regex.Split(value, @"\s+").Select(word => Regex.Replace(word, "[^A-Za-z]", string.Empty)).Where(word => word.Length > 0)];
        return words.Length > 0 && words.All(word => word.Length == 1);
    }

    /// <summary>Tells whether the parentheses of a name do not pair up.</summary>
    /// <remarks>
    /// <para>Purpose: A cut inside <c>(Victoria, Tasmania)</c> leaves a name that must not be used as it is.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: True when a closing parenthesis comes first or the counts differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The name to test.</param>
    private static bool HasUnclosedParenthesis(string value)
    {
        int open = 0;
        foreach (char character in value)
        {
            open += character == '(' ? 1 : character == ')' ? -1 : 0;
            if (open < 0)
            {
                return true;
            }
        }

        return open != 0;
    }

    /// <summary>Reads a word made only of direction words as capital letters.</summary>
    /// <remarks>
    /// <para>Purpose: <c>northwestern</c> becomes <c>NW</c>.</para>
    /// <para>When to use: By <see cref="LettersFromFullName"/>.</para>
    /// <para>Expected outcome: The letters, or null when the word has anything else in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lettersOnly">The word with every non-letter removed.</param>
    private static string? CompassLetters(string lettersOnly)
    {
        string rest = lettersOnly.ToLowerInvariant();
        if (rest.Length == 0)
        {
            return null;
        }

        var letters = new StringBuilder();
        while (rest.Length > 0)
        {
            (string stem, char letter) = DirectionStems.FirstOrDefault(pair => rest.StartsWith(pair.Stem, StringComparison.Ordinal));
            if (stem is null)
            {
                return null;
            }

            letters.Append(letter);
            rest = rest[stem.Length..];
            if (rest.StartsWith("ern", StringComparison.Ordinal))
            {
                rest = rest[3..];
            }
        }

        return letters.ToString();
    }

    /// <summary>Builds the letter form of a whole name.</summary>
    /// <remarks>
    /// <para>Purpose: <c>Southern &amp; eastern Iran</c> becomes <c>SEI</c>.</para>
    /// <para>When to use: By <see cref="LetterFormOrBody"/>.</para>
    /// <para>Expected outcome: One letter for each capital, and a compass word counted as its letters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The home key.</param>
    private static string LettersFromFullName(string body)
    {
        var letters = new StringBuilder();
        foreach (string token in Regex.Split(body, @"\s+"))
        {
            string lettersOnly = Regex.Replace(token, "[^A-Za-z]", string.Empty);
            if (lettersOnly.Length == 0)
            {
                continue;
            }

            string? compass = CompassLetters(lettersOnly);
            if (compass is not null)
            {
                letters.Append(compass);
                continue;
            }

            foreach (char character in token.Where(character => character is >= 'A' and <= 'Z'))
            {
                letters.Append(character);
            }
        }

        return letters.ToString();
    }

    /// <summary>Picks the letter form, or the whole name when the letters are too few.</summary>
    /// <remarks>
    /// <para>Purpose: A letter form of one letter or none says nothing, so the full name is kept.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The letters, or the body, or the shortened text for an empty body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The home key.</param>
    /// <param name="shortened">The shortened text.</param>
    private static string LetterFormOrBody(string body, string shortened)
    {
        string letters = LettersFromFullName(body);
        return letters.Length <= 1 ? (body.Length > 0 ? body : shortened) : letters;
    }
}
