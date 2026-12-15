using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>Side codes in words, shown as names.</summary>
/// <remarks>
/// <para>Purpose: Ports `sideCodeDisplayText.ts`: a code such as `h1` or `a2` that stands alone in a commander's text is the name of that side in this match. A unit ID, an uppercase hex code and a code of a side that is not in the match are left alone.</para>
/// <para>When to use: By the window and the Reports tab, for every text of a commander.</para>
/// <para>Expected outcome: Static functions with no state. The text is never read as markup.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class SideCodeText
{
    /// <summary>Pairs each side's code with its name.</summary>
    /// <remarks>
    /// <para>Purpose: The caller knows the seats and their kinds.</para>
    /// <para>When to use: Once for each view.</para>
    /// <para>Expected outcome: A table from code to name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The sides' kinds and names, in seat order.</param>
    /// <returns>The table.</returns>
    public static IReadOnlyDictionary<string, string> Names(IReadOnlyList<(SeatKind Kind, string Name)> seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ImmutableArray<SideCode> codes = SideCode.ForSeats([.. seats.Select(seat => seat.Kind)]);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int at = 0; at < seats.Count; at++)
        {
            names[codes[at].ToString()] = seats[at].Name;
        }

        return names;
    }

    /// <summary>Replaces side codes with names.</summary>
    /// <remarks>
    /// <para>Purpose: A code counts only when no letter, digit, underscore or hyphen is next to it.</para>
    /// <para>When to use: For every text of a commander before it is drawn.</para>
    /// <para>Expected outcome: The text with the codes of known sides replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="names">The table from <see cref="Names"/>.</param>
    /// <returns>The text for display.</returns>
    public static string Replace(string text, IReadOnlyDictionary<string, string> names)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(names);
        return names.Count == 0 ? text : Code().Replace(text, match => names.TryGetValue(match.Groups[1].Value, out string? name) ? name : match.Value);
    }

    /// <summary>The pattern of a side code.</summary>
    /// <remarks>
    /// <para>Purpose: Compiled at build time.</para>
    /// <para>When to use: By <see cref="Replace"/>.</para>
    /// <para>Expected outcome: A regular expression.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The expression.</returns>
    [GeneratedRegex("(?<![A-Za-z0-9_-])([ah][1-6])(?![A-Za-z0-9_-])", RegexOptions.CultureInvariant)]
    private static partial Regex Code();
}
