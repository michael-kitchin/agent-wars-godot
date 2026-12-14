using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Replay;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The client's game: the new-game screen, the loading screen and a match.</summary>
/// <remarks>
/// <para>Purpose: Switches between the three screens. It reads the installed maps on a worker, and on Start loads the map once, starts a <see cref="MatchSession"/> with that same map, and shows the map when the first view arrives. Every worker result is polled in <see cref="_Process"/>, and nothing posts to the main thread from a worker.</para>
/// <para>When to use: <see cref="Main"/> adds one when the launch options do not ask for the map proof.</para>
/// <para>Expected outcome: With <c>match=</c> the match starts at once, and otherwise the new-game screen opens.</para>
/// <para>Exceptions: None. A failure shows one sentence on the loading screen and is logged.</para>
/// </remarks>
public sealed partial class GameClient : Node
{
    /// <summary>What a finished start hands to the main thread.</summary>
    /// <param name="Loaded">The loaded map, which owns the open elevation pack.</param>
    /// <param name="Session">The running match.</param>
    private sealed record Started(LoadedMap Loaded, MatchSession Session);

    /// <summary>The launch options.</summary>
    private MapLaunchOptions _options = new();

    /// <summary>The gate for engine calls from workers.</summary>
    private readonly EngineGate _gate = new();

    /// <summary>The folder that holds the packs.</summary>
    private string _packs = string.Empty;

    /// <summary>The new-game screen.</summary>
    private LobbyScreen _lobby = null!;

    /// <summary>The root of the interface.</summary>
    private Control _lobbyRoot = null!;

    /// <summary>The loading screen.</summary>
    private LoadingScreen _loading = null!;

    /// <summary>The maps that are installed, once read.</summary>
    private ImmutableArray<MapSummary> _maps = [];

    /// <summary>The running read of the installed maps, or null.</summary>
    private Task<ImmutableArray<MapSummary>>? _reading;

    /// <summary>Opens, shows and closes recordings.</summary>
    private RecordingHost? _recordings;

    /// <summary>The model of the screen at the time of Start, kept for Cancel.</summary>
    private LobbyModel? _chosen;

    /// <summary>The running start of a match.</summary>
    private readonly BackgroundLoad<Started> _start = new(started =>
    {
        started.Session.Close();
        started.Loaded.Pack.Dispose();
    });

    /// <summary>The match on screen, or null.</summary>
    private MatchMap? _map;

    /// <summary>The map of the match on screen, which owns the open elevation pack.</summary>
    private LoadedMap? _loaded;

    /// <summary>The match on screen, or null.</summary>
    private MatchSession? _session;

    /// <summary>The interface over the match.</summary>
    private MatchChrome? _chrome;

    /// <summary>The input that turns double-clicks and buttons into orders.</summary>
    private OrderInput? _orders;

    /// <summary>The seats of the newest view that has arrived, whether or not it is shown yet.</summary>
    private ImmutableArray<SeatStatus> _queuedSeats = [];

    /// <summary>The queue that plays each turn on the map before its view shows.</summary>
    private PlaybackRunner? _runner;

    /// <summary>The player's saved display choices.</summary>
    private ClientSettings _settings = null!;

    /// <summary>The turn on which the camera was last framed on the units.</summary>
    private int _framedTurn;

    /// <summary>Whether the match has reached its end, after which its connection may close without an error.</summary>
    private bool _matchEnded;

    /// <summary>The first-view target of the <c>look</c> option.</summary>
    private HexCell? _look;

    /// <summary>Whether a launch option could not be carried out.</summary>
    private bool _failed;

    /// <summary>Tells whether the first view of the match is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for it.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: True once the map has drawn a board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _map?.IsDrawn == true || _recordings?.IsDrawn == true;

    /// <summary>Tells whether the match of the launch options could not be started.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot run must stop instead of waiting for a picture that never comes.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: False until a start fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFailed => _failed || _recordings?.HasFailed == true;

