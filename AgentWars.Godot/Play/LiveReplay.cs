using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Godot.Replay;
using AgentWars.Host.Clients;
using AgentWars.Host.Replay;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What the replay over a played match needs from the match.</summary>
/// <remarks>
/// <para>Purpose: Names the parts once, so the replay node takes one argument.</para>
/// <para>When to use: Made by the played match when the replay is built.</para>
/// <para>Expected outcome: A plain record with every part set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record LiveReplayParts
{
    /// <summary>Gets the map on screen.</summary>
    public required MatchMap Map { get; init; }

    /// <summary>Gets the interface over the match.</summary>
    public required MatchChrome Chrome { get; init; }

    /// <summary>Gets the control that the replay panel is added to.</summary>
    public required Control InterfaceRoot { get; init; }

    /// <summary>Gets the match's session, which sends the replay requests.</summary>
    public required IMatchSession Session { get; init; }

    /// <summary>Gets the match's map.</summary>
    public required GameMap GameMap { get; init; }

    /// <summary>Gets the drawing of the live view and of the past frames.</summary>
    public required LiveView Live { get; init; }

    /// <summary>Gets the charts dialog, which redraws when a step shows.</summary>
    public required ChartsHost Charts { get; init; }

    /// <summary>Gets the facts that decide whether replay may start, the same as the game menu reads.</summary>
    public required Func<ReplayInput> Facts { get; init; }

    /// <summary>Gets the seat of the newest live view, or null for an observer.</summary>
    public required Func<SeatId?> Viewer { get; init; }

    /// <summary>Gets whether a screen over the match takes the keys, such as the new-game screen or a dialog.</summary>
    public required Func<bool> KeysBlocked { get; init; }

    /// <summary>Gets what hands a held update back to the screen's reader.</summary>
    public required Action<ClientUpdate> Release { get; init; }

    /// <summary>Gets the update toast and the message window of the steps.</summary>
    public required ReplayDialogs Dialogs { get; init; }

    /// <summary>Gets the access to the match file that this process holds, or null for a guest.</summary>
    public required Func<MatchFileAccess?> Files { get; init; }

    /// <summary>Gets whether the match has ended, so that the host serves no more requests.</summary>
    public required Func<bool> MatchOver { get; init; }

    /// <summary>Gets whether the result screen is open over the match.</summary>
    public required Func<bool> ResultOpen { get; init; }

    /// <summary>Gets what sets the result screen aside, with true, or shows it again, with false, without closing it.</summary>
    public required Action<bool> ResultAside { get; init; }

    /// <summary>Gets what the stage of past battles works with, once the interface is up.</summary>
    public required Func<PastBattleStageParts> Stage { get; init; }

    /// <summary>Gets the battle screen, which playback over a battle sets aside, or null while there is none.</summary>
    public required Func<BattlePause?> Battle { get; init; }
}

/// <summary>The playback of a running match's past turns and battle beats, over the live map.</summary>
/// <remarks>
/// <para>Purpose: Turns replay on and off with the P key and the game menu, asks the host for the list and the steps that this client's seat may see, and shows them with the replay panel, the player and the stage of past battles. While it is on the live match waits: queued views, battle offers, orders and the commanders' windows.</para>
/// <para>When to use: One for each played match, added to the chrome.</para>
/// <para>Expected outcome: Leaving shows the live match as it stood, then everything that waited goes on in its order.</para>
/// <para>Exceptions: None. A step or list that cannot be read toasts a sentence, and replay stays off or goes on at the step that showed.</para>
/// </remarks>
internal sealed partial class LiveReplay : Node
{
    /// <summary>How far replay has come.</summary>
    private enum Stage
    {
        /// <summary>No replay.</summary>
        Off,

        /// <summary>The list of steps was asked for.</summary>
        Opening,

        /// <summary>The first step is being read.</summary>
        Reading,

        /// <summary>The past scene that takes the live battle's place is loading.</summary>
        Covering,

        /// <summary>The panel is up.</summary>
        On,
    }

    /// <summary>The parts of the match.</summary>
    private readonly LiveReplayParts _parts;

    /// <summary>The selection from before the replay, which leaving puts back.</summary>
    private UnitSelection _savedSelection = UnitSelection.Empty;

    /// <summary>The updates that wait for the leave, in the order they came.</summary>
    private readonly List<ClientUpdate> _held = [];

    /// <summary>How far replay has come.</summary>
    private Stage _stage;

    /// <summary>The source of the frames.</summary>
    private IOpenedReplaySource? _source;

    /// <summary>The host's source, which takes the answers that come over the connection, or null when the file is read.</summary>
    private HostReplaySource? _host;

    /// <summary>Whether the result screen was open when replay started, and so is set aside on every step but the last.</summary>
    private bool _resultWasOpen;

