using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Views;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Protocol;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Replay;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>One open recording on screen.</summary>
/// <remarks>
/// <para>Purpose: Owns the map, the interface over it and the frames of one recording. It shows the step that opened first, frames it as a watched match's first view, and leaves when P, Escape or Close recording asks. The player runs the steps, and the panel shows them.</para>
/// <para>When to use: The game client adds one when <see cref="RecordingLoader"/> has opened a recording, and frees it with <see cref="Close"/>.</para>
/// <para>Expected outcome: The map shows the recorded turn with every side, no fog and no orders. Nothing here changes a rule.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReplayScreen : Node
{
    /// <summary>The distance of the Close recording button from the left and the bottom edge.</summary>
    private const float Margin = 12f;

    /// <summary>The map on screen.</summary>
    private MatchMap _map = null!;

    /// <summary>Applies a changed choice to the camera.</summary>
    private Action<AgentWars.Presentation.Settings.ClientPreferences>? _applyPreferences;

    /// <summary>The interface over the map.</summary>
    private MatchChrome _chrome = null!;

    /// <summary>The corner that holds the Close recording button.</summary>
    private VBoxContainer _corner = null!;

    /// <summary>The charts of the recording, cut at the turn on screen.</summary>
    private ReplayCharts? _replayCharts;

    /// <summary>Opens and refreshes the charts dialog.</summary>
    private ChartsHost? _charts;

    /// <summary>The frame on screen, or null before the first one.</summary>
    private ReplayFrame? _frame;

    /// <summary>How far the player moved the panel from its home at the bottom left, kept until the program closes and not saved.</summary>
    private static Vector2 _shift;

    /// <summary>The replay panel.</summary>
    private ReplayPanel _panel = null!;

    /// <summary>The panel that names the winner of a finished match.</summary>
    private readonly ReplayResultPanel _result = new();

    /// <summary>The player that runs the steps.</summary>
    private ReplayPlayer _player = null!;

    /// <summary>Whether <see cref="Close"/> has run.</summary>
    private bool _closed;

    /// <summary>The battle scenes of the recording's beats.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows on the same tilted map as a battle of a match.</para>
    /// <para>When to use: By the player, through its director.</para>
    /// <para>Expected outcome: Made in <see cref="_Ready"/> and closed with the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PastBattleStage? _past;

    /// <summary>Decides when a hex may speak, and what it says.</summary>
    private HexTips? _tips;

    /// <summary>Gets the gate for engine calls from a worker.</summary>
    /// <remarks>
    /// <para>Purpose: A battle scene is built on a worker.</para>
    /// <para>When to use: Set it before the screen enters the tree.</para>
    /// <para>Expected outcome: The client's one gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public EngineGate Gate { get; init; } = null!;

    /// <summary>The recording that was opened.</summary>
    public OpenedRecording Opened { get; init; } = null!;

    /// <summary>The launch options, which carry the view, the look, the turn of the camera and the relief.</summary>
    public MapLaunchOptions Options { get; init; } = new();

    /// <summary>The root that the interface goes into.</summary>
    public Control InterfaceRoot { get; init; } = null!;

    /// <summary>The player's saved display choices.</summary>
    public ClientSettings Settings { get; init; } = null!;

    /// <summary>The layer that shows tips, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A replay gives it the hex tooltip's source.</para>
    /// <para>When to use: Set by the recording host.</para>
    /// <para>Expected outcome: The replay sets and clears the layer's hex source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal TooltipLayer? Tips { get; init; }

    /// <summary>Raised when the player asks to leave.</summary>
    /// <remarks>
    /// <para>Purpose: The game client closes the screen and shows the new-game screen.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for P, Escape or the button, also while a turn plays or loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LeaveRequested;

    /// <summary>Tells whether the first frame is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for it.</para>
    /// <para>When to use: By the screenshot node, through the game client.</para>
    /// <para>Expected outcome: True once the map has drawn a board and the first step, which can be a beat, is on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _map?.IsDrawn == true && _player?.HasOpened == true;

    /// <summary>Stops listening to the settings.</summary>
    /// <remarks>
    /// <para>Purpose: A freed screen must not receive a changed choice.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No handler stays on the settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        if (_applyPreferences is not null)
        {
            Settings.Changed -= _applyPreferences;
            _applyPreferences = null;
        }
    }

    /// <summary>Builds the map and the interface and shows the first frame.</summary>
    /// <remarks>
    /// <para>Purpose: Wires the chrome as a watched match's is, in replay mode, and applies the options.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The recorded turn is on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        LoadedMap loaded = Opened.Loaded;
        _map = new MatchMap { Name = "Replay" };
        AddChild(_map);
        _map.Build(loaded.Content, Options.View, Options.Turn);
        _map.WarmUp(loaded.Map.Profile.MaxSides);
        _chrome = new MatchChrome { Name = "ReplayChrome", IsReplay = true, Preferences = Settings };
        InterfaceRoot.AddChild(_chrome);
        _chrome.Attach(_map.Input, new PlayTheater(_map.Input));
        _tips = new HexTips(() => _map.Input.PointerHex, () => default, () => (_chrome.PopupOpen, _chrome.Playing), () => _map.Input.LonePiece);
        if (Tips is not null)
        {
            Tips.Hex = _tips;
        }

        string relief = ReliefChoice.NameFor(Options, Settings);
        _chrome.ShowRelief(MapLoader.ParseRelief(relief));
        _chrome.Options.Dialog.ReliefChosen += choice =>
        {
            _map.SetRelief(choice);
            if (!Options.ReliefGiven)
            {
                Settings.Save(choice);
            }
        };
        PreferenceEffects.Apply(_map.Rig, Settings.Current);
        _applyPreferences = preferences => PreferenceEffects.Apply(_map.Rig, preferences);
        Settings.Changed += _applyPreferences;
        _map.ViewShift = () => (_chrome.Size.X - _chrome.ConsoleLeft()) / 2f;
        _chrome.Minimap.Attach(_map.Surface, _map.Footprint);
        _map.Inspection.Modes = Settings.MapModes;
        _chrome.ScaleBar.Attach(() => _map.MetersPerPixel(_chrome.Size.Y), _chrome.ConsoleLeft);
        AddCorner();
        _replayCharts = new ReplayCharts(Opened.Recording);
        _charts = new ChartsHost(InterfaceRoot, ChartsNow, () => _chrome.Options.Dialog.Visible, () => null);
        _chrome.AddChild(_charts);
        _map.Rig.KeysBlocked = () => _charts.IsOpen;
        _past = new PastBattleStage(StageParts());
        _player = new ReplayPlayer(Opened.Frames, Opened.Step, _map, _chrome, ShowFrame, _past);
        ReplayPanelLinks.Connect(_panel, _player, delta => _shift += delta, on => ReplayFollow.On = on);
        _player.Changed += ShowPanel;
        HexCell? look = Options.Look is string text ? HexCell.TryParse(text) : null;
        _player.ShowFirst(Opened.First, look);
        if (Options.Measure is string file)
        {
            _player.Loops = true;
            _player.LoopStep = Options.RecordingTurn is null ? 0 : Opened.Step;
            AddChild(new MapMeasurement { View = new MeasuredMatch(() => IsDrawn, () => false, _map, loaded.Map), Options = Options with { MapId = loaded.Map.Profile.Id }, File = file });
        }
        _panel.Follow = ReplayFollow.On;
        _player.Follow = ReplayFollow.On;
        ShowPanel();
        GameLog.Info("Replaying a recording of {0} turns in {1} steps", Opened.Recording.Turns.Length, Opened.Frames.Steps.Length);
    }

    /// <summary>Gives the battle stage what it takes from this screen.</summary>
    /// <remarks>
    /// <para>Purpose: The scenes share the screen's map, chrome and pack.</para>
    /// <para>When to use: Once, when the screen is ready.</para>
    /// <para>Expected outcome: Every side shows, as the rest of a recording does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PastBattleStageParts StageParts() => new()
    {
        Loading = new BattleLoadingParts
        {
            Parent = this,
            World = _map,
            Loaded = Opened.Loaded,
            Gate = Gate,
            Relief = () => Options.ReliefGiven ? MapLoader.ParseRelief(Options.Relief) : Settings.Relief,
        },
        Chrome = _chrome,
        Settings = Settings,
        Tips = Tips,
        Seats = () => new StageSeats(null, true, _frame?.View.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => seat.Id).ToHashSet() ?? []),
    };

    /// <summary>Builds the charts of the turn on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The charts show the recorded match up to the replay's turn, and say that they could not be loaded when the facts do not fit the map.</para>
    /// <para>When to use: When the charts open and each time a frame shows.</para>
    /// <para>Expected outcome: A snapshot, or null after a failure that is logged by type only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ChartsSnapshot? ChartsNow()
    {
        if (_frame is null)
        {
            return null;
        }

        try
        {
            return _replayCharts!.Snapshot(Opened.Loaded.Map, _frame.View, _frame.TurnNumber);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or KeyNotFoundException or IndexOutOfRangeException)
        {
            GameLog.Info("The charts of a recording could not be built: {0}", exception.GetType().Name);
            return null;
        }
    }

    /// <summary>Shows a frame's view in the interface.</summary>
    /// <remarks>
    /// <para>Purpose: Updates the top bar and the console, with every seat ready, so no chip shows a running clock. The player draws the board.</para>
    /// <para>When to use: When a step is shown or an animation into it starts.</para>
    /// <para>Expected outcome: The interface shows the frame's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    private void ShowFrame(ReplayFrame frame)
    {
        _frame = frame;
        _charts?.MarkChanged();
        ImmutableArray<SeatStatus> seats = [.. frame.View.Seats.Select(seat => new SeatStatus(seat.Id, seat.Kind, seat.Nickname ?? string.Empty, SeatPhase.Ready))];
        _chrome.Mercenaries = frame.Mercenaries;
        _chrome.Update(Opened.Loaded.Map, frame.View, frame.Board, seats, null);
        _tips?.SetView(Opened.Loaded.Map, frame.View, null);
        _map.Inspection.SetView(Opened.Loaded.Map, frame.View, null);
        // The result belongs to the match and not to the step, whose view is an earlier one when the last step is a beat.
        MatchView final = Opened.Final;
        bool shows = ReplayPanelModel.ShowsResult(Opened.Frames.Steps.IndexOf(frame.Step), Opened.Frames.Steps.Length, final.Result is not null);
        SeatId? viewer = final.Seats.Where(seat => seat.Kind == SeatKind.Human).Select(seat => (SeatId?)seat.Id).FirstOrDefault();
        _result.Present(
            shows ? EndDialogs.MatchOver(Opened.Loaded.Map, final, viewer) : null,
            shows ? MatchResults.Build(Opened.Loaded.Map, final, viewer, [.. Opened.Recording.Commanders.Select(StandingCommander.From)]) : null);
        _chrome.Minimap.Visible = !shows;
    }

    /// <summary>Draws the panel from the player's position.</summary>
    /// <remarks>
    /// <para>Purpose: Every name, tip and enabled state comes from the model.</para>
    /// <para>When to use: When the player announces a change.</para>
    /// <para>Expected outcome: The panel matches the position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowPanel() => _panel.Apply(_player.Position, _player.ThumbStep);

    /// <summary>Moves the player on.</summary>
    /// <remarks>
    /// <para>Purpose: Polls the worker, runs the animation and counts the hold.</para>
    /// <para>When to use: Called by the engine every frame.</para>
    /// <para>Expected outcome: The shown step follows the sequence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!_closed)
        {
            _player.Process(delta);
            PlaceCorner();
        }
    }

    /// <summary>Puts the corner box at its home, moved by the player's shift and kept inside the map's area.</summary>
    /// <remarks>
    /// <para>Purpose: The box holds the Close recording button and the panel. Its home is 12 px from the left and the bottom. The shift is clamped each frame with <see cref="PanelShift"/>, so a resize, the console unfolding or the slider's row opening cannot leave it outside.</para>
    /// <para>When to use: Every frame.</para>
    /// <para>Expected outcome: The box is inside the area between the top bar, the console and the window's edges.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void PlaceCorner()
    {
        Vector2 size = _corner.GetCombinedMinimumSize();
        Vector2 window = InterfaceRoot.Size;
        float homeX = Margin;
        float homeY = window.Y - Margin - size.Y;
        _shift = new Vector2((float)PanelShift.Clamp(_shift.X, homeX, size.X, 0.0, _chrome.ConsoleLeft()), (float)PanelShift.Clamp(_shift.Y, homeY, size.Y, TopBar.BarHeight, window.Y));
        _corner.Size = size;
        _corner.Position = new Vector2(homeX, homeY) + _shift;
        _result.Fit(window.Y);
        _result.Position = new Vector2(ReplayResultPanel.Margin, TopBar.BarHeight + ReplayResultPanel.Margin);
    }

    /// <summary>Adds the Close recording button at the map's bottom left.</summary>
    /// <remarks>
    /// <para>Purpose: A corner box with the replay panel below the button. <see cref="PlaceCorner"/> keeps it 12 px from the left and the bottom unless the player moved it.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: The box lets every click through except those on its button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AddCorner()
    {
        _corner = new VBoxContainer { Name = "ReplayCorner", MouseFilter = Control.MouseFilterEnum.Ignore };
        var close = new Button { Name = "CloseRecording", Text = "Close recording", FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        close.Pressed += () => LeaveRequested?.Invoke();
        _corner.AddChild(close);
        _panel = new ReplayPanel();
        _corner.AddChild(_panel);
        InterfaceRoot.AddChild(_corner);
        InterfaceRoot.AddChild(_result);
    }

    /// <summary>Leaves on P or Escape.</summary>
    /// <remarks>
    /// <para>Purpose: A popup, the Settings dialog or a text field takes Escape first, because they handle it before an unhandled key arrives here.</para>
    /// <para>When to use: Called by the engine for a key that nothing took.</para>
    /// <para>Expected outcome: <see cref="LeaveRequested"/> is raised for P or Escape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.P or Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            LeaveRequested?.Invoke();
        }
    }

    /// <summary>Frees the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the nodes and disposes the elevation pack once no worker uses it. Later results are dropped by the nodes that owned them.</para>
    /// <para>When to use: When the player leaves, and before the next recording or match opens.</para>
    /// <para>Expected outcome: The map, the interface and the button are gone, and the next recording may open at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        if (Tips is not null && IsInstanceValid(Tips) && ReferenceEquals(Tips.Hex, _tips))
        {
            Tips.Hex = null;
        }

        _tips = null;
        _player.Stop();
        _past?.Close();
        _chrome.QueueFree();
        _corner.QueueFree();
        _result.QueueFree();
        _map.QueueFree();
        MapLoader.DisposeWhenIdle(Opened.Loaded, null, _past?.Workers);
        QueueFree();
    }
}
