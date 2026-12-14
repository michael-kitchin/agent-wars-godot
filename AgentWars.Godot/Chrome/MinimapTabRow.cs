using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The row of five tabs under the minimap's overview.</summary>
/// <remarks>
/// <para>Purpose: Weather, Tech, Control, Production and Legend, in the console rail's tab size and colors: an 18 px icon above a 9 px label, 58 px high, with a divider between tabs. A tab that is on reads lighter, with a teal mark on its top edge, next to the overview.</para>
/// <para>When to use: The minimap panel adds one under its overview and calls <see cref="Refresh"/> when <see cref="MinimapTabs"/> changes.</para>
/// <para>Expected outcome: A click presses the tab in the model, and the row reads the model back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MinimapTabRow : Control
{
    /// <summary>The height of a tab, in pixels, as the console's rail tab.</summary>
    public const float TabHeight = 58f;

    /// <summary>The height of the row with the divider on its top edge.</summary>
    public const float RowHeight = TabHeight + 1f;

    /// <summary>The bold face of the labels.</summary>
    private static readonly FontVariation SemiBold = new() { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.3f };

    /// <summary>The model that the tabs press.</summary>
    private readonly MinimapTabs _tabs;

    /// <summary>The buttons, one for each tab.</summary>
    private readonly Dictionary<MinimapTab, Button> _buttons = [];

    /// <summary>Builds the row.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the five buttons with their tips and presses.</para>
    /// <para>When to use: Once, by the minimap panel.</para>
    /// <para>Expected outcome: A row in the model's current state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tabs">The model.</param>
    public MinimapTabRow(MinimapTabs tabs)
    {
        _tabs = tabs;
        Name = "MapModes";
        MouseFilter = MouseFilterEnum.Ignore;
        var background = new ColorRect { Color = ChromeTheme.ToColor(ChromeColors.Rail), MouseFilter = MouseFilterEnum.Ignore };
        background.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(background);
        var line = new ColorRect { Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(280f, 1f) };
        AddChild(line);
        MinimapTab[] order = Enum.GetValues<MinimapTab>();
        float width = 280f / order.Length;
        for (int index = 0; index < order.Length; index++)
        {
            MinimapTab tab = order[index];
            Button button = MakeButton(tab);
            button.Position = new Vector2(index * width, 1f);
            button.Size = new Vector2(width, TabHeight);
            AddChild(button);
            _buttons[tab] = button;
            if (index < order.Length - 1)
            {
                AddChild(new ColorRect { Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(((index + 1) * width) - 1f, 1f), Size = new Vector2(1f, TabHeight) });
            }
        }

        Refresh();
    }

    /// <summary>Reads the model back into the buttons.</summary>
    /// <remarks>
    /// <para>Purpose: A tab reads as pressed exactly while its layer is on, or the legend is open.</para>
    /// <para>When to use: When the model changes.</para>
    /// <para>Expected outcome: Each button shows the model's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Refresh()
    {
        foreach ((MinimapTab tab, Button button) in _buttons)
        {
            button.SetPressedNoSignal(_tabs.IsPressed(tab));
        }
    }

    /// <summary>Makes the button of one tab.</summary>
    /// <remarks>
    /// <para>Purpose: Styles it as a rail tab with the mark on the top edge.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A toggle button that presses the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    private Button MakeButton(MinimapTab tab)
    {
        var button = new Button
        {
            Text = MinimapTabs.LabelOf(tab),
            Icon = ChromeIcons.ForMapMode(tab),
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            Name = tab.ToString(),
            FocusMode = FocusModeEnum.None,
            ToggleMode = true,
            ClipText = true,
        };
        button.AddThemeFontSizeOverride("font_size", 9);
        button.AddThemeFontOverride("font", SemiBold);
        button.AddThemeConstantOverride("icon_max_width", 18);
        button.AddThemeConstantOverride("h_separation", 0);
        button.AddThemeStyleboxOverride("normal", Box(ChromeColors.Rail, false));
        button.AddThemeStyleboxOverride("hover", Box(ChromeColors.Raised, false));
        button.AddThemeStyleboxOverride("pressed", Box(ChromeColors.Raised, true));
        button.AddThemeStyleboxOverride("hover_pressed", Box(ChromeColors.Raised, true));
        button.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        foreach (string state in new[] { "icon_normal_color", "icon_focus_color" })
        {
            button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.MutedText));
        }

        foreach (string state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
        {
            button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.Text));
        }

        button.Pressed += () => _tabs.Toggle(tab);
        button.SetTip(MinimapTabs.TipOf(tab));
        return button;
    }

    /// <summary>Makes the box of a tab.</summary>
    /// <remarks>
    /// <para>Purpose: A flat tab, with a 3 px teal line on its top edge for one that is on.</para>
    /// <para>When to use: By <see cref="MakeButton"/>.</para>
    /// <para>Expected outcome: A stylebox.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    /// <param name="chosen">Whether the tab is on.</param>
    private static StyleBoxFlat Box(RgbColor fill, bool chosen) => new()
    {
        BgColor = ChromeTheme.ToColor(fill),
        BorderColor = ChromeTheme.ToColor(ChromeColors.Accent),
        BorderWidthTop = chosen ? 3 : 0,
        ContentMarginLeft = 0f,
        ContentMarginRight = 0f,
        ContentMarginTop = 6f,
        ContentMarginBottom = 4f,
    };
}