    /// <summary>Builds the screens and starts reading the installed maps.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the options, adds the themed interface, and starts the worker that lists the maps.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The new-game screen with a "looking for maps" line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _options = MapLaunchOptions.Parse(OS.GetCmdlineUserArgs());
        _settings = ClientSettings.Load();
        foreach (string problem in _options.Problems)
        {
            GameLog.Error(new ArgumentException(problem), "Launch option problem");
        }

        GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        var layer = new CanvasLayer { Name = "Interface" };
        var root = new Control { Name = "InterfaceRoot", Theme = ChromeTheme.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _lobby = new LobbyScreen { Name = "Lobby" };
        _lobby.StartRequested += Start;
        _loading = new LoadingScreen { Name = "Loading", Visible = false };
        _loading.Cancelled += Cancel;
        _lobbyRoot = root;
        _recordings = new RecordingHost { Name = "Recordings", InterfaceRoot = root, Lobby = _lobby, Loading = _loading, Gate = _gate, Settings = _settings };
        AddChild(_recordings);
        _recordings.Closed += ReturnToLobbyScreen;
        _lobby.RecordingChosen += path =>
        {
            if (_reading is not null)
            {
                _recordings.Wait(path);
            }
            else if (!_start.IsRunning)
            {
                _recordings.Open(path, RecordingSetupNow());
            }
        };
        root.AddChild(_lobby);
        root.AddChild(_loading);
        layer.AddChild(root);
        AddChild(layer);
        string[] starts = [ProjectSettings.GlobalizePath("res://"), System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? string.Empty];
        try
        {
            _packs = PackFolderLocator.Find(starts);
            string packs = _packs;
            _reading = Task.Run(() => InstalledMaps.Read(packs));
        }
        catch (DirectoryNotFoundException exception)
        {
            GameLog.Error(exception, "The map packs were not found");
            _lobby.Show([], _options.Sides, _options.Observe);
            _failed = true;
        }

        if (_options.Screenshot is string picture)
        {
            AddChild(new MapScreenshot { Path = picture, IsReady = () => IsDrawn || (_options.Match is null && _options.Recording is null && _lobby.Visible && _maps.Length > 0), HasFailed = () => HasFailed });
        }
    }

    /// <summary>Polls the workers and reads the match's updates.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes the map read and the start on the main thread, copies the step to the loading screen, and draws the newest view.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The screens follow the workers and the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_reading is { IsCompleted: true } read)
        {
            _reading = null;
            FinishReading(read);
        }

        if (_start.IsRunning)
        {
            _loading.SetStep(_start.Step);
            if (_start.Poll() is { } start)
            {
                FinishStart(start);
            }
        }


