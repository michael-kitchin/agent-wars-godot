using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The popup under the top bar's menu button.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's game menu. Up and Down move between the entries that can be used, Enter or Space chooses one, and Escape closes the menu and returns focus to its button. A press anywhere else closes it. A disabled entry shows its tip and does nothing.</para>
/// <para>When to use: In a match, with the button of the top bar.</para>
/// <para>Expected outcome: A menu that raises <see cref="Chosen"/> for an enabled entry and closes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class GameMenu : PanelContainer
{
    /// <summary>The width of the menu.</summary>
    private const float MenuWidth = 250f;

    /// <summary>The button that opens the menu, which a press does not close it for.</summary>
    private readonly Button _anchor;

    /// <summary>The entries.</summary>
    private readonly VBoxContainer _rows = new() { Name = "Rows" };

    /// <summary>The buttons of the entries that can be used.</summary>
    private readonly List<Button> _usable = [];

    /// <summary>Raised when an enabled entry is chosen.</summary>
    public event Action<GameMenuAction>? Chosen;

    /// <summary>Builds the menu.</summary>
    /// <remarks>
    /// <para>Purpose: A closed menu in the bar's colors, 1 px border and no gap between the entries.</para>
    /// <para>When to use: When the chrome is made.</para>
    /// <para>Expected outcome: A hidden menu.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The button that opens it.</param>
    public GameMenu(Button anchor)
    {
        _anchor = anchor;
        Name = "GameMenu";
        Visible = false;
        CustomMinimumSize = new Vector2(MenuWidth, 0f);
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 0f, ContentMarginRight = 0f, ContentMarginTop = 4f, ContentMarginBottom = 4f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(3);
        AddThemeStyleboxOverride("panel", box);
        _rows.AddThemeConstantOverride("separation", 0);
        AddChild(_rows);
        anchor.Pressed += Toggle;
    }

    /// <summary>Whether the menu shows.</summary>
    /// <remarks>
    /// <para>Purpose: Other handlers leave Escape to the menu while it is open.</para>
    /// <para>When to use: By the chrome.</para>
    /// <para>Expected outcome: True while open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => Visible;

    /// <summary>Supplies the state that decides which entries work.</summary>
    /// <remarks>
    /// <para>Purpose: The menu asks for the state each time it opens.</para>
    /// <para>When to use: Set once by the host.</para>
    /// <para>Expected outcome: The entries follow the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<GameMenuState>? StateOf { get; set; }

    /// <summary>Opens the menu, or closes it when it is open.</summary>
    /// <remarks>
    /// <para>Purpose: A second click on the button closes the menu.</para>
    /// <para>When to use: When the button is pressed.</para>
    /// <para>Expected outcome: The menu shows under the button, or hides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Toggle()
    {
        if (Visible)
        {
            Close(false);
            return;
        }

        Fill(GameMenuModel.Create(StateOf?.Invoke() ?? new GameMenuState(false)));
        Visible = true;
        MoveToFront();
        Position = new Vector2(_anchor.GetGlobalRect().Position.X, TopBar.BarHeight);
        Size = new Vector2(MenuWidth, 0f);
        _usable.FirstOrDefault()?.GrabFocus();
    }

    /// <summary>Closes the menu.</summary>
    /// <remarks>
    /// <para>Purpose: A choice, Escape or a press elsewhere closes it.</para>
    /// <para>When to use: By the menu itself.</para>
    /// <para>Expected outcome: The menu hides, and Escape gives focus back to the button when the button can take it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="restoreFocus">Whether the button takes focus.</param>
    public void Close(bool restoreFocus)
    {
        Visible = false;
        if (!restoreFocus)
        {
            return;
        }

        // The bar's buttons take no focus, so the arrow keys keep panning the map. Focus then leaves the closed menu instead.
        if (_anchor.FocusMode == FocusModeEnum.None)
        {
            GetViewport().GuiReleaseFocus();
        }
        else
        {
            _anchor.GrabFocus();
        }
    }

    /// <summary>Handles Escape, the arrow keys and a press outside.</summary>
    /// <remarks>
    /// <para>Purpose: While the menu is open it owns Escape, so a build popup under it does not also close.</para>
    /// <para>When to use: By the engine, for each input.</para>
    /// <para>Expected outcome: Escape closes the menu. Up and Down move focus. A press outside closes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input.</param>
    public override void _Input(InputEvent @event)
    {
        if (!Visible)
        {
            return;
        }

        switch (@event)
        {
            case InputEventKey { Pressed: true, Keycode: global::Godot.Key.Escape }:
                Close(true);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventKey { Pressed: true, Keycode: global::Godot.Key.Down or global::Godot.Key.Up } key:
                Step(key.Keycode == global::Godot.Key.Down ? 1 : -1);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true } press when !GetGlobalRect().HasPoint(press.GlobalPosition) && !_anchor.GetGlobalRect().HasPoint(press.GlobalPosition):
                Close(false);
                break;
            default:
                break;
        }
    }

    /// <summary>Moves the focus to the next entry that can be used.</summary>
    /// <remarks>
    /// <para>Purpose: Keyboard use of the menu.</para>
    /// <para>When to use: On Up and Down.</para>
    /// <para>Expected outcome: The next or previous usable entry has focus, wrapping around.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="by">1 for down and minus 1 for up.</param>
    private void Step(int by)
    {
        if (_usable.Count == 0)
        {
            return;
        }

        int at = _usable.FindIndex(button => button.HasFocus());
        _usable[(((at < 0 ? (by > 0 ? -1 : 0) : at) + by) % _usable.Count + _usable.Count) % _usable.Count].GrabFocus();
    }

    /// <summary>Builds the entries.</summary>
    /// <remarks>
    /// <para>Purpose: One flat button for each entry and a 1 px line for each separator.</para>
    /// <para>When to use: Each time the menu opens.</para>
    /// <para>Expected outcome: The entries match the items, and the first usable one has focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The items.</param>
    private void Fill(ImmutableArray<GameMenuItem> items)
    {
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        _usable.Clear();
        foreach (GameMenuItem item in items)
        {
            if (item.Action == GameMenuAction.Separator)
            {
                _rows.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore });
                continue;
            }

            Button button = Entry(item);
            _rows.AddChild(button);
            if (item.IsEnabled)
            {
                _usable.Add(button);
            }
        }
    }

    /// <summary>Gives the icon that the reference draws before an entry.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's menu shows an icon before New game, Save game, Load game, How to play and Quit, and none before the others.</para>
    /// <para>When to use: By <see cref="Entry"/>.</para>
    /// <para>Expected outcome: The icon, or null for an entry that has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The entry's action.</param>
    private static ImageTexture? IconOf(GameMenuAction action) => action switch
    {
        GameMenuAction.NewGame => ChromeIcons.Plus,
        GameMenuAction.SaveGame => ChromeIcons.Save,
        GameMenuAction.LoadGame => ChromeIcons.Load,
        GameMenuAction.HowToPlay => ChromeIcons.Guide,
        GameMenuAction.Quit => ChromeIcons.Power,
        _ => null,
    };

    /// <summary>Builds the button of one entry.</summary>
    /// <remarks>
    /// <para>Purpose: A left-aligned flat button, with a box for a checkbox, the key at the right, and the tip of the entry.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: A button that chooses the entry when enabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    private Button Entry(GameMenuItem item)
    {
        var button = new Button { Text = item.Label, Name = item.Action.ToString(), Flat = true, Alignment = HorizontalAlignment.Left, Disabled = !item.IsEnabled, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0f, 30f) };
        button.AddThemeFontSizeOverride("font_size", 13);
        foreach (string state in new[] { "normal", "pressed", "disabled" })
        {
            button.AddThemeStyleboxOverride(state, RowBox(ChromeColors.Panel));
        }

        foreach (string state in new[] { "hover", "hover_pressed", "focus" })
        {
            button.AddThemeStyleboxOverride(state, RowBox(ChromeColors.Raised));
        }

        button.AddThemeColorOverride("font_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        if (item.IsCheckbox)
        {
            button.Icon = item.IsChecked ? ChromeIcons.CheckBoxOn : ChromeIcons.CheckBoxOff;
            button.AddThemeConstantOverride("h_separation", 8);
        }

        if (!item.IsCheckbox && IconOf(item.Action) is { } icon)
        {
            button.Icon = icon;
            button.AddThemeConstantOverride("h_separation", 10);
            Color text = ChromeTheme.ToColor(ChromeColors.Text);
            foreach (string state in new[] { "icon_normal_color", "icon_focus_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
            {
                button.AddThemeColorOverride(state, text);
            }

            button.AddThemeColorOverride("icon_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
        }

        if (item.Key is { } key)
        {
            var hint = new Label { Text = key, MouseFilter = MouseFilterEnum.Ignore };
            hint.AddThemeFontSizeOverride("font_size", 11);
            hint.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            hint.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
            hint.OffsetRight = -12f;
            hint.OffsetLeft = -32f;
            hint.HorizontalAlignment = HorizontalAlignment.Right;
            button.AddChild(hint);
        }

        button.SetTip(item.Tip);
        if (item.IsEnabled)
        {
            button.Pressed += () =>
            {
                Close(false);
                Chosen?.Invoke(item.Action);
            };
        }

        return button;
    }

    /// <summary>Makes the look of a row.</summary>
    /// <remarks>
    /// <para>Purpose: A flat fill with 14 px of room at the sides.</para>
    /// <para>When to use: By <see cref="Entry"/>.</para>
    /// <para>Expected outcome: A box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    private static StyleBoxFlat RowBox(RgbColor fill) => new() { BgColor = ChromeTheme.ToColor(fill), ContentMarginLeft = 14f, ContentMarginRight = 14f };
}
