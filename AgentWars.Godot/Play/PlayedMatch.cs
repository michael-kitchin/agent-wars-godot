using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Relations;
using AgentWars.Presentation.Settings;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>One running match on screen: its map, interface, input and session.</summary>
/// <remarks>
/// <para>Purpose: Owns everything that lives from a match's first view to its end, so the client's root only switches screens. It reads the session's updates each frame, queues the views behind the playback runner and frees the map, the interface and the session when it leaves the tree.</para>
/// <para>When to use: <see cref="GameClient"/> adds one when a start has finished.</para>
/// <para>Expected outcome: The match's map and chrome are on screen after <see cref="_Ready"/>, and <see cref="LeaveChosen"/> is raised when the player leaves the match for the new-game screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class PlayedMatch : Node
{
    /// <summary>The map and session that the start made.</summary>
    public required Started Start { get; init; }

    /// <summary>The launch options.</summary>
    public required MapLaunchOptions Options { get; init; }

    /// <summary>The relief that applies, after the options and the saved choice.</summary>
    public required string Relief { get; init; }

    /// <summary>The player's saved display choices.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The control that the interface is added to.</summary>
    public required Control InterfaceRoot { get; init; }

    /// <summary>The first-view target of the <c>look</c> option.</summary>
    public HexCell? Look { get; init; }

    /// <summary>The client's keys and model list, which a commander's popover uses.</summary>
    public CommanderDesk? Desk { get; init; }

    /// <summary>What each AI seat started with, from the new-game screen.</summary>
    public System.Collections.Immutable.ImmutableArray<CommanderSeed> CommanderSeeds { get; init; }

    /// <summary>Remembers the commanders for the next game after a change during the match.</summary>
    public Action<AgentWars.Presentation.Commanders.LastGameCommanders, AgentWars.Core.ModelCalls.ApiKey?>? RememberCommanders { get; init; }

    /// <summary>The layer that shows tips, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The match gives it the hex tooltip's source.</para>
    /// <para>When to use: Set by the client when it opens the match.</para>
    /// <para>Expected outcome: The match sets and clears the layer's hex source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal TooltipLayer? Tips { get; init; }

    /// <summary>Raised when the player chooses to leave the match.</summary>
    public event Action? LeaveChosen;

    /// <summary>Raised when New game is chosen in the game menu.</summary>
    /// <remarks>
    /// <para>Purpose: The client opens the new-game screen over this match, which goes on.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised on the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? NewGameRequested;

    /// <summary>Raised once, when the last view of a finished match has been shown.</summary>
    /// <remarks>
    /// <para>Purpose: The client opens the new-game screen over the finished match with this result.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised with the heading, the date line and the result line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<MatchResultText>? ResultReady;

    /// <summary>Tells whether the new-game screen is open over this match.</summary>
    /// <remarks>
    /// <para>Purpose: The game menu disables New game while the screen is open.</para>
    /// <para>When to use: Set by the client when the match is made.</para>
    /// <para>Expected outcome: False until set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool> NewGameIsOpen { get; init; } = () => false;

    /// <summary>Whether the match still runs and has no result.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving, quitting and starting another match ask a question only while the match runs.</para>
    /// <para>When to use: By the client and the game menu.</para>
    /// <para>Expected outcome: False once the match has ended or its result shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRunning => !_matchEnded && !_resultShown;

    /// <summary>The match's map on screen.</summary>
    private MatchMap? _map;

    /// <summary>The interface over the match.</summary>
    private MatchChrome? _chrome;

    /// <summary>The reports of the running match, or none.</summary>
    private MatchReports? _reports;

    /// <summary>Keeps the Commanders tab and the status line in step with the host.</summary>
    private MatchCommanders? _commanders;

    /// <summary>Keeps what the commanders say and shows it in the message window.</summary>
    /// <remarks>
    /// <para>Purpose: Words arrive apart from the views and open a window of their own.</para>
    /// <para>When to use: Read by <see cref="ReadUpdates"/> and each frame.</para>
    /// <para>Expected outcome: Null before the interface is built and after it is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchMessages? _messages;

    /// <summary>The chat panel of this match.</summary>
    /// <remarks>
    /// <para>Purpose: Players write to other sides from it.</para>
    /// <para>When to use: Read by <see cref="ReadUpdates"/>, <see cref="ShowView"/> and each frame.</para>
    /// <para>Expected outcome: Null until the match screen is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchChat? _chat;

    /// <summary>The Build tab's host.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the seat's build queues and carries out presses on them.</para>
    /// <para>When to use: Read by <see cref="ShowView"/> and each frame.</para>
    /// <para>Expected outcome: Null until the match screen is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BuildTabHost? _buildTab;

    /// <summary>The Forces tab's host, which also takes the N key.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the seat's units and picks the next idle unit.</para>
    /// <para>When to use: Read by <see cref="ShowView"/>.</para>
    /// <para>Expected outcome: Null until the match screen is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ForcesTabHost? _forcesTab;

    /// <summary>The data that the charts dialog draws.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the statistics, relations, seats, viewer and turn apart from the rest of the match.</para>
    /// <para>When to use: Updates and shown views go to it, and the charts dialog reads its snapshot.</para>
    /// <para>Expected outcome: Empty until the host sends the first part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchCharts _chartData = new();

    /// <summary>The agreements, stances and postures of the AI commanders, as the host has sent them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the charts find the data in the client.</para>
    /// <para>When to use: When a chart is built.</para>
    /// <para>Expected outcome: The records so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RelationsRecord Relations => _chartData.Relations;

    /// <summary>Opens the charts and keeps them current.</summary>
    private ChartsHost? _charts;

    /// <summary>The input that turns double-clicks and buttons into orders.</summary>
    private OrderInput? _orders;

    /// <summary>Decides when a hex may speak, and what it says.</summary>
    private HexTips? _tips;

    /// <summary>The queue that plays each turn on the map before its view shows.</summary>
    private PlaybackRunner? _runner;

    /// <summary>The match's session, or null once closed.</summary>
    private MatchSession? _session;

    /// <summary>The battles that the match tells this client about.</summary>
    private BattleHost? _battles;

    /// <summary>The match's battle state apart from the battle host: the theater and the newest battle view.</summary>
    private MatchBattles? _matchBattles;

    /// <summary>The seats of the newest view that has arrived, whether or not it is shown yet.</summary>
    private ImmutableArray<SeatStatus> _queuedSeats = [];

    /// <summary>The turn on which the camera was last framed on the units.</summary>
    private int _framedTurn;

    /// <summary>Whether the match has reached its end, after which its connection may close without an error.</summary>
    private bool _matchEnded;

    /// <summary>Whether the connection to the host closed.</summary>
    private bool _connectionClosed;

    /// <summary>Whether the result of the match has been shown.</summary>
    private bool _resultShown;

    /// <summary>Applies a changed choice to the camera.</summary>
    private Action<ClientPreferences>? _applyPreferences;

    /// <summary>Whether the pack and session are already released.</summary>
    private bool _closed;

    /// <summary>Tells whether the first view of the match is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for it.</para>
    /// <para>When to use: By <see cref="GameClient.IsDrawn"/>.</para>
    /// <para>Expected outcome: True once the map has drawn a board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _map?.IsDrawn == true && (_battles?.PictureReady ?? true);

    /// <summary>Whether a wait for a battle's picture has run out.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot of a battle fails when turn 40 comes without one.</para>
    /// <para>When to use: By <see cref="GameClient.HasFailed"/>.</para>
    /// <para>Expected outcome: False unless the launch options wait for a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFailed => _battles?.PictureFailed == true;

    /// <summary>The map on screen, for the measurement.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MeasuredMatch"/> moves its camera.</para>
    /// <para>When to use: After <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: The match's map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchMap Map => _map!;

    /// <summary>Builds the map, the interface and the playback queue.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the map on the main thread from the content that the worker made, and wires the chrome to the session.</para>
    /// <para>When to use: Called by the engine when the node enters the tree.</para>
    /// <para>Expected outcome: The match's map is on screen and its first view is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _session = Start.Session;
        _map = new MatchMap { Name = "Match" };
        AddChild(_map);
        _map.Build(Start.Loaded.Content, Options.View, Options.Turn);
        _map.WarmUp(Start.Loaded.Map.Profile.MaxSides);
        _chrome = new MatchChrome { Name = "MatchChrome", Preferences = Settings };
        _chrome.ReadyChosen += OnReadyChosen;
        InterfaceRoot.AddChild(_chrome);
        _reports = new MatchReports(_chrome);
        MatchCommanderSettings? settings = null;
        if (Desk is not null)
        {
            var popover = new AgentWars.Godot.Chrome.CommanderPopover();
            _chrome.AddChild(popover);
            settings = new MatchCommanderSettings(_session, Desk, popover, (last, key) => RememberCommanders?.Invoke(last, key));
        }

        _commanders = new MatchCommanders(_session, _chrome.Console, settings);
        settings?.Seed(CommanderSeeds);
        _reports.Toasted += _commanders.NoteToast;
        _matchBattles = new MatchBattles(_map.Input);
        _matchBattles.UseOffer(Settings, _session);
        _messages = new MatchMessages(_chrome, _commanders, _reports, () => _matchBattles.Newest);
        _chat = new MatchChat(_chrome, _session, () => _chrome.Ends.IsOpen || _resultShown);
        _charts = new ChartsHost(InterfaceRoot, _chartData.Now, () => _chrome.Ends.IsOpen || _chrome.Options.Dialog.Visible, () => _chartData.Viewer);
        _chrome.AddChild(_charts);
        _map.Rig.KeysBlocked = () => _charts.IsOpen;
        _chrome.AddChild(new GameMenuHost(_chrome, () => IsRunning, () => LeaveChosen?.Invoke(), () => ProgramExit.Quit(this), (() => NewGameRequested?.Invoke(), () => NewGameIsOpen()), _charts) { Offer = _matchBattles.Offer });
        _forcesTab = new ForcesTabHost(_chrome, _map, () => _chrome.Ends.IsOpen || _chrome.Options.Dialog.Visible || _charts.IsOpen || _charts.MenuOpen?.Invoke() == true || _charts.ConfirmOpen?.Invoke() == true);
        _chrome.AddChild(_forcesTab);
        _chrome.Attach(_map.Input, _matchBattles.Theater);
        _chrome.Builds.Attach(_map.ScreenOf, () => (_map.Rig.Pose.Distance, _map.Rig.OpeningDistance));
        _buildTab = new BuildTabHost(_chrome, _map, (edit, turn) => _session?.Edit(turn, edit));
        _tips = new HexTips(() => _battles?.Active == true ? null : _map.Input.PointerHex, () => new OrderAiming(_map.Input.Selection.Units, _map.Input.Aim, _chrome.StrikeTarget), () => (_chrome.PopupOpen, _chrome.Playing), () => _map.Input.LoneCoin);
        if (Tips is not null)
        {
            Tips.Hex = _tips;
        }

        _matchBattles.Theater.UseTips(Tips, _tips);
        _matchBattles.UseReady(new AutomaticReadySources(() => _matchEnded || _connectionClosed, () => _battles?.Active == true || _runner?.Busy == true, () => _chrome.ReadyDriver.State, () => _session!.CommandersWait, turn => OnReadyChosen(ReadyPress.SendReady, turn), _chrome.Toast) { OfferOpen = () => _chrome.Ends.BattleList.Waiting });
        _session.Acted += _matchBattles.TakeOver;

        _chrome.EditChosen += (edit, turn) => _session?.Edit(turn, edit);
        _orders = new OrderInput(Start.Loaded.Map, _map.Input, _map.Orders, (edit, turn) => _session?.Edit(turn, edit), _chrome.Toast, () => _chrome.StrikeTarget);
        _orders.Gestured += _matchBattles.TakeOver;
        _orders.DraftsChanged += () =>
        {
            _chrome.Drafts = _orders.Drafts;
            _chrome.RefreshPanel();
        };
        _chrome.OrderCancelled += (unit, isDraft) =>
        {
            if (_matchBattles.Theater.InBattle)
            {
                _matchBattles.Theater.CancelOrder(unit);
            }
            else
            {
                _orders.Cancel(unit, isDraft);
            }
        };
        _chrome.Options.Send = (draft, rules, talk) => _session?.ChangeOptions(draft, rules, talk);
        _chrome.Options.Planning = () => _session?.PlanningOn == true;
        _chrome.ShowRelief(MapLoader.ParseRelief(Relief));
        _chrome.Options.Dialog.ReliefChosen += relief =>
        {
            _map.SetRelief(relief);
            if (!Options.ReliefGiven)
            {
                Settings.Save(relief);
            }
        };
        PreferenceEffects.Apply(_map.Rig, Settings.Current);
        _applyPreferences = preferences => PreferenceEffects.Apply(_map.Rig, preferences);
        Settings.Changed += _applyPreferences;
        _map.ViewShift = () => (_chrome.Size.X - _chrome.ConsoleLeft()) / 2f;
        _chrome.Minimap.Attach(_map.Surface, _map.Footprint);
        _map.Inspection.Modes = Settings.MapModes;
        _chrome.ScaleBar.Attach(() => _map.MetersPerPixel(_chrome.Size.Y), _chrome.ConsoleLeft);
        _chrome.ViewAsChosen += seat => _session?.Observe(seat);
        _chrome.Ends.WatchRequested += () =>
        {
            _session?.Observe(null);
            _chrome.SetAutoAdvance(true);
        };
        _chrome.Ends.LeaveRequested += () => LeaveChosen?.Invoke();
        _runner = new PlaybackRunner(_map, _chrome.Chips, ShowView, (playing, turn) => _chrome.SetPlayback(playing, turn));
        _battles = new BattleHost(new BattleHostParts { Parent = this, World = _map, Chrome = _chrome, Session = _session, Loaded = Start.Loaded, Gate = Start.Gate, Settings = Settings, Options = Options, WorldBusy = () => _runner?.Busy == true, Cards = () => _commanders?.Cards ?? [], Reports = () => _reports, Release = view => _runner?.Enqueue(view), Theater = _matchBattles.Theater, PartyBattleClosed = _matchBattles.ArmReady, OfferOn = () => Options.Measure is null && _matchBattles.Offer?.On != false, MatchOver = () => _matchEnded || _connectionClosed });
        GameLog.Info("Match on {0} started", Start.Loaded.Map.Profile.Id);
    }

    /// <summary>Turns on the automatic next turn, for the measurement.</summary>
    /// <remarks>
    /// <para>Purpose: A measured match advances by itself.</para>
    /// <para>When to use: When <c>measure=</c> is given.</para>
    /// <para>Expected outcome: The tick box is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void AutoAdvance() => _chrome?.SetAutoAdvance(true);

    /// <summary>Reads the match's updates and plays the queue.</summary>
    /// <remarks>
    /// <para>Purpose: Takes every update that waits, and advances the playback.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The screen follows the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_session is null)
        {
            return;
        }

        ReadUpdates();
        _runner?.Process(delta);
        _battles?.Process(delta);
        _matchBattles?.Process();
        _commanders?.Process(delta);
        _messages?.Process(delta, _runner?.Busy == true || _battles?.Busy == true);
        _chat?.Process(_runner?.Busy == true || _battles?.Busy == true);
        _buildTab?.Process();
        if (_chrome is not null)
        {
            _chrome.Markers.Lowered = _map!.Inspection.Layers.Held;
            _chrome.Console.AutoAdvanceHeld = _session.CommandersWait;
            _map!.Inspection.CoverLabels(_chrome.Builds.Covered);
        }
    }

    /// <summary>Frees the interface, closes the session and frees the pack.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a match or closing the window must not freeze the window. Closing twice does nothing.</para>
    /// <para>When to use: Called by the engine when the node leaves the tree.</para>
    /// <para>Expected outcome: The session closes on the thread pool and the pack is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        if (_applyPreferences is not null)
        {
            Settings.Changed -= _applyPreferences;
        }

        _runner = null;
        _battles?.Dispose();
        _matchBattles?.Dispose();
        _matchBattles = null;
        _orders = null;
        if (Tips is not null && IsInstanceValid(Tips) && ReferenceEquals(Tips.Hex, _tips))
        {
            Tips.Hex = null;
        }

        _tips = null;
        if (_chrome is not null && IsInstanceValid(_chrome))
        {
            _chrome.QueueFree();
        }

        _chrome = null;
        _reports = null;
        _commanders = null;
        _messages?.Dispose();
        _messages = null;
        _chat?.Dispose();
        _chat = null;
        _buildTab = null;
        _forcesTab = null;
        _charts = null;
        _session?.Close();
        _session = null;
        if (_battles?.Workers is { } workers)
        {
            MapLoader.DisposeWhenIdle(Start.Loaded, null, workers);
        }
        else
        {
            Start.Loaded.Pack.Dispose();
        }

        _battles = null;
    }

    /// <summary>Queues every view and finished match that waits.</summary>
    /// <remarks>
    /// <para>Purpose: Takes every update that waits and builds a board for each view, in order. The playback runner shows them.</para>
    /// <para>When to use: From <see cref="_Process"/>.</para>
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
                    _messages?.EndHistory();
                    _matchBattles?.NoteArrived(arrived.View.TurnNumber);
                    _battles?.Note(arrived.View, arrived.Seats, arrived.Viewer, arrived.IsObserving, arrived.Births);
                    _battles!.Queue(new PlaybackRunner.PendingView(MapBoard.Create(Start.Loaded.Map, arrived.View, arrived.Viewer, arrived.IsObserving, HiredOf(arrived.Births)), arrived.View, arrived.Seats, arrived.Viewer, arrived.Playback) { Reports = arrived.Reports, Births = arrived.Births, CanChangeOptions = arrived.CanChangeOptions, Sights = arrived.Sights });
                    break;
                case MatchFinished finished:
                    _matchEnded = true;
                    _battles?.Note(finished.View, default, finished.Viewer, finished.IsObserving, finished.Births);
                    _battles!.Queue(new PlaybackRunner.PendingView(MapBoard.Create(Start.Loaded.Map, finished.View, finished.Viewer, finished.IsObserving, HiredOf(finished.Births)), finished.View, _queuedSeats, finished.Viewer, finished.Playback) { Reports = finished.Reports, Births = finished.Births, Sights = finished.Sights });
                    break;
                case RelationsArrived or StatisticsArrived:
                    _chartData.Take(update);
                    _charts?.MarkChanged();
                    break;
                case BattleOffered or BattleArrived:
                    _messages?.EndHistory();
                    _matchBattles?.Take(update);
                    _battles?.Take(update);
                    break;
                case RequestRefused refused:
                    GameLog.Info("A request was refused: {0}", refused.Detail);
                    if (_battles?.Refused(refused) != true && _chrome?.Options.Refused(refused.Detail) != true)
                    {
                        _chrome?.Toast(refused.Detail);
                    }

                    break;
                case ConnectionClosed:
                    GameLog.Info("The match connection closed");
                    _connectionClosed = true;
                    if (!_matchEnded)
                    {
                        _chrome?.Ends.ShowStopped();
                    }

                    break;
                default:
                    _messages?.Take(update);
                    _chat?.Take(update);
                    break;
            }
        }
    }

    /// <summary>Names the units that the host says are hired.</summary>
    /// <remarks>
    /// <para>Purpose: The Forces readout leaves other sides' mercenaries out of a side's count, as Electron does.</para>
    /// <para>When to use: When a view is queued.</para>
    /// <para>Expected outcome: The hired units' numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="births">The host's birth records.</param>
    private static HashSet<AgentWars.Core.Units.UnitId> HiredOf(System.Collections.Immutable.ImmutableArray<AgentWars.Core.Views.UnitBirth> births) =>
        births.IsDefaultOrEmpty ? [] : [.. births.Where(birth => birth.IsMercenary).Select(birth => birth.Unit)];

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
        _map!.Show(view.Board, Look);
        _map.Inspection.SetView(Start.Loaded.Map, view.View, player);
        _orders?.SetView(view.View, view.Board, player);
        _tips?.SetView(Start.Loaded.Map, view.View, player, view.Births);
        _matchBattles?.NoteShown(view.View, view.Viewer, view.Board.IsObserving);
        if (_chrome is not null)
        {
            _chrome.Options.CanChange = view.CanChangeOptions;
        }

        _chrome?.Update(Start.Loaded.Map, view.View, view.Board, view.Seats, view.Viewer, view.Births);
        _reports?.NoteBirths(view.Births);
        if (_battles?.HoldReport(view) != true)
        {
            _reports?.OnView(Start.Loaded.Map, view.View, player, view.Playback, view.Reports);
        }

        _commanders?.OnView(Start.Loaded.Map, view.View, view.Board.IsObserving);
        _messages?.OnView(Start.Loaded.Map, view.View, player);
        _chat?.OnView(Start.Loaded.Map, view.View, player, view.Seats);
        _buildTab?.OnView(Start.Loaded.Map, view.View, player);
        _forcesTab?.OnView(Start.Loaded.Map, view.View, player);
        _chrome?.ViewShown(view.View.Result is not null);
        _chartData.OnView(Start.Loaded.Map, view.View, player);
        _charts?.MarkChanged();
        _resultShown = view.View.Result is not null;
        var gate = new AutoFrameGate(view.Board.IsObserving, _chrome?.AutoAdvanceTicked == true, view.View.Phase, false, view.View.TurnNumber, _framedTurn);
        if (MapFraming.ShouldAutoFrame(gate))
        {
            _framedTurn = view.View.TurnNumber;
            _map.FrameUnits(view.Board);
        }

        if (_chrome?.Ends.Show(Start.Loaded.Map, view.View, player) == true)
        {
            if (view.View.Result is not null)
            {
                ResultReady?.Invoke(MatchResults.Build(Start.Loaded.Map, view.View, player, _commanders?.Standings() ?? []));
            }

            if (EndDialogs.ShowsEverySide(view.View, player))
            {
                _session?.Observe(null);
            }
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
}