    /// <summary>The wait for the list of steps.</summary>
    private Task<string?>? _opened;

    /// <summary>The wait for the step that playback opens on.</summary>
    private Task<ReplayFrame>? _first;

    /// <summary>Runs the steps.</summary>
    private ReplayPlayer? _player;

    /// <summary>The panel.</summary>
    private ReplayPanel? _panel;

    /// <summary>The box that holds the panel.</summary>
    private VBoxContainer? _corner;

    /// <summary>The turn of the step on screen.</summary>
    private int _turn;

    /// <summary>How playback opens over a live battle and goes back to it.</summary>
    private readonly ReplayOverBattle _over;

    /// <summary>The stage of past battles, made with the first playback and kept for the match.</summary>
    private PastBattleStage? _past;

    /// <summary>The world map's view from when playback was asked for.</summary>
    private (CameraState Camera, float Shifted) _openView;

    /// <summary>The place of the step that playback opens on.</summary>
    private int _openStep;

    /// <summary>Makes the replay of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the parts of the match.</para>
    /// <para>When to use: Once, when the match screen is built.</para>
    /// <para>Expected outcome: A replay that is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The parts of the match.</param>
    public LiveReplay(LiveReplayParts parts)
    {
        _parts = parts;
        _over = new ReplayOverBattle(parts.Map, () => _past ??= new PastBattleStage(_parts.Stage()), Begin, () => GiveUp(ReplayAvailability.StepFailed));
        Name = "LiveReplay";
    }

    /// <summary>Gets whether replay is on, from the moment it is asked for until it is left.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the live match back, and checks Playback in the menu.</para>
    /// <para>When to use: By the match screen each frame.</para>
    /// <para>Expected outcome: True while replay opens, shows or waits for a read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool On => _stage != Stage.Off;

    /// <summary>Gets the turn that replay shows, or null while it shows none.</summary>
    /// <remarks>
    /// <para>Purpose: The charts are cut at it.</para>
    /// <para>When to use: When a chart is built.</para>
    /// <para>Expected outcome: The turn of the step on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? ShownTurn => _stage == Stage.On ? _turn : null;

    /// <summary>Ends the stage of past battles and gives the loads that may still read the elevation pack.</summary>
    /// <remarks>
    /// <para>Purpose: The pack is disposed only after every worker is idle.</para>
    /// <para>When to use: When the match screen leaves.</para>
    /// <para>Expected outcome: No more work starts. A task that ends with the loads, or null when none runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task? CloseStage()
    {
        _past?.Close();
        return _past?.Workers;
    }

    /// <summary>Turns replay on, or off when it is on.</summary>
    /// <remarks>
    /// <para>Purpose: P and the menu's Playback do the same.</para>
    /// <para>When to use: On the key and on the menu entry.</para>
    /// <para>Expected outcome: A refusal shows its sentence and replay stays off. Otherwise the list of steps is asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Toggle()
    {
        if (On)
        {
            Leave();
        }
        else if (ReplayAvailability.Refusal(_parts.Facts()) is { } refusal)
        {
            _parts.Chrome.Toast(refusal);
        }
        else
        {
            Start();
        }
    }

    /// <summary>Holds a live update back while replay is on.</summary>
    /// <remarks>
    /// <para>Purpose: A battle offer or a battle that begins must not open over a past turn, so it waits in its order.</para>
    /// <para>When to use: For each battle update that the reader gets.</para>
    /// <para>Expected outcome: True when the update was kept, and it is handed back at the leave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Holds(ClientUpdate update)
    {
        if (!On)
        {
            return false;
        }

        _held.Add(update);
        return true;
    }

    /// <summary>Takes an update that may be the host's answer.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes the read that waits for it.</para>
    /// <para>When to use: For every replay answer that the reader gets.</para>
    /// <para>Expected outcome: The answer ends a wait, or is dropped when replay was left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update)
    {
        _host?.Take(update);
    }

    /// <summary>Leaves replay and shows the present.</summary>
    /// <remarks>
    /// <para>Purpose: P, Escape and the menu leave. A load that waits, a save or a new match leave first.</para>
    /// <para>When to use: Any time. Nothing happens while replay is off.</para>
    /// <para>Expected outcome: The live view is drawn again, and what waited goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Leave()
    {
        if (_stage == Stage.Off)
        {
            return;
        }

        bool shown = _stage == Stage.On;
        bool battleShown = _past?.Covers == true;
        Teardown();
        _stage = Stage.Off;
        if (shown)
        {
            _parts.Dialogs.Close();
            _parts.Live.Restore();
            _parts.Map.Input.Restore(_savedSelection);
            _savedSelection = UnitSelection.Empty;
        }

        // A camera that the player moved on a world step stays, except one that a past battle holds or that playback over a battle moved.
        if (battleShown || _over.Inside is not null)
        {
            _parts.Map.Viewpoint.Restore(_openView);
        }

        _over.Return();
        if (shown)
        {
            _parts.Chrome.Console.SetReplay(false);
            _parts.Chrome.SetPlayback(false, _parts.Live.Shown?.View.TurnNumber ?? _turn);
            _parts.Charts.MarkChanged();
        }

        ClientUpdate[] waiting = [.. _held];
        _held.Clear();
        foreach (ClientUpdate update in waiting)
        {
            _parts.Release(update);
        }
    }

