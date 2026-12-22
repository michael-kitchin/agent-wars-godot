using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The ground, the top bar and the panel that the screens of a multiplayer match share.</summary>
/// <remarks>
/// <para>Purpose: The join screen and the multiplayer lobby look like the new-game screen: the dark ground, a bar with a Back button and a title, and a bordered panel.</para>
/// <para>When to use: When one of those screens builds itself.</para>
/// <para>Expected outcome: Nodes that the caller adds to its own tree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NetworkFrame
{
    /// <summary>Adds the dark ground that covers everything behind a screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen hides the title or the map behind it.</para>
    /// <para>When to use: First in a screen's setup.</para>
    /// <para>Expected outcome: A full-size rectangle that takes the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The screen.</param>
    public static ColorRect AddBackdrop(Control screen)
    {
        var backdrop = new ColorRect { Color = ChromeTheme.ToColor(ChromeColors.Bar) };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        screen.AddChild(backdrop);
        return backdrop;
    }

    /// <summary>Adds the top bar with a Back button and a title.</summary>
    /// <remarks>
    /// <para>Purpose: The same bar as the new-game screen's.</para>
    /// <para>When to use: After the backdrop.</para>
    /// <para>Expected outcome: A bar across the top, and the row inside it for the caller to add buttons to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The screen.</param>
    /// <param name="title">The title.</param>
    /// <param name="back">What the Back button does.</param>
    /// <param name="backLabel">The text of the button.</param>
    public static HBoxContainer AddTopBar(Control screen, string title, Action back, string backLabel = "Back")
    {
        var bar = new PanelContainer { CustomMinimumSize = new Vector2(0f, TopBar.BarHeight) };
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        bar.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1, ContentMarginLeft = 16f });
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        var button = new Button { Text = backLabel, Name = "Back", FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        button.Pressed += back;
        row.AddChild(button);
        var label = new Label { Text = title, VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        row.AddChild(label);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(4f, 0f) });
        bar.AddChild(row);
        screen.AddChild(bar);
        return row;
    }

    /// <summary>Adds the top bar of the multiplayer lobby: the game's name and the screen's title with a NEW tag at the left, and the player's role with Leave lobby at the right.</summary>
    /// <remarks>
    /// <para>Purpose: The mockup of the lobby has its own bar, where the join screen keeps Back at the left.</para>
    /// <para>When to use: By <see cref="NetworkLobbyScreen"/>.</para>
    /// <para>Expected outcome: The bar is added to the screen. The role label is returned so that the screen can set its words, and Leave lobby calls <paramref name="leave"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The screen.</param>
    /// <param name="title">The title.</param>
    /// <param name="leave">What Leave lobby does.</param>
    public static Label AddLobbyBar(Control screen, string title, Action leave)
    {
        ArgumentNullException.ThrowIfNull(screen);
        var bar = new PanelContainer { CustomMinimumSize = new Vector2(0f, TopBar.BarHeight), Name = "LobbyBar" };
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        bar.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1, ContentMarginLeft = 20f, ContentMarginRight = 20f });
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        var brand = new Label { Text = "AGENT WARS", VerticalAlignment = VerticalAlignment.Center };
        brand.AddThemeFontSizeOverride("font_size", 14);
        brand.AddThemeFontOverride("font", ChromeTheme.Bold);
        brand.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Accent));
        row.AddChild(brand);
        var name = new Label { Text = title, VerticalAlignment = VerticalAlignment.Center };
        name.AddThemeFontSizeOverride("font_size", 17);
        name.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        row.AddChild(name);
        row.AddChild(NetworkFields.NewTag());
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var role = new Label { VerticalAlignment = VerticalAlignment.Center, Name = "Role" };
        role.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        row.AddChild(role);
        var button = new Button { Text = "Leave lobby", Name = "Back", FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        button.Pressed += leave;
        row.AddChild(button);
        bar.AddChild(row);
        screen.AddChild(bar);
        return role;
    }

    /// <summary>Makes the box of a bordered panel.</summary>
    /// <remarks>
    /// <para>Purpose: The same fill, border and corners as the lobby panel.</para>
    /// <para>When to use: When a panel is made.</para>
    /// <para>Expected outcome: A style box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static StyleBoxFlat PanelBox()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        return box;
    }

    /// <summary>Wraps a control in the panel's padding.</summary>
    /// <remarks>
    /// <para>Purpose: The same margins as the lobby panel's body.</para>
    /// <para>When to use: When a panel's content is added.</para>
    /// <para>Expected outcome: A margin container that holds the control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The control.</param>
    public static MarginContainer Padded(Control inner) => LobbyParts.Padded(inner);
}
