using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The row of tabs at the top of a popup.</summary>
/// <remarks>
/// <para>Purpose: The reference's popup tab bar: flat tabs with a 1 px border, a line along the bottom of the bar, and a teal line under the chosen tab, whose text is white and semibold. The stack callout has one for Select and Transport, and the build popup uses it for Build and Hire.</para>
/// <para>When to use: Add one above the popup's content, with <see cref="Add"/> for each tab.</para>
/// <para>Expected outcome: Pressing a tab raises <see cref="Chosen"/> with its index and shows it as chosen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class PopupTabBar : HBoxContainer
{
    /// <summary>The tabs, in order.</summary>
    private readonly List<Button> _tabs = [];

    /// <summary>Makes an empty bar.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the gap between tabs to none.</para>
    /// <para>When to use: Once for each popup.</para>
    /// <para>Expected outcome: A bar with no tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PopupTabBar()
    {
        Name = "Tabs";
        AddThemeConstantOverride("separation", 0);
    }

    /// <summary>Raised with the index of a tab that was pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The popup shows the tab's content.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised on a press of a tab that is not chosen yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<int>? Chosen;

    /// <summary>Adds a tab.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the tab's button with its tip.</para>
    /// <para>When to use: While the popup is built.</para>
    /// <para>Expected outcome: The tab is last in the bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The tab's label.</param>
    /// <param name="tip">The tab's tip sentence.</param>
    public void Add(string text, string tip)
    {
        int index = _tabs.Count;
        var button = new Button { Text = text, Name = text, ToggleMode = true, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 12);
        button.SetTip(tip);
        button.Pressed += () => Chosen?.Invoke(index);
        _tabs.Add(button);
        AddChild(button);
        Choose(-1);
    }

    /// <summary>Shows one tab as chosen.</summary>
    /// <remarks>
    /// <para>Purpose: A tab reads as chosen exactly while its content shows.</para>
    /// <para>When to use: When the popup opens and after a press.</para>
    /// <para>Expected outcome: The tab has the teal line and the bold white text, and the others do not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The chosen tab, or -1 for none.</param>
    public void Choose(int index)
    {
        for (int tab = 0; tab < _tabs.Count; tab++)
        {
            Button button = _tabs[tab];
            bool chosen = tab == index;
            button.SetPressedNoSignal(chosen);
            RgbColor border = chosen ? ChromeColors.ButtonBorder : ChromeColors.ButtonDisabledBorder;
            var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(border), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 5.6f, ContentMarginBottom = 5.6f };
            box.SetBorderWidthAll(1);
            box.BorderWidthBottom = 2;
            box.CornerRadiusTopLeft = 2;
            box.CornerRadiusTopRight = 2;
            if (chosen)
            {
                box.BorderColor = ChromeTheme.ToColor(ChromeColors.ButtonBorder);
            }

            foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
            {
                button.AddThemeStyleboxOverride(state, box);
            }

            button.AddThemeFontOverride("font", chosen ? ChromeTheme.SemiBold : ThemeDB.FallbackFont);
            Color text = ChromeTheme.ToColor(chosen ? new RgbColor(255, 255, 255) : ChromeColors.DisabledText);
            foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            {
                button.AddThemeColorOverride(state, text);
            }
        }
    }
}
