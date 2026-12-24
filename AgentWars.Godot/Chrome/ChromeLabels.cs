using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Makes the styled labels that the console, the lobby and the dialogs share.</summary>
/// <remarks>
/// <para>Purpose: A label with its own size, its own color and sometimes the semibold face was set up by hand in more than a hundred places. This builds one in the same order the hand-written code did.</para>
/// <para>When to use: For a new <see cref="Label"/> whose size or color differs from the theme's. A label that only restyles an existing one keeps its own calls.</para>
/// <para>Expected outcome: A label with each override set only when its argument is given. Anything else, such as the mouse filter or wrapping, is set on the result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ChromeLabels
{
    /// <summary>The font size of muted captions and notes.</summary>
    private const int MutedSize = 12;

    /// <summary>Makes a label with the overrides that were given.</summary>
    /// <remarks>
    /// <para>Purpose: One place that sets the font size, the font color and the semibold face.</para>
    /// <para>When to use: For any new label that is not in the theme's size and color.</para>
    /// <para>Expected outcome: A label with the text. The size, the color and the semibold face are overridden in that order, and only those that were given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="size">The font size, or null for the theme's.</param>
    /// <param name="color">The font color, or null for the theme's.</param>
    /// <param name="semibold">Whether the font is the semibold face.</param>
    public static Label Make(string text, int? size = null, RgbColor? color = null, bool semibold = false)
    {
        var label = new Label { Text = text };
        if (size is { } fontSize)
        {
            label.AddThemeFontSizeOverride("font_size", fontSize);
        }

        if (color is { } fontColor)
        {
            label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(fontColor));
        }

        if (semibold)
        {
            label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        return label;
    }

    /// <summary>Makes a label in the muted text color.</summary>
    /// <remarks>
    /// <para>Purpose: Captions, notes and hints are small and muted throughout the interface.</para>
    /// <para>When to use: For a caption or a note.</para>
    /// <para>Expected outcome: A label in the muted color at the given size, 12 by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="size">The font size.</param>
    public static Label Muted(string text, int size = MutedSize) => Make(text, size, ChromeColors.MutedText);
}
