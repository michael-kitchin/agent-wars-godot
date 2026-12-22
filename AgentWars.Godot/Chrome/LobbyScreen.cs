using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Godot.Replay;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;
using static AgentWars.Godot.Chrome.LobbyParts;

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

    /// <summary>The panel.</summary>
    private LobbyFrame _panel = null!;

    /// <summary>The ground behind the panel: dark until the preview's map is drawn, and clear over it or over a match.</summary>
    private ColorRect _backdrop = null!;

    /// <summary>The name of the map that the preview is still loading, shown on the dark ground.</summary>
    private readonly Label _previewName = new() { Visible = false, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Whether the preview's map is drawn, which clears the ground.</summary>
    private bool _previewDrawn;

    /// <summary>The screen's own top bar, hidden over a match.</summary>
    private PanelContainer _bar = null!;

    /// <summary>Whether the panel is folded to its header, which then holds Start in place of the sentence.</summary>
    private bool _collapsed;

    /// <summary>The scrolling body between the header and the Start button.</summary>
    private ScrollContainer? _scroll;

    /// <summary>The list that the body scrolls.</summary>
    private VBoxContainer? _scrolled;

    /// <summary>The regional map last chosen, so that the Regional tab returns to it.</summary>
    private string? _regionId;

    /// <summary>The file dialog for a recording, once built.</summary>
    private RecordingPicker? _picker;

    /// <summary>Opens the file dialog for a recording.</summary>
    /// <remarks>
    /// <para>Purpose: The title screen's Watch a recording uses the new-game screen's picker, so one dialog serves both.</para>
    /// <para>When to use: When the title screen chooses it.</para>
    /// <para>Expected outcome: The system's file dialog opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PickRecording() => _picker?.Open();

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

    /// <summary>Raised when Back is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the player back to the title screen.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised on a press of Back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? BackRequested;

    /// <summary>Raised when the close button or Escape closes the screen over a match.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the player to the running match.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised only while <see cref="OverMatch"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Whether the screen floats over a running match.</summary>
    /// <remarks>
    /// <para>Purpose: Over a match the screen has no bar of its own and a clear ground, so the map stays visible, and it has a close button.</para>
    /// <para>When to use: Read by the client, set through <see cref="SetOverMatch"/>.</para>
    /// <para>Expected outcome: False on the title route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OverMatch { get; private set; }

    /// <summary>The choices on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The client gives them to the map preview when the screen shows.</para>
    /// <para>When to use: Read by the client.</para>
    /// <para>Expected outcome: Null before the maps are read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyModel? Model => _model;

    /// <summary>The Game Options popover and the choices that an opening resets.</summary>
    private readonly LobbyOptionsHost _options;

    /// <summary>The commander buttons, popover, keys and model list.</summary>
    /// <remarks>
    /// <para>Purpose: The client sets its keys and model list on it.</para>
    /// <para>When to use: By the client, once.</para>
    /// <para>Expected outcome: The same host each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyCommanders Commanders { get; }

    /// <summary>Makes the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Binds the options host and the commanders host to this screen's model.</para>
    /// <para>When to use: When the client builds its screens.</para>
    /// <para>Expected outcome: A screen that is not in the tree yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyScreen()
    {
        _options = new LobbyOptionsHost(() => _model, Use);
        Commanders = new LobbyCommanders(() => _model, Use);
    }

    /// <summary>The nickname that the settings file holds.</summary>
    /// <remarks>
    /// <para>Purpose: A screen that opens starts with it in the nickname field.</para>
    /// <para>When to use: Set by the client before the screen opens.</para>
    /// <para>Expected outcome: Empty when none was saved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string SavedNickname { get => _options.SavedNickname; set => _options.SavedNickname = value; }

    /// <summary>Raised when the player keeps a nickname.</summary>
    /// <remarks>
    /// <para>Purpose: The client saves it in the settings file.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The text as typed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? NicknameKept { add => _options.NicknameKept += value; remove => _options.NicknameKept -= value; }

    /// <summary>Shows a kept model again as a screen that opens.</summary>
    /// <remarks>
    /// <para>Purpose: The screen opens over a match, or comes back after a match ends, with its map and sides kept and its other choices reset.</para>
    /// <para>When to use: When the screen opens and a model was chosen before.</para>
    /// <para>Expected outcome: The model with new options, or nothing when none was chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chosen">The model chosen before, or null.</param>
    public void Reopen(LobbyModel? chosen) => _options.Reopen(chosen);

    /// <summary>Resets the choices as an opening does.</summary>
    /// <remarks>
    /// <para>Purpose: Opening the screen from the title resets every choice except the size.</para>
    /// <para>When to use: When the screen opens from the title.</para>
    /// <para>Expected outcome: The same map and sides with new options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ResetOptions() => _options.Reopen(_model);

    /// <summary>Raised each time the choices change.</summary>
    /// <remarks>
    /// <para>Purpose: The map preview follows the map and the homes.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised with the new model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyModel>? ModelChanged;

    /// <summary>Shows or clears the dark ground and the map's name that wait for the preview.</summary>
    /// <remarks>
    /// <para>Purpose: A dark ground and the map's name show until the preview's map is there, and then the map shows around the panel.</para>
    /// <para>When to use: When the preview's status changes.</para>
    /// <para>Expected outcome: The ground is clear and lets the camera have the mouse while the map is drawn, and dark with the name before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loading">The name of the map that is not drawn yet, or null.</param>
    /// <param name="drawn">Whether the preview's map is drawn.</param>
    public void SetPreviewStatus(string? loading, bool drawn)
    {
        _previewDrawn = drawn;
        _previewName.Text = loading ?? string.Empty;
        _previewName.Visible = IsNodeReady() && loading is not null && !OverMatch;
        ApplyGround();
    }

    /// <summary>Sets the ground's color and whether it takes the mouse.</summary>
    /// <remarks>
    /// <para>Purpose: Over a match the ground is clear and takes every click, so the match stays put. Over the preview it is clear and lets the camera pan and zoom. Otherwise it is the dark bar color.</para>
    /// <para>When to use: When either state changes.</para>
    /// <para>Expected outcome: One consistent ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyGround()
    {
        if (!IsNodeReady())
        {
            return;
        }

        bool clear = OverMatch || _previewDrawn;
        _backdrop.Color = clear ? new Color(0f, 0f, 0f, 0f) : ChromeTheme.ToColor(ChromeColors.Bar);
        _backdrop.MouseFilter = OverMatch || !_previewDrawn ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
    }

    /// <summary>The words of the Result section, while a finished match shows.</summary>
    /// <remarks>
    /// <para>Purpose: A result turns the screen into the match's result screen: the heading as the message, no close control, RESULT above MAP and New game on the button.</para>
    /// <para>When to use: Read by <see cref="Render"/>.</para>
    /// <para>Expected outcome: Null except over a finished match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchResultText? _result;

    /// <summary>The words of the start button.</summary>
    /// <remarks>
    /// <para>Purpose: A finished match is replaced by the next one, so the button reads New game.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: Start game, or New game on the result screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string StartText => _result is null ? "Start game" : "New game";

    /// <summary>Shows the screen as the result of a finished match.</summary>
    /// <remarks>
    /// <para>Purpose: The screen the player chose from stays as it is, with the choices kept, and gains the Result section. The body scrolls to the top so the result shows.</para>
    /// <para>When to use: When a match ends, with the screen open over it or just opened.</para>
    /// <para>Expected outcome: The screen renders again with the result, or without one for null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The words of the result, or null to clear it.</param>
    public void ShowResult(MatchResultText? result)
    {
        _result = result;
        _collapsed = false;
        Render();
        if (_scroll is not null)
        {
            _scroll.ScrollVertical = 0;
        }
    }

    /// <summary>Whether the result shows without the setup of another solo match below it.</summary>
    /// <remarks>
    /// <para>Purpose: After a match between computers, New game here would start a solo match and end the game for everyone, so the panel shows only the result.</para>
    /// <para>When to use: Set through <see cref="SetResultOnly"/>.</para>
    /// <para>Expected outcome: False, which draws the whole panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _resultOnly;

    /// <summary>Hides or shows the setup below a result.</summary>
    /// <remarks>
    /// <para>Purpose: The rule for when a result stands alone is in <see cref="AgentWars.Presentation.Network.NetworkResultBar.OffersSoloSetup"/>.</para>
    /// <para>When to use: When the strip below a result of a match between computers shows or hides.</para>
    /// <para>Expected outcome: A result on screen is drawn again without or with the Map, Sides and Forces sections and New game.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="resultOnly">Whether the result is all that shows.</param>
    public void SetResultOnly(bool resultOnly)
    {
        if (_resultOnly == resultOnly)
        {
            return;
        }

        _resultOnly = resultOnly;
        if (_result is not null)
        {
            Render();
        }
    }

    /// <summary>Switches between the full screen and the panel over a match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens the same panel over the match that goes on underneath.</para>
    /// <para>When to use: When the screen opens or closes over a match, and when it leaves the match behind.</para>
    /// <para>Expected outcome: The ground is clear and the bar is hidden over a match, the panel is at its corner and expanded, and the header has its close button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="over">Whether a match runs underneath.</param>
    public void SetOverMatch(bool over)
    {
        OverMatch = over;
        _result = null;
        _previewName.Visible = !over && _previewName.Text.Length > 0;
        ApplyGround();
        _bar.Visible = !over;
        _collapsed = false;
        _panel.PlaceAtCorner();
        Render();
    }

    /// <summary>Closes the screen on Escape when it floats over a match.</summary>
    /// <remarks>
    /// <para>Purpose: Escape returns to the match, and does nothing without one.</para>
    /// <para>When to use: Called by the engine for keys.</para>
    /// <para>Expected outcome: <see cref="CloseRequested"/> is raised once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (OverMatch && _result is null && Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            CloseRequested?.Invoke();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Raised when Settings is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Opens Settings without a match.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised on a press of Settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? SettingsRequested;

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
        _backdrop = new ColorRect { Color = ChromeTheme.ToColor(ChromeColors.Bar) };
        _backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_backdrop);
        MouseFilter = MouseFilterEnum.Ignore;
        _previewName.AddThemeFontSizeOverride("font_size", 22);
        _previewName.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _previewName.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _previewName.OffsetLeft = 160f;
        _previewName.OffsetRight = 460f;
        AddChild(_previewName);
        PanelContainer bar = _bar = new PanelContainer { CustomMinimumSize = new Vector2(0f, TopBar.BarHeight) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        var barBox = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1, ContentMarginLeft = 16f };
        bar.AddThemeStyleboxOverride("panel", barBox);
        var back = new Button { Text = "Back", Name = "Back", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        back.SetTip("Go back to the title screen.");
        back.Pressed += () => BackRequested?.Invoke();
        var title = new Label { Text = "New game", VerticalAlignment = VerticalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 15);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(back);
        row.AddChild(title);
        var load = new Button { Text = "Load game…", Name = "LoadGame", Disabled = true, FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        load.SetTip(ControlTips.Unavailable("Load game"));
        row.AddChild(load);
        var settings = new Button { Text = "Settings", Name = "SettingsButton", FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        settings.SetTip("Open Settings.");
        settings.Pressed += () => SettingsRequested?.Invoke();
        row.AddChild(settings);
        var picker = new RecordingPicker { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _picker = picker;
        picker.Chosen += path => RecordingChosen?.Invoke(path);
        row.AddChild(picker);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(4f, 0f) });
        bar.AddChild(row);
        AddChild(bar);
        _content.AddThemeConstantOverride("separation", 0);
        _panel = new LobbyFrame(_content) { AreaTop = TopBar.BarHeight };
        _panel.PlaceAtCorner();
        AddChild(_panel);
        AddChild(_options.Popover);
        AddChild(Commanders.Popover);
        VisibilityChanged += () =>
        {
            if (!IsVisibleInTree())
            {
                _options.Popover.Close();
                Commanders.Popover.Close();
            }
        };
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
        float room = Size.Y - TopBar.BarHeight - (2f * LobbyPanelPlace.Inset) - others - 2f;
        float wanted = Math.Max(Math.Min(_scrolled.GetCombinedMinimumSize().Y, room), 40f);
        if (!Mathf.IsEqualApprox(_scroll.CustomMinimumSize.Y, wanted))
        {
            _scroll.CustomMinimumSize = new Vector2(0f, wanted);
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
        LobbyModel model = LobbyModel.Create(maps).WithLastGame(Commanders.LastGame, Commanders.Keys?.HasRemembered == true);
        while (model.Map is not null && model.Rows.Length < sides && model.Rows.Length < model.Map.MaxSides)
        {
            model = model.AddSide();
        }

        model = model.WithOptions(_options.Opened(model.Options));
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
        Commanders.Follow(model);
        Render();
        _options.Follow(model);

        ModelChanged?.Invoke(model);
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
        if (_collapsed)
        {
            _options.Popover.Close();
            Commanders.Popover.Close();
        }

        Button? foldedStart = null;
        if (_collapsed && !(_result is not null && _resultOnly) && _model is { Map: not null } folded)
        {
            foldedStart = Action(StartText, folded.CanStart, () => StartRequested?.Invoke(folded));
            foldedStart.SetTip(folded.StartBlockedReason ?? ControlTips.Text(ControlTipKind.StartGame));
            foldedStart.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foldedStart.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        _content.AddChild(Header(_result?.Heading ?? (_model is null ? "Looking for maps." : _model.Map is null ? LobbyModel.NoMapsText : _model.CaptionFor(OverMatch)), _model?.Map is not null, _collapsed, () =>
        {
            _collapsed = !_collapsed;
            _panel.StartSlide();
            Render();
        }, foldedStart, OverMatch && _result is null ? () => CloseRequested?.Invoke() : null));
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
        if (_result is not null)
        {
            scrolled.AddChild(LobbyResult.Build(_result));
            if (_resultOnly)
            {
                _content.AddChild(_scroll);
                return;
            }
        }

        var body = Section("MAP");
        _regionId = LobbyMapTabs.Add(body, _model, _regionId, Use);
        scrolled.AddChild(Padded(body));
        scrolled.AddChild(Rule());
        var sides = Section("SIDES");
        sides.AddChild(Muted(_model.SidesCaption));
        var observe = new CheckBox { Text = "Observe only: an AI commander plays every side", ButtonPressed = _model.ObserveOnly };
        observe.Toggled += pressed => Use(_model.WithObserveOnly(pressed));
        observe.SetTip(ControlTipKind.ObserveOnly);
        sides.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
        sides.AddChild(observe);
        foreach ((LobbyRow row, int index) in _model.Rows.Select((row, index) => (row, index)))
        {
            sides.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
            sides.AddChild(LobbySideRow.Build(_model, row, index, Use, Commanders));
        }

        sides.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 10f) });
        Button add = Action(string.Empty, _model.Rows.Length < _model.Map.MaxSides, () => Use(_model.AddSide()));
        add.CustomMinimumSize = new Vector2(0f, 28f);
        add.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        add.SetTip(ControlTips.AddOpponent(_model.AddBlockedReason));
        add.AddChild(IconAndText(ChromeIcons.Plus, _model.AddSideText, _model.Rows.Length < _model.Map.MaxSides));
        sides.AddChild(add);
        scrolled.AddChild(Padded(sides));
        scrolled.AddChild(Rule());
        scrolled.AddChild(Padded(LobbyForces.Build(_model, options => Use(_model.WithOptions(options)), _options.Toggle)));
        _content.AddChild(_scroll);
        _content.AddChild(Rule());
        _content.AddChild(Footer(_model, StartText, () => StartRequested?.Invoke(_model)));
    }
}
