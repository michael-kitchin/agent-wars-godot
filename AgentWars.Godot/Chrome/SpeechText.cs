using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Labels for what the commanders say.</summary>
/// <remarks>
/// <para>Purpose: The message window and the Reports tab draw the same plain text of the same commanders, so they share these labels.</para>
/// <para>When to use: By <see cref="MessageWindow"/> and <see cref="SpeechBody"/>.</para>
/// <para>Expected outcome: Static functions with no state. A text is added as text, so BBCode, HTML and placeholders in it show as typed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SpeechText
{
    /// <summary>The italic face for broadcasts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a broadcast in italics, and the theme's font has no italic face of its own.</para>
    /// <para>When to use: By <see cref="Words"/>.</para>
    /// <para>Expected outcome: The system font in its italic face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SystemFont Italic = new() { FontNames = ["system-ui", "Segoe UI", "Segoe UI Symbol", "sans-serif"], FontItalic = true, Fallbacks = [ProductionSignFont.Font] };

    /// <summary>Makes a label of plain words.</summary>
    /// <remarks>
    /// <para>Purpose: When side codes were replaced, hovering shows the original. A label wraps and is never wider than its container.</para>
    /// <para>When to use: By the message window and the Reports tab.</para>
    /// <para>Expected outcome: A label with the text, in italics or muted when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The text to draw.</param>
    /// <param name="original">The text before side codes were replaced.</param>
    /// <param name="italic">Whether to draw it in italics.</param>
    /// <param name="muted">Whether to draw it in the muted color.</param>
    /// <returns>The label.</returns>
    public static ReportBody Words(string shown, string original, bool italic, bool muted = false)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(original);
        var body = new ReportBody { MouseFilter = Control.MouseFilterEnum.Pass, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        if (muted)
        {
            body.AddThemeColorOverride("default_color", ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.MutedText));
        }

        if (italic)
        {
            body.AddThemeFontOverride("italics_font", Italic);
            body.PushItalics();
            body.AddText(shown);
            body.Pop();
        }
        else
        {
            body.ShowPlain(shown);
        }

        if (!string.Equals(shown, original, StringComparison.Ordinal))
        {
            body.SetTip(original);
        }

        return body;
    }
}
