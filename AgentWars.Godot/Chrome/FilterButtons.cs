using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Makes the filter buttons of the Build and Forces tabs.</summary>
/// <remarks>
/// <para>Purpose: One look for both tabs' filter rows, as on boards 8 and 9: each filter is a small raised box with its name and count, and the chosen one is outlined in bright text so it reads at a glance.</para>
/// <para>When to use: Each time a tab draws its filter row.</para>
/// <para>Expected outcome: A button that raises nothing itself. The caller connects its press.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FilterButtons
{
    /// <summary>Makes one filter button.</summary>
    /// <remarks>
    /// <para>Purpose: The chosen filter gets an outline and bright text, and the others muted text, in every state of the button, so the look follows the tab's state and not the button's own toggle.</para>
    /// <para>When to use: For each filter, when the filter row is drawn again.</para>
    /// <para>Expected outcome: A button with 12 px text that takes no focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The filter's name and count.</param>
    /// <param name="chosen">Whether this filter is the chosen one.</param>
    public static Button Make(string text, bool chosen)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 12);
        StyleBoxFlat box = Box(chosen);
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            button.AddThemeStyleboxOverride(state, box);
        }

        Color ink = ChromeTheme.ToColor(chosen ? ChromeColors.Text : ChromeColors.MutedText);
        foreach (string state in new[] { "font_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            button.AddThemeColorOverride(state, ink);
        }

        button.AddThemeColorOverride("font_hover_color", ChromeTheme.ToColor(ChromeColors.Text));
        return button;
    }

    /// <summary>Makes the box of a filter button.</summary>
    /// <remarks>
    /// <para>Purpose: A raised box with rounded corners, outlined when chosen.</para>
    /// <para>When to use: By <see cref="Make"/>.</para>
    /// <para>Expected outcome: A stylebox.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chosen">Whether the filter is the chosen one.</param>
    private static StyleBoxFlat Box(bool chosen)
    {
        var box = new StyleBoxFlat
        {
            BgColor = ChromeTheme.ToColor(ChromeColors.Raised),
            BorderColor = ChromeTheme.ToColor(chosen ? ChromeColors.Border : ChromeColors.Raised),
            ContentMarginLeft = 8f,
            ContentMarginRight = 8f,
            ContentMarginTop = 3f,
            ContentMarginBottom = 3f,
        };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        return box;
    }
}