        if (_session is not null)
        {
            ReadUpdates();
            _runner?.Process(delta);
        }
    }

    /// <summary>Stops the work and frees the match when the node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the gate, cancels the start, closes the match without waiting for it, and frees the elevation pack.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Nothing blocks the main thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _gate.Close();
        _start.Cancel();
        LeaveMatch();
    }

    /// <summary>Shows the maps, or starts the match of the launch options.</summary>
    /// <remarks>
    /// <para>Purpose: With <c>match=</c>, checks the map and the number of sides against the summary and starts at once.</para>
    /// <para>When to use: When the worker's read has finished.</para>
    /// <para>Expected outcome: The new-game screen, or a started match, or a logged problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="read">The finished read.</param>
    private void FinishReading(Task<ImmutableArray<MapSummary>> read)
    {
        if (read.IsFaulted)
        {
            GameLog.Error(read.Exception?.GetBaseException() ?? new InvalidOperationException("The read failed"), "The installed maps could not be read");
            _lobby.Show([], _options.Sides, _options.Observe);
            _failed = true;
            return;
        }

        _maps = read.Result;
        _lobby.Show(_maps, _options.Sides, _options.Observe);
        if ((_recordings!.TakeWaiting() ?? _options.Recording) is string recording)
        {
            _recordings.Open(recording, RecordingSetupNow());
            return;
        }

        if (_options.Match is not string id)
        {
            return;
        }

        MapSummary? summary = _maps.FirstOrDefault(map => string.Equals(map.Id, id, StringComparison.Ordinal));
        if (summary is null)
        {
            Refuse($"The map '{id}' is not installed.");
            return;
        }

        if (_options.Sides > summary.MaxSides)
        {
            Refuse($"The map '{id}' takes at most {summary.MaxSides} sides, and sides={_options.Sides} was given.");
            return;
        }

        LobbyModel model = LobbyModel.Create(_maps, id);
        while (model.Rows.Length < _options.Sides)
        {
            model = model.AddSide();
        }

        Start(_options.Observe ? model.WithObserveOnly(true) : model);
    }

    /// <summary>Reports a launch option that cannot be carried out.</summary>
    /// <remarks>
    /// <para>Purpose: Logs it, shows it on the loading screen, and lets a waiting screenshot stop.</para>
    /// <para>When to use: When <c>match=</c> names an unknown map or too many sides.</para>
    /// <para>Expected outcome: One sentence on screen and one error in the log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    private void Refuse(string sentence)
    {
        GameLog.Error(new ArgumentException(sentence), "Launch option problem");
        _lobby.Visible = false;
        _loading.Visible = true;
        _loading.Begin("the match");
        _loading.Fail(sentence);
        _failed = true;
    }

    /// <summary>Starts the load and the match on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the map once with its terrain, then starts the host's match with the same map and takes the seat.</para>
    /// <para>When to use: When Start is pressed, or at once for <c>match=</c>.</para>
    /// <para>Expected outcome: The loading screen shows until <see cref="FinishStart"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The chosen map, sides and homes.</param>
    private void Start(LobbyModel model)
    {
        if (_start.IsRunning || model.Map is not MapSummary summary)
        {
            return;
        }

        _chosen = model;
        _lobby.Visible = false;
        _loading.Visible = true;
        _loading.Begin(summary.DisplayName);
        MapLaunchOptions options = _options with { MapId = summary.Id, Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) };
        string packs = _packs;
        var request = new LocalMatchRequest(model.ToSeatRequests(), _options.Seed ?? (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue), _options.Matches);
        bool observe = model.ObserveOnly;
        _look = _options.Look is string look ? HexCell.TryParse(look) : null;
        _start.Begin(
            "Reading the map data",
            async (token, step) =>
            {
                LoadedMap loaded = MapLoader.Load(packs, options, _gate, token, proof: false, step: step)
                    ?? throw new OperationCanceledException(token);
                try
                {
                    step("Starting the match");
                    MatchSession session = await MatchSession.StartAsync(request, loaded.Map, observe, token).ConfigureAwait(false);
                    return new Started(loaded, session);
                }
                catch
                {
                    loaded.Pack.Dispose();
                    throw;
                }
            });
    }

    /// <summary>Makes what the recording host needs from this client.</summary>
    /// <remarks>
    /// <para>Purpose: The pack folder, the options with the relief that applies, and the installed maps.</para>
    /// <para>When to use: When a recording opens.</para>
    /// <para>Expected outcome: A setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private RecordingSetup RecordingSetupNow() =>
        new(_packs, _options with { Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) }, _maps);

    /// <summary>Shows the new-game screen again after a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Close recording, P and Escape return with the choices kept.</para>
    /// <para>When to use: When the recording host raises <c>Closed</c>.</para>
    /// <para>Expected outcome: The new-game screen shows the model of the last start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ReturnToLobbyScreen()
    {
        _lobby.Visible = true;
        if (_chosen is not null)
        {
            _lobby.Use(_chosen);
        }
    }

    /// <summary>Goes back to the new-game screen with its choices kept.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel on the loading screen, and Back after an error.</para>
    /// <para>When to use: When the loading screen raises <c>Cancelled</c>.</para>
    /// <para>Expected outcome: The running start is cancelled and freed once it ends, and the screen shows the same model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Cancel()
    {
        _start.Cancel();
        _recordings?.Cancel();
        _loading.Visible = false;
        _lobby.Visible = true;
        if (_chosen is not null)
        {
            _lobby.Use(_chosen);
        }
    }

    /// <summary>Shows the match or the error when the start has finished.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the map on the main thread from the content that the worker made.</para>
    /// <para>When to use: From <see cref="_Process"/>.</para>
    /// <para>Expected outcome: The match's map is on screen and its first view is on its way, or the loading screen shows an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The finished start.</param>
    private void FinishStart(Task<Started> start)
    {
        if (start.IsCanceled)
        {
            return;
        }

        if (start.IsFaulted)
        {
            Exception error = start.Exception?.GetBaseException() ?? new InvalidOperationException("The start failed");
            GameLog.Error(error, "The match could not be started");
            _loading.Fail(error is OperationCanceledException ? "The start was cancelled." : "The match could not be started. The map's data may be missing or damaged.");
            _failed = true;
            return;
        }

        Started started = start.Result;
        _loaded = started.Loaded;
        _session = started.Session;
        _map = new MatchMap { Name = "Match" };
        AddChild(_map);
        _map.Build(started.Loaded.Content, _options.View, _options.Turn);
        _chrome = new MatchChrome { Name = "MatchChrome" };
        _chrome.ReadyChosen += OnReadyChosen;
        _lobbyRoot.AddChild(_chrome);
        _chrome.Attach(_map.Input);
        _chrome.EditChosen += (edit, turn) => _session?.Edit(turn, edit);
        _orders = new OrderInput(started.Loaded.Map, _map.Input, _map.Orders, (edit, turn) => _session?.Edit(turn, edit), _chrome.Toast, () => _chrome.StrikeTarget);
        _orders.DraftsChanged += () =>
        {
            _chrome.Drafts = _orders.Drafts;
            _chrome.RefreshPanel();
        };
        _chrome.OrderCancelled += (unit, isDraft) => _orders.Cancel(unit, isDraft);
        _chrome.ShowRelief(MapLoader.ParseRelief(_options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief)));
        _chrome.ReliefChosen += relief =>
        {
            _map.SetRelief(relief);
            if (!_options.ReliefGiven)
            {
                _settings.Save(relief);
            }
        };
        _map.ViewShift = () => (_chrome.Size.X - _chrome.ConsoleLeft()) / 2f;
        _chrome.Minimap.Attach(_map.Surface, _map.Footprint);
        _chrome.ScaleBar.Attach(() => _map.MetersPerPixel(_chrome.Size.Y), _chrome.ConsoleLeft);
        if (_options.Measure is string file)
        {
            _chrome.SetAutoAdvance(true);
            AddChild(new MapMeasurement { View = new MeasuredMatch(this, _map, started.Loaded.Map), Options = _options with { MapId = started.Loaded.Map.Profile.Id }, File = file });
        }

        _chrome.ViewAsChosen += seat => _session?.Observe(seat);
        _chrome.Ends.WatchRequested += () =>
        {
            _session?.Observe(null);
            _chrome.SetAutoAdvance(true);
        };
        _chrome.Ends.LeaveRequested += ReturnToLobby;
        _runner = new PlaybackRunner(_map, _chrome.Chips, ShowView, (playing, turn) => _chrome.SetPlayback(playing, turn));
        _loading.Visible = false;
        GameLog.Info("Match on {0} started", started.Loaded.Map.Profile.Id);
    }

    /// <summary>Queues every view and finished match that waits.</summary>
    /// <remarks>
    /// <para>Purpose: Takes every update that waits and builds a board for each view, in order. The playback runner shows them.</para>
    /// <para>When to use: From <see cref="_Process"/> while a match is on screen.</para>
    /// <para>Expected outcome: Each view is queued behind the ones before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ReadUpdates()
    {
        while (_session!.TryRead(out ClientUpdate? update))
        {
            switch (update)
            {
                case ViewArrived arrived:
                    _queuedSeats = arrived.Seats;
                    _runner!.Enqueue(new PlaybackRunner.PendingView(MapBoard.Create(_loaded!.Map, arrived.View, arrived.Viewer, arrived.IsObserving), arrived.View, arrived.Seats, arrived.Viewer, arrived.Playback));
                    break;
                case MatchFinished finished:
                    _matchEnded = true;
                    _runner!.Enqueue(new PlaybackRunner.PendingView(MapBoard.Create(_loaded!.Map, finished.View, finished.Viewer, finished.IsObserving), finished.View, _queuedSeats, finished.Viewer, finished.Playback));
                    break;
                case RequestRefused refused:
                    GameLog.Info("A request was refused: {0}", refused.Detail);
                    _chrome?.Toast(refused.Detail);
                    break;
                case ConnectionClosed:
                    GameLog.Info("The match connection closed");
                    if (!_matchEnded)
                    {
                        _chrome?.Ends.ShowStopped();
                    }

                    break;
                default:
                    break;
            }
        }
    }

    /// <summary>Shows a view for good, after its playback.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the board, hands the view to the order input and updates the chrome. When the player has just been knocked out, it also asks to watch every side, so the map behind the dialog is not blank.</para>
    /// <para>When to use: By the playback runner, when a view's turn is over or has nothing to show.</para>
    /// <para>Expected outcome: The map and chrome show the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view to show.</param>
    private void ShowView(PlaybackRunner.PendingView view)
    {
        SeatId? player = view.Board.IsObserving ? null : view.Viewer;
        _map!.Show(view.Board, _look);
        _orders?.SetView(view.View, view.Board, player);
        _chrome?.Update(_loaded!.Map, view.View, view.Board, view.Seats, view.Viewer);
        var gate = new AutoFrameGate(view.Board.IsObserving, _chrome?.AutoAdvanceTicked == true, view.View.Phase, false, view.View.TurnNumber, _framedTurn);
        if (MapFraming.ShouldAutoFrame(gate))
        {
            _framedTurn = view.View.TurnNumber;
            _map.FrameUnits(view.Board);
        }

        if (_chrome?.Ends.Show(_loaded!.Map, view.View, player) == true && EndDialogs.ShowsEverySide(view.View, player))
        {
            _session?.Observe(null);
        }
    }

    /// <summary>Ends the match and returns to the new-game screen.</summary>
    /// <remarks>
    /// <para>Purpose: Leave of the knocked-out dialog and New game of the match-over dialog free the match, its map and its interface, and show the screen with its choices kept.</para>
    /// <para>When to use: When one of those buttons is pressed.</para>
    /// <para>Expected outcome: The terrain, the interface and the match are freed, and the new-game screen shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ReturnToLobby()
    {
        _runner = null;
        _orders = null;
        _queuedSeats = [];
        _framedTurn = 0;
        _matchEnded = false;
        _chrome?.QueueFree();
        _chrome = null;
        _map?.QueueFree();
        _map = null;
        LeaveMatch();
        _lobby.Visible = true;
        if (_chosen is not null)
        {
            _lobby.Use(_chosen);
        }
    }

    /// <summary>Sends what the Ready button asks for.</summary>
    /// <remarks>
    /// <para>Purpose: Ready sends the drafts, Un-ready takes it back, and an observer's Next turn is a Ready too.</para>
    /// <para>When to use: When the button is clicked.</para>
    /// <para>Expected outcome: The request is on its way. The host answers with a view or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">What the click means.</param>
    /// <param name="turn">The turn that the view shows.</param>
    private void OnReadyChosen(ReadyPress press, int turn)
    {
        switch (press)
        {
            case ReadyPress.SendReady or ReadyPress.NextTurn:
                _session?.Ready(turn, (_orders?.Drafts ?? OrderDrafts.Empty).ToOrderSet());
                break;
            case ReadyPress.TakeBack:
                _session?.Unready(turn);
                break;
            default:
                break;
        }
    }

    /// <summary>Closes the match and frees the map's pack.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a match or closing the window must not freeze the window.</para>
    /// <para>When to use: On exit, and on every way back to the new-game screen.</para>
    /// <para>Expected outcome: The match closes on the thread pool and the pack is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void LeaveMatch()
    {
        _session?.Close();
        _session = null;
        _loaded?.Pack.Dispose();
        _loaded = null;
    }
}
