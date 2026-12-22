using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the buttons of the console's tab rail.</summary>
/// <remarks>
/// <para>Purpose: Keeps the look of a rail tab apart from the console frame, which holds what each tab shows.</para>
/// <para>When to use: By <see cref="ConsoleFrame"/> when it builds its rail.</para>
/// <para>Expected outcome: Flat tabs with an icon above the name and a light line on the chosen one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ConsoleRail
{
    /// <summary>Makes the button of one tab.</summary>
    /// <remarks>
    /// <para>Purpose: Every tab looks the same, enabled or not.</para>
    /// <para>When to use: Once for each <see cref="ConsoleTab"/>.</para>
    /// <para>Expected outcome: A button named after the tab, with its icon and states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    /// <param name="railWidth">The rail's width.</param>
    public static Button TabButton(ConsoleTab tab, float railWidth)
    {
        var button = new Button
        {
            Text = tab.ToString(),
            Icon = ChromeIcons.ForTab(tab),
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            CustomMinimumSize = new Vector2(railWidth, 58f),
            Name = tab.ToString(),
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 9);
        button.AddThemeConstantOverride("icon_max_width", 18);
        button.AddThemeConstantOverride("h_separation", 0);
        button.AddThemeStyleboxOverride("normal", RailBox(ChromeColors.Rail, false));
        button.AddThemeStyleboxOverride("hover", RailBox(ChromeColors.Raised, false));
        button.AddThemeStyleboxOverride("pressed", RailBox(ChromeColors.Panel, true));
        button.AddThemeStyleboxOverride("hover_pressed", RailBox(ChromeColors.Panel, true));
        button.AddThemeStyleboxOverride("disabled", RailBox(ChromeColors.Rail, false));
        button.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        button.AddThemeColorOverride("font_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        foreach (string state in new[] { "icon_normal_color", "icon_focus_color" })
        {
            button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.MutedText));
        }

        foreach (string state in new[] { "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
        {
            button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.Text));
        }

        button.AddThemeColorOverride("icon_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));

        return button;
    }

    /// <summary>Makes the box of a rail tab.</summary>
    /// <remarks>
    /// <para>Purpose: A flat tab with an optional line along its outer edge for the chosen one.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: A stylebox.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    /// <param name="edge">The width of the light line on the left.</param>
    /// <param name="radius">The corner radius.</param>
    public static StyleBoxFlat RailBox(RgbColor fill, bool selected, int radius = 0)
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(fill), BorderColor = ChromeTheme.ToColor(selected ? ChromeColors.Accent : ChromeColors.Divider), BorderWidthRight = selected ? 3 : 0, ContentMarginLeft = 0f, ContentMarginRight = 0f, ContentMarginTop = 6f, ContentMarginBottom = 4f };
        box.SetCornerRadiusAll(radius);
        return box;
    }
}