    /// <summary>Moves the work on.</summary>
    /// <remarks>
    /// <para>Purpose: Polls the waits and runs the player, and closes a replay that the host served when the match ends under it.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Replay goes from asking to showing, or gives up with a sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_host is not null && _stage != Stage.Off && _parts.MatchOver())
        {
            // The host answers no more requests once the match is over or the connection closed, so a replay that it served would fail on every step, and a request still open would never be answered.
            _parts.Chrome.Toast(ReplayAvailability.EndedUnderReplay);
            Leave();
            return;
        }

        switch (_stage)
        {
            case Stage.Opening when _opened is { IsCompleted: true } opened:
                Opened(opened);
                break;
            case Stage.Reading when _first is { IsCompleted: true } first:
                Read(first);
                break;
            case Stage.Covering:
                _over.Advance(delta);
                break;
            case Stage.On:
                _player?.Process(delta);
                ReplayCorner.Place(_corner, _parts.InterfaceRoot, _parts.Chrome);
                break;
            default:
                break;
        }
    }

    /// <summary>Turns replay on with P and leaves it with P or Escape.</summary>
    /// <remarks>
    /// <para>Purpose: A popup, the Settings dialog or a text field takes the key first, because they handle it before an unhandled key arrives here.</para>
    /// <para>When to use: Called by the engine for a key that nothing took.</para>
    /// <para>Expected outcome: P toggles replay, and Escape leaves it. Nothing happens while another screen holds the keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false, MetaPressed: false } key || _parts.KeysBlocked())
        {
            return;
        }

        if (key.Keycode == Key.P || (key.Keycode == Key.Escape && On))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
    }

    /// <summary>Frees what replay holds when the match screen goes.</summary>
    /// <remarks>
    /// <para>Purpose: A read that waits must not outlive the screen.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The source is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _source?.Close();
        _past?.Close();
    }

    /// <summary>Asks for the list of steps.</summary>
    /// <remarks>
    /// <para>Purpose: The first step of turning replay on. The live match is held from here on.</para>
    /// <para>When to use: After the rules allowed the start.</para>
    /// <para>Expected outcome: The request is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Start()
    {
        if (_parts.MatchOver() && _parts.Files() is { } files)
        {
            _source = new FileReplaySource(files, _parts.GameMap);
        }
        else
        {
            _host = new HostReplaySource(_parts.Session, _parts.GameMap, _parts.Viewer);
            _source = _host;
        }

        _resultWasOpen = _parts.ResultOpen();
        _over.Inside = _parts.Facts().InBattle ? _parts.Battle() : null;
        _openView = _parts.Map.Viewpoint.Capture();
        _opened = _source.OpenAsync();
        _stage = Stage.Opening;
    }

    /// <summary>Handles the answer with the list of steps.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal, a failure or an empty list toasts its sentence and ends replay. Otherwise the step to open on is read.</para>
    /// <para>When to use: When the wait for the list has ended.</para>
    /// <para>Expected outcome: The step to open on is being read, or replay is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opened">The finished wait.</param>
    private void Opened(Task<string?> opened)
    {
        if (opened.IsFaulted || opened.IsCanceled)
        {
            GameLog.Info("The steps of the match could not be read ({0})", TaskFaults.NameOf(opened, "canceled"));
            GiveUp(ReplayAvailability.StepFailed);
        }
        else if (opened.Result is { } sentence)
        {
            GiveUp(sentence);
        }
        else if (_source!.Steps.IsEmpty)
        {
            GiveUp(ReplayAvailability.NoTurns);
        }
        else
        {
            var live = _over.Inside?.OnScreen;
            _openStep = OpeningStep.Of(_source.Steps, live?.Id, live?.Beat ?? 0, _parts.MatchOver());
            _first = _source.ReadAsync(_openStep, CancellationToken.None);
            _stage = Stage.Reading;
        }
    }

    /// <summary>Takes the first step's read.</summary>
    /// <remarks>
    /// <para>Purpose: A step that cannot be read ends playback before anything was changed.</para>
    /// <para>When to use: When the read has ended.</para>
    /// <para>Expected outcome: The step opens, or playback is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The finished read.</param>
    private void Read(Task<ReplayFrame> first)
    {
        if (first.IsFaulted || first.IsCanceled)
        {
            GameLog.Info("The first step could not be read ({0})", TaskFaults.NameOf(first, "canceled"));
            GiveUp(ReplayAvailability.StepFailed);
            return;
        }

        if (_over.Enter(first.Result))
        {
            _stage = Stage.Covering;
        }
    }

    /// <summary>Puts the panel up on the first step.</summary>
    /// <remarks>
    /// <para>Purpose: Clears the selection, hides the order lines, builds the player and shows the first frame.</para>
    /// <para>When to use: When the first step has been read and, over a battle, its scene is ready.</para>
    /// <para>Expected outcome: The panel and the past picture are on screen, and the live match is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The first step.</param>
    private void Begin(ReplayFrame frame)
    {
        _savedSelection = _parts.Map.Input.Selection;
        _parts.Map.Input.Clear();
        _parts.Live.HideOrders();
        _parts.Chrome.Console.SetReplay(true);
        _parts.Chrome.SetPlayback(true, frame.TurnNumber);
        _past ??= new PastBattleStage(_parts.Stage());
        _player = new ReplayPlayer(_source!, _openStep, _parts.Map, _parts.Chrome, Show, _past);
        _corner = new VBoxContainer { Name = "ReplayCorner", MouseFilter = Control.MouseFilterEnum.Ignore };
        _panel = new ReplayPanel { Follow = ReplayFollow.On };
        _corner.AddChild(_panel);
        _parts.InterfaceRoot.AddChild(_corner);
        ReplayPanelLinks.Connect(_panel, _player, delta => ReplayCorner.Shift += delta, on => ReplayFollow.On = on);
        _player.Changed += ShowPanel;
        _player.OwnEndReached += ended => _parts.Dialogs.StepWithOwnEnd(ended, ended.Board.IsObserving ? null : _parts.Viewer());
        _player.Follow = ReplayFollow.On;
        _stage = Stage.On;
        _player.ShowFirst(frame, null);
        ShowPanel();
    }

    /// <summary>Shows a frame's view in the interface.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the interface for the step, and tells the charts.</para>
    /// <para>When to use: When the player shows a step or starts the animation into it.</para>
    /// <para>Expected outcome: The top bar, the console and the charts name the frame's turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    private void Show(ReplayFrame frame)
    {
        _turn = frame.TurnNumber;
        if (_resultWasOpen && _source is { } source)
        {
            _parts.ResultAside(!ReplayPanelModel.ShowsResult(source.Steps.IndexOf(frame.Step), source.Steps.Length, true));
        }

        _parts.Live.ShowPast(frame);
        _parts.Charts.MarkChanged();
        // Every step, the first included, so that a popup of the step left behind does not stay up over it.
        SeatId? viewer = frame.Board.IsObserving ? null : _parts.Viewer();
        bool shown = frame.Step.IsBeat ? _parts.Dialogs.Step(frame, viewer) : _parts.Dialogs.Turn(frame, _parts.Viewer());
        if (shown)
        {
            _player?.PopupShown();
        }
    }

    /// <summary>Draws the panel from the player's position.</summary>
    /// <remarks>
    /// <para>Purpose: Every name, tip and enabled state comes from the model.</para>
    /// <para>When to use: When the player announces a change.</para>
    /// <para>Expected outcome: The panel matches the position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowPanel() => _panel?.Apply(_player!.Position, _player.ThumbStep);

    /// <summary>Ends a replay that did not get to show.</summary>
    /// <remarks>
    /// <para>Purpose: Toasts the sentence, frees the source and lets the live match go on.</para>
    /// <para>When to use: When the list or the first step could not be had.</para>
    /// <para>Expected outcome: Replay is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence for the player.</param>
    private void GiveUp(string sentence)
    {
        _parts.Chrome.Toast(sentence);
        Leave();
    }

    /// <summary>Stops the player and frees the panel and the source.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing of the replay stays on the map or in the tree.</para>
    /// <para>When to use: By <see cref="Leave"/>.</para>
    /// <para>Expected outcome: A read that ends later is never used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Teardown()
    {
        _player?.Stop();
        _player = null;
        // A scene that was still loading for the first step has no player to take it off.
        _past?.Leave(StageEntry.Cut);
        _panel = null;
        _corner?.QueueFree();
        _corner = null;
        _source?.Close();
        _source = null;
        _host = null;
        if (_resultWasOpen)
        {
            _parts.ResultAside(false);
            _resultWasOpen = false;
        }

        _opened = null;
        _first = null;
    }
}
