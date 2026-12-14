using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Godot.Replay;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="LobbyModel"/>: the map, a row for each side with its numbered flag, Human or AI and home, Add and Remove side, Observe only, the caption and Start. It holds no rule; every choice goes through the model and the screen draws the model that comes back. Nothing for chat, invitations or options that are not built is offered.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when the installed maps are known, and listen to <see cref="StartRequested"/>.</para>
/// <para>Expected outcome: Start raises the event with the chosen model when every row has a home. No key starts a match by itself; Enter only presses a button that has the focus.</para>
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

    /// <summary>Whether the panel is folded to its header, which then holds Start in place of the sentence.</summary>
    private bool _collapsed;

    /// <summary>The scrolling body between the header and the Start button.</summary>
    private ScrollContainer? _scroll;

    /// <summary>The list that the body scrolls.</summary>
    private VBoxContainer? _scrolled;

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

    /// <summary>Raised when the player picks a recording to watch.</summary>
    /// <remarks>
    /// <para>Purpose: The game client opens the recording on a worker.</para>
    /// <para>When to use: Listen to it once. The path is never logged.</para>
    /// <para>Expected outcome: Raised once for each file that the file dialog returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? RecordingChosen;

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
        var backdrop = new ColorRect { Color = ChromeTheme.ToColor(ChromeColors.Bar) };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);
        var bar = new PanelContainer { CustomMinimumSize = new Vector2(0f, TopBar.BarHeight) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        var barBox = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1, ContentMarginLeft = 16f };
        bar.AddThemeStyleboxOverride("panel", barBox);
        var title = new Label { Text = "New game", VerticalAlignment = VerticalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 15);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(title);
        var picker = new RecordingPicker { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        picker.Chosen += path => RecordingChosen?.Invoke(path);
        row.AddChild(picker);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(4f, 0f) });
        bar.AddChild(row);
        AddChild(bar);
        _panel = new PanelContainer { CustomMinimumSize = new Vector2(PanelWidth, 0f), Position = new Vector2(12f, TopBar.BarHeight + 12f) };
        _panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6 });
        AddChild(_panel);
        _content.AddThemeConstantOverride("separation", 0);
        _panel.AddChild(_content);
        Render();
    }

    /// <summary>Keeps the panel inside the window.</summary>
    /// <remarks>
    /// <para>Purpose: As in the reference, the panel is as tall as its content up to the window's height less 12 px above and below, and only the body scrolls past that, so Start game can always be reached.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The body's height is the room that the header and the footer leave, or its whole content when that is less.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_scroll is null || _scrolled is null)
        {
            return;
        }

        float others = _content.GetChildren().OfType<Control>().Where(child => child != _scroll).Sum(child => child.GetCombinedMinimumSize().Y);
        float room = Size.Y - _panel.Position.Y - 12f - others - 2f;
        float wanted = Math.Max(Math.Min(_scrolled.GetCombinedMinimumSize().Y, room), 40f);
        if (!Mathf.IsEqualApprox(_scroll.CustomMinimumSize.Y, wanted))
        {
            _scroll.CustomMinimumSize = new Vector2(0f, wanted);
            _panel.ResetSize();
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

    /// <summary>Scrolls a new body to where the last one was.</summary>
    /// <remarks>
    /// <para>Purpose: Every choice draws the panel again, and a player who set the sixth side's home must not be thrown back to the top of the list.</para>
    /// <para>When to use: For each new body, before its first layout.</para>
    /// <para>Expected outcome: The body is scrolled as soon as its first layout knows its height, before anything is drawn. A shorter body stops at its end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scroll">The new scrolling body.</param>
    /// <param name="content">The list inside it.</param>
    /// <param name="offset">The pixels that the last body was scrolled by.</param>
    private static void KeepScroll(ScrollContainer scroll, Control content, int offset)
    {
        if (offset <= 0)
        {
            return;
        }

        VScrollBar bar = scroll.GetVScrollBar();
        void Restore()
        {
            // The bar starts with a made-up range, and only the layout gives it the height of the list and of the window onto it.
            if (bar.Page > 0.0 && Mathf.IsEqualApprox(bar.MaxValue, content.GetCombinedMinimumSize().Y))
            {
                bar.Changed -= Restore;
                scroll.ScrollVertical = offset;
            }
        }

        bar.Changed += Restore;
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
        int scrolledTo = _scroll?.ScrollVertical ?? 0;
        foreach (Node child in _content.GetChildren())
        {
            _content.RemoveChild(child);
            child.QueueFree();
        }

        _scroll = null;
        _scrolled = null;
        Button? foldedStart = null;
        if (_collapsed && _model is { Map: not null } folded)
        {
            foldedStart = Action("Start game", folded.CanStart, () => StartRequested?.Invoke(folded));
            foldedStart.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foldedStart.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        _content.AddChild(Header(_model is null ? "Looking for maps." : _model.Map is null ? LobbyModel.NoMapsText : _model.Caption, _model?.Map is not null, _collapsed, () =>
        {
            _collapsed = !_collapsed;
            Render();
        }, foldedStart));
        if (_model?.Map is null || _collapsed)
        {
            return;
        }

        var scrolled = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scrolled.AddThemeConstantOverride("separation", 0);
        _scrolled = scrolled;
        _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Name = "Body" };
        _scroll.AddChild(scrolled);
        KeepScroll(_scroll, scrolled, scrolledTo);
        var body = Section("MAP");
        AddTabs(body, _model);
        scrolled.AddChild(Padded(body));
        scrolled.AddChild(Rule());
        var sides = Section("SIDES");
        sides.AddChild(Muted(_model.SidesCaption));
        var observe = new CheckBox { Text = "Observe only: an AI commander plays every side", ButtonPressed = _model.ObserveOnly };
        observe.Toggled += pressed => Use(_model.WithObserveOnly(pressed));
        sides.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
        sides.AddChild(observe);
        foreach ((LobbyRow row, int index) in _model.Rows.Select((row, index) => (row, index)))
        {
            sides.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
            sides.AddChild(SideRow(_model, row, index));
        }

        sides.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f) });
        Button add = Action(string.Empty, _model.Rows.Length < _model.Map.MaxSides, () => Use(_model.AddSide()));
        add.CustomMinimumSize = new Vector2(0f, 28f);
        add.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        add.AddChild(IconAndText(ChromeIcons.Plus, _model.AddSideText, _model.Rows.Length < _model.Map.MaxSides));
        sides.AddChild(add);
        scrolled.AddChild(Padded(sides));
        _content.AddChild(_scroll);
        _content.AddChild(Rule());
        var footer = new VBoxContainer();
        Button start = Action("Start game", _model.CanStart, () => StartRequested?.Invoke(_model));
        start.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        start.CustomMinimumSize = new Vector2(0f, 42f);
        start.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        footer.AddChild(start);
        _content.AddChild(Padded(footer));
    }

    /// <summary>Makes a plus sign and words that sit side by side in the middle of a button.</summary>
    /// <remarks>
    /// <para>Purpose: A Godot button puts its icon at the left edge when its text is centered, but the reference's "Add another opponent" has the plus sign right beside its words, 6 px apart.</para>
    /// <para>When to use: As a child of a button with no text of its own.</para>
    /// <para>Expected outcome: A centered row that takes no clicks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    /// <param name="text">The words, 12.5 px.</param>
    /// <param name="enabled">Whether the button works, which sets the color.</param>
    private static CenterContainer IconAndText(Texture2D icon, string text, bool enabled)
    {
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        Color color = ChromeTheme.ToColor(enabled ? ChromeColors.Text : ChromeColors.DisabledText);
        row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(14f, 14f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, Modulate = color, MouseFilter = MouseFilterEnum.Ignore });
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 13);
        label.AddThemeColorOverride("font_color", color);
        row.AddChild(label);
        center.AddChild(row);
        return center;
    }

    /// <summary>Makes the header.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 50 px bar with a 32 px column at its left that folds the panel, the sentence that says what Start does, and a line under it. Folded, Start takes the place of the sentence.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A box 50 px high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence.</param>
    /// <param name="foldable">Whether the chevron shows.</param>
    /// <param name="collapsed">Whether the panel is folded.</param>
    /// <param name="toggle">What the chevron does.</param>
    /// <param name="start">The Start button that shows instead of the sentence while folded, or null.</param>
    private static VBoxContainer Header(string text, bool foldable, bool collapsed, Action toggle, Button? start)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 49f) };
        bar.AddThemeConstantOverride("separation", 0);
        if (foldable)
        {
            var chevron = new Button { Icon = collapsed ? ChromeIcons.ChevronDown : ChromeIcons.ChevronUp, CustomMinimumSize = new Vector2(32f, 0f), FocusMode = Control.FocusModeEnum.None, TooltipText = collapsed ? "Show the choices" : "Hide the choices", IconAlignment = HorizontalAlignment.Center, ExpandIcon = false, Name = "FoldButton" };
            foreach (string state in new[] { "normal", "pressed", "disabled", "focus" })
            {
                chevron.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthRight = 1 });
            }

            foreach (string state in new[] { "hover", "hover_pressed" })
            {
                chevron.AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Raised), BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthRight = 1 });
            }

            chevron.Pressed += toggle;
            bar.AddChild(chevron);
        }

        if (start is not null)
        {
            var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            foreach (string side in new[] { "left", "right", "top", "bottom" })
            {
                margin.AddThemeConstantOverride($"margin_{side}", 6);
            }

            margin.AddChild(start);
            bar.AddChild(margin);
        }
        else
        {
            var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            label.AddThemeFontSizeOverride("font_size", 15);
            label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            var margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", foldable ? 10 : 16);
            margin.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            margin.AddChild(label);
            bar.AddChild(margin);
        }

        box.AddChild(bar);
        if (!collapsed)
        {
            box.AddChild(Rule());
        }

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
    /// <param name="separation">The space between the section's lines, which the title's own space makes up to 10 px.</param>
    private static VBoxContainer Section(string title, int separation = 0)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        box.AddChild(label);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f - separation) });
        return box;
    }

    /// <summary>Puts 16 px of space around a section.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's panel sections have 14 px above, 16 px below and 18 px at the sides.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A margin around the box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The section.</param>
    private static MarginContainer Padded(Control inner)
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 18);
        margin.AddThemeConstantOverride("margin_right", 18);
        margin.AddThemeConstantOverride("margin_top", 14);
        margin.AddThemeConstantOverride("margin_bottom", 16);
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
    private static ColorRect Rule() => new() { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider) };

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
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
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
        body.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Border) });
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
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
        Button randomRegion = Action("\u21bb", true, () => Use(model.RandomRegion(count => System.Security.Cryptography.RandomNumberGenerator.GetInt32(count))));
        randomRegion.CustomMinimumSize = new Vector2(30f, 30f);
        randomRegion.TooltipText = "Pick one of the listed regions at random, including the region already shown.";
        randomRegion.Name = "RandomRegion";
        row.AddChild(randomRegion);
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
        button.AddThemeFontSizeOverride("font_size", 13);
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(on ? ChromeColors.ButtonFace : ChromeColors.ButtonDisabled), BorderColor = ChromeTheme.ToColor(on ? ChromeColors.Accent : ChromeColors.Divider), BorderWidthBottom = on ? 2 : 0, ContentMarginLeft = 10f, ContentMarginRight = 10f };
            box.SetBorderWidthAll(on ? 1 : 0);
            button.AddThemeStyleboxOverride(state, box);
        }

        if (on)
        {
            button.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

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
        var line = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 30f) };
        line.AddThemeConstantOverride("separation", 6);
        var badge = new SeatBadge();
        badge.Show(row.Number);
        line.AddChild(badge);
        line.AddChild(new Label { Text = model.NameOf(row), CustomMinimumSize = new Vector2(76f, 0f) });
        var homes = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true };
        ImmutableArray<HomeChoice> choices = model.HomeChoices(index);
        for (int item = 0; item < choices.Length; item++)
        {
            homes.AddItem(choices[item].Text, item);
            homes.SetItemDisabled(item, choices[item].IsTaken);
            if (string.Equals(choices[item].Home.Id, row.HomeId, StringComparison.Ordinal))
            {
                homes.Selected = item;
            }
        }

        homes.ItemSelected += item => Use(model.SetHome(index, choices[(int)item].Home.Id));
        line.AddChild(homes);
        Button random = Action("\u21bb", true, () => Use(model.Randomize(index, count => System.Security.Cryptography.RandomNumberGenerator.GetInt32(count))));
        random.CustomMinimumSize = new Vector2(30f, 30f);
        random.TooltipText = "Pick a home at random";
        line.AddChild(random);
        if (row.Kind != SeatKind.Human && index == model.Rows.Length - 1)
        {
            Button remove = Action(string.Empty, model.Rows.Length > LobbyModel.MinSides, () => Use(model.RemoveSide()));
            remove.Icon = ChromeIcons.Cross;
            remove.IconAlignment = HorizontalAlignment.Center;
            remove.ExpandIcon = true;
            foreach ((string state, RgbColor fill) in new[] { ("normal", ChromeColors.ButtonFace), ("focus", ChromeColors.ButtonFace), ("hover", ChromeColors.ButtonHover), ("pressed", ChromeColors.ButtonHover), ("disabled", ChromeColors.ButtonDisabled) })
            {
                remove.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(fill, 0, 0));
            }

            remove.CustomMinimumSize = new Vector2(18f, 18f);
            remove.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            remove.TooltipText = model.ObserveOnly ? "Remove this side" : "Remove this opponent";
            line.AddChild(remove);
        }
        else
        {
            line.AddChild(new Control { CustomMinimumSize = new Vector2(18f, 0f) });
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
