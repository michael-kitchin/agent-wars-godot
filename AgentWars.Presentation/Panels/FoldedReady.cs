using System.Globalization;

namespace AgentWars.Presentation.Panels;

/// <summary>What the Ready button shows while the console is folded to its narrow rail.</summary>
/// <remarks>
/// <para>Purpose: The folded rail is about 44 px wide, so the words of a state do not fit. This keeps an icon and a short count, and the full words go to the tip.</para>
/// <para>When to use: Build with <see cref="Of"/> from the Ready state each time the folded button redraws.</para>
/// <para>Expected outcome: The icon to draw, the short count under it (null for none), and the tip with the full words.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Icon">The icon over the count.</param>
/// <param name="Count">The short count, or null when the icon stands alone.</param>
/// <param name="Tip">The full words for the tip.</param>
public sealed record FoldedReady(FoldedReadyIcon Icon, string? Count, string Tip)
{
    /// <summary>Shortens a state for the folded rail.</summary>
    /// <remarks>
    /// <para>Purpose: "n of m ready" becomes "n/m" under the check, "Waiting on n" becomes "n" under the undo arrow, and a state with no count shows its icon alone. An AI wait keeps its own short text, because its time changes.</para>
    /// <para>When to use: By the folded Ready button.</para>
    /// <para>Expected outcome: The icon, the count and the tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The Ready state.</param>
    public static FoldedReady Of(ReadyState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        string tip = state.SecondLine is { } second ? string.Create(CultureInfo.InvariantCulture, $"{state.Label}: {second}") : state.Label;
        if (state.Mode == ReadyMode.AiThinking)
        {
            return new FoldedReady(FoldedReadyIcon.None, state.Label, tip);
        }

        FoldedReadyIcon icon = state.Mode == ReadyMode.Unready ? FoldedReadyIcon.Undo : FoldedReadyIcon.Check;
        return new FoldedReady(icon, Short(state.SecondLine), tip);
    }

    /// <summary>Shortens a second line.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the numbers out of "n of m ready" and "Waiting on n".</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: "n/m", "n", or null when the line is missing or unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The second line, or null.</param>
    private static string? Short(string? line)
    {
        if (line is null)
        {
            return null;
        }

        string[] words = line.Split(' ');
        if (words.Length == 4 && words[1] == "of" && words[3] == "ready")
        {
            return string.Create(CultureInfo.InvariantCulture, $"{words[0]}/{words[2]}");
        }

        if (words.Length == 3 && words[0] == "Waiting" && words[1] == "on")
        {
            return words[2];
        }

        return null;
    }
}

/// <summary>The icon of the folded Ready button.</summary>
/// <remarks>
/// <para>Purpose: Names the picture so the Godot button picks the texture.</para>
/// <para>When to use: Read from <see cref="FoldedReady"/>.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum FoldedReadyIcon
{
    /// <summary>No icon.</summary>
    None,

    /// <summary>The check mark.</summary>
    Check,

    /// <summary>The undo arrow.</summary>
    Undo,
}
