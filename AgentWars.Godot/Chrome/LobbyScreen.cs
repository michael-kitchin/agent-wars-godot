using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="LobbyModel"/>: the map, a row for each side with its numbered flag, Human or AI and home, Add and Remove side, Observe only, the caption and Start. It holds no rule; every choice goes through the model and the screen draws the model that comes back. Nothing for chat, invitations or options that are not built is offered.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when the installed maps are known, and listen to <see cref="StartRequested"/>.</para>
/// <para>Expected outcome: Enter or Start raises the event with the chosen model when every row has a home.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LobbyScreen : Control
{
    /// <summary>The model on screen.</summary>
    private LobbyModel? _model;

    /// <summary>The box that holds the screen's controls.</summary>
    private readonly VBoxContainer _content = new();

    /// <summary>The width of the panel, as the reference's 432 px.</summary>
    private const float PanelWidth = 432f;

    /// <summary>The panel.</summary>
    private PanelContainer _panel = null!;

    /// <summary>The regional map last chosen, so that the Regional tab returns to it.</summary>
    private string? _regionId;

    /// <summary>Raised when the player starts a match.</summary>
    /// <remarks>
    /// <para>Purpose: The game client loads the map and starts the match.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the model whose <see cref="LobbyModel.CanStart"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyModel>? StartRequested;

    /// <summary>Builds the frame and shows that the maps are being read.</summary>
    /// <remarks>
    /// <para>Purpose: Centers a panel and shows one line until <see cref="Show"/> is called.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A panel with a title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var backdrop = new ColorRect { Color = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Bar) };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);
        var bar = new PanelContainer { CustomMinimumSize = new Vector2(0f, TopBar.BarHeight) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        var barBox = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Border), BorderWidthBottom = 1, ContentMarginLeft = 16f };
        bar.AddThemeStyleboxOverride("panel", barBox);
        var title = new Label { Text = "New game", VerticalAlignment = VerticalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 15);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        bar.AddChild(title);
        AddChild(bar);
        _panel = new PanelContainer { CustomMinimumSize = new Vector2(PanelWidth, 0f), Position = new Vector2(12f, TopBar.BarHeight + 12f) };
        _panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Border), BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6 });
        AddChild(_panel);
        _content.AddThemeConstantOverride("separation", 0);
        _panel.AddChild(_content);
        Render();
    }

    /// <summary>Starts a match when Enter is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Enter starts when Start is enabled, and Escape does nothing.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: <see cref="StartRequested"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter } && _model is { CanStart: true } model)
        {
            GetViewport().SetInputAsHandled();
            StartRequested?.Invoke(model);
        }
    }

    /// <summary>Shows the screen with the installed maps.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a model from the maps and the launch choices and draws it.</para>
    /// <para>When to use: When the worker has read the summaries, and again after a cancelled load.</para>
    /// <para>Expected outcome: The map list and rows, or one sentence when no map is installed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The summaries of the installed maps.</param>
    /// <param name="sides">The number of sides to start with.</param>
    /// <param name="observe">Whether Observe only starts ticked.</param>
    public void Show(ImmutableArray<MapSummary> maps, int sides, bool observe)
    {
        LobbyModel model = LobbyModel.Create(maps);
        while (model.Map is not null && model.Rows.Length < sides && model.Rows.Length < model.Map.MaxSides)
        {
            model = model.AddSide();
        }

        Use(observe ? model.WithObserveOnly(true) : model);
    }

    /// <summary>Shows a model that the screen had before, with its choices kept.</summary>
    /// <remarks>
    /// <para>Purpose: A cancelled load returns to the screen as the player left it.</para>
    /// <para>When to use: After Cancel or a failed load.</para>
    /// <para>Expected outcome: The same rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Use(LobbyModel model)
    {
        _model = model;
        Render();
    }

    /// <summary>Draws the model.</summary>
    /// <remarks>
    /// <para>Purpose: A 50 px header with the caption, the Map section with its Global and Regional tabs, the Sides section and a footer with Start, as the reference's panel.</para>
    /// <para>When to use: When the model changes.</para>
    /// <para>Expected outcome: The panel shows the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Render()
    {
        foreach (Node child in _content.GetChildren())
        {
            _content.RemoveChild(child);
            child.QueueFree();
        }

        _content.AddChild(Header(_model is null ? "Looking for maps." : _model.Map is null ? LobbyModel.NoMapsText : _model.Caption));
        if (_model?.Map is null)
        {
            return;
        }

        var body = Section("MAP");
        AddTabs(body, _model);
        _content.AddChild(Padded(body));
        _content.AddChild(Rule());
        var sides = Section("SIDES");
        sides.AddChild(Muted($"{_model.Rows.Length} of {_model.Map.MaxSides} sides in play"));
        var observe = new CheckBox { Text = "Observe only: an AI commander plays every side", ButtonPressed = _model.ObserveOnly };
        observe.Toggled += pressed => Use(_model.WithObserveOnly(pressed));
        sides.AddChild(observe);
        foreach ((LobbyRow row, int index) in _model.Rows.Select((row, index) => (row, index)))
        {
            sides.AddChild(SideRow(_model, row, index));
        }

        Button add = Action("Add another opponent", _model.Rows.Length < _model.Map.MaxSides, () => Use(_model.AddSide()));
        add.Icon = ChromeIcons.Plus;
        add.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        sides.AddChild(add);
        _content.AddChild(Padded(sides));
        _content.AddChild(Rule());
        var footer = new VBoxContainer();
        Button start = Action("Start game", _model.CanStart, () => StartRequested?.Invoke(_model));
        start.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        start.CustomMinimumSize = new Vector2(0f, 42f);
        start.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        footer.AddChild(start);
        _content.AddChild(Padded(footer));
    }

    /// <summary>Makes the header.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 50 px header with the sentence that says what Start does and a line under it.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A box 50 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence.</param>
    private static VBoxContainer Header(string text)
    {
        var box = new VBoxContainer();
        var label = new Label { Text = text, CustomMinimumSize = new Vector2(0f, 49f), VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddChild(label);
        box.AddChild(margin);
        box.AddChild(Rule());
        return box;
    }

    /// <summary>Makes a section with its small caps title.</summary>
    /// <remarks>
    /// <para>Purpose: MAP and SIDES, in the reference's muted caps.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A box that holds the title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title.</param>
    private static VBoxContainer Section(string title)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.MutedText));
        box.AddChild(label);
        return box;
    }

    /// <summary>Puts 16 px of space around a section.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's panel sections have 16 px padding.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A margin around the box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The section.</param>
    private static MarginContainer Padded(Control inner)
    {
        var margin = new MarginContainer();
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 16);
        }

        margin.AddChild(inner);
        return margin;
    }

    /// <summary>Makes a one pixel rule.</summary>
    /// <remarks>
    /// <para>Purpose: The line between the header and the sections.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A line in the border color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ColorRect Rule() => new() { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Divider) };

    /// <summary>Makes a muted 12 px line.</summary>
    /// <remarks>
    /// <para>Purpose: The sides caption.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Muted(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.MutedText));
        return label;
    }

    /// <summary>Adds the Global and Regional tabs, and the region choice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference chooses the global map or a region on two tabs. Global is the global map, and Regional lists every other map.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: The tabs, with the chosen one in the on color and a line under it, and under Regional the Region dropdown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The Map section.</param>
    /// <param name="model">The model.</param>
    private void AddTabs(VBoxContainer body, LobbyModel model)
    {
        bool global = string.Equals(model.Map!.Id, MapCatalog.GlobalId, StringComparison.Ordinal);
        MapSummary[] regions = [.. model.Maps.Where(map => !string.Equals(map.Id, MapCatalog.GlobalId, StringComparison.Ordinal))];
        if (!global)
        {
            _regionId = model.Map.Id;
        }

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 0);
        MapSummary? globalMap = model.Maps.FirstOrDefault(map => string.Equals(map.Id, MapCatalog.GlobalId, StringComparison.Ordinal));
        tabs.AddChild(Tab("Global", global, globalMap is not null, () => Use(model.ChooseMap(MapCatalog.GlobalId))));
        string? target = regions.FirstOrDefault(map => string.Equals(map.Id, _regionId, StringComparison.Ordinal))?.Id ?? regions.FirstOrDefault()?.Id;
        tabs.AddChild(Tab("Regional", !global, target is not null, () => Use(model.ChooseMap(target!))));
        body.AddChild(tabs);
        body.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Border) });
        if (global)
        {
            return;
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(new Label { Text = "Region", CustomMinimumSize = new Vector2(60f, 0f) });
        var picker = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        for (int index = 0; index < regions.Length; index++)
        {
            picker.AddItem(regions[index].DisplayName, index);
            if (string.Equals(regions[index].Id, model.Map.Id, StringComparison.Ordinal))
            {
                picker.Selected = index;
            }
        }

        picker.ItemSelected += index => Use(model.ChooseMap(regions[(int)index].Id));
        row.AddChild(picker);
        body.AddChild(row);
    }

    /// <summary>Makes one tab.</summary>
    /// <remarks>
    /// <para>Purpose: 12 px text, dimmed teal when off and teal with a light edge when on, as the reference's tab bars.</para>
    /// <para>When to use: By <see cref="AddTabs"/>.</para>
    /// <para>Expected outcome: A button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="on">Whether the tab is chosen.</param>
    /// <param name="enabled">Whether it can be chosen.</param>
    /// <param name="action">What choosing does.</param>
    private static Button Tab(string text, bool on, bool enabled, Action action)
    {
        var button = new Button { Text = text, Disabled = !enabled, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(110f, 30f) };
        var colors = AgentWars.Presentation.Style.ChromeColors.ButtonFace;
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(on ? colors : AgentWars.Presentation.Style.ChromeColors.ButtonDisabled), BorderColor = ChromeTheme.ToColor(on ? AgentWars.Presentation.Style.ChromeColors.Accent : AgentWars.Presentation.Style.ChromeColors.Divider), BorderWidthBottom = on ? 2 : 0, ContentMarginLeft = 10f, ContentMarginRight = 10f };
            box.SetBorderWidthAll(on ? 1 : 0);
            button.AddThemeStyleboxOverride(state, box);
        }

        if (on)
        {
            button.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        button.AddThemeFontSizeOverride("font_size", 12);
        button.Pressed += action;
        return button;
    }

    /// <summary>Adds the row of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's flag, Human or AI, a home dropdown and a randomize button.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A home choice that the model accepts or ignores.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="row">The row.</param>
    /// <param name="index">The row's index.</param>
    private HBoxContainer SideRow(LobbyModel model, LobbyRow row, int index)
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);
        var badge = new SeatBadge();
        badge.Show(row.Number);
        line.AddChild(badge);
        line.AddChild(new Label { Text = row.Kind == SeatKind.Human ? "You" : $"Opponent {row.Number - 1}", CustomMinimumSize = new Vector2(76f, 0f) });
        var homes = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true };
        ImmutableArray<HomeSummary> free = model.FreeHomes(index);
        for (int item = 0; item < free.Length; item++)
        {
            homes.AddItem(free[item].DisplayName, item);
            if (string.Equals(free[item].Id, row.HomeId, StringComparison.Ordinal))
            {
                homes.Selected = item;
            }
        }

        homes.ItemSelected += item => Use(model.SetHome(index, free[(int)item].Id));
        line.AddChild(homes);
        Button random = Action("\u21bb", true, () => Use(model.Randomize(index, count => System.Security.Cryptography.RandomNumberGenerator.GetInt32(count))));
        random.CustomMinimumSize = new Vector2(32f, 32f);
        random.TooltipText = "Pick a home at random";
        line.AddChild(random);
        if (index == model.Rows.Length - 1 && model.Rows.Length > LobbyModel.MinSides)
        {
            Button remove = Action(string.Empty, true, () => Use(model.RemoveSide()));
            remove.Icon = ChromeIcons.Cross;
            remove.CustomMinimumSize = new Vector2(26f, 26f);
            remove.TooltipText = "Remove this opponent";
            line.AddChild(remove);
        }

        return line;
    }

    /// <summary>Makes a button.</summary>
    /// <remarks>
    /// <para>Purpose: One line for each button of the screen.</para>
    /// <para>When to use: By the methods that build rows.</para>
    /// <para>Expected outcome: A button that runs the action when pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="enabled">Whether the button works.</param>
    /// <param name="action">What it does.</param>
    private static Button Action(string text, bool enabled, Action action)
    {
        var button = new Button { Text = text, Disabled = !enabled };
        button.Pressed += action;
        return button;
    }
}
