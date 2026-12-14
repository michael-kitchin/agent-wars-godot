using System.Text;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Replies;

/// <summary>Turns raw model text into one stored line.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>cleanSideMessageText</c>: broadcasts and messages are shown to other seats, so they cannot carry hidden direction marks, line breaks or control characters.</para>
/// <para>When to use: On the text of a broadcast before it is stored.</para>
/// <para>Expected outcome: One line, cut to a number of code points without an ellipsis.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class SideMessageText
{
    /// <summary>Matches the invisible direction and zero-width marks that <see cref="Clean"/> removes.</summary>
    /// <remarks>
    /// <para>Purpose: These marks can reorder or hide text shown to other seats, and the reference strips them.</para>
    /// <para>When to use: First in <see cref="Clean"/>, before white space is collapsed.</para>
    /// <para>Expected outcome: A compiled pattern that matches one such mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("[؜​‎‏‪-‮⁠⁦-⁩]", RegexOptions.CultureInvariant)]
    private static partial Regex Invisible();

    /// <summary>Matches a run of white space characters.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the characters that JavaScript counts as white space, so a run of them becomes one space exactly as in the reference.</para>
    /// <para>When to use: In <see cref="Clean"/>, after the invisible marks are removed.</para>
    /// <para>Expected outcome: A compiled pattern that matches one or more such characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"[\t\n\v\f\r \u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000\ufeff]+", RegexOptions.CultureInvariant)]
    private static partial Regex WhiteSpace();

    /// <summary>Cleans the text.</summary>
    /// <remarks>
    /// <para>Purpose: Invisible marks go first, so one between two spaces cannot leave a double space. Then white space runs become one space, other control characters go, and the result is cut to <paramref name="maxChars"/> code points.</para>
    /// <para>When to use: When storing a broadcast.</para>
    /// <para>Expected outcome: The cleaned text.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the text is null.</para>
    /// </remarks>
    /// <param name="raw">The text.</param>
    /// <param name="maxChars">The most code points to keep.</param>
    public static string Clean(string raw, int maxChars)
    {
        ArgumentNullException.ThrowIfNull(raw);
        string collapsed = WhiteSpace().Replace(Invisible().Replace(raw, string.Empty), " ");
        StringBuilder kept = new();
        foreach (Rune rune in collapsed.EnumerateRunes())
        {
            if (rune.Value >= 32 && rune.Value != 127)
            {
                kept.Append(rune.ToString());
            }
        }

        StringBuilder output = new();
        int count = 0;
        foreach (Rune rune in ReplyJsonText.JsTrim(kept.ToString()).EnumerateRunes())
        {
            if (count++ >= Math.Max(0, maxChars))
            {
                break;
            }

            output.Append(rune.ToString());
        }

        return output.ToString();
    }
}
