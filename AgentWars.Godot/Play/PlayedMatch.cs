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

    /// <summary>What the computer that hosts needs for the Players tab, or null on a guest's and in solo play.</summary>
    /// <remarks>
    /// <para>Purpose: The door's launch limit and the stand-in that only the host's computer knows.</para>
    /// <para>When to use: Set by the launch code for a hosted match.</para>
    /// <para>Expected outcome: Read when the Players tab is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkPlay? Network { get; init; }

    /// <summary>Raised when New game is chosen in the game menu.</summary>
    /// <remarks>
    /// <para>Purpose: The client opens the new-game screen over this match, which goes on.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised on the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? NewGameRequested;

    /// <summary>Gets the links to the client's file flows, or null when the match has none.</summary>
    /// <remarks>
    /// <para>Purpose: Load game… and the "Loaded" toast.</para>
    /// <para>When to use: Set by the client.</para>
    /// <para>Expected outcome: Without it, Load game… does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchFileLinks? FileLinks { get; init; }

    /// <summary>Sets the result screen aside, with true, or shows it again, with false, without closing it.</summary>
    /// <remarks>
    /// <para>Purpose: Over a finished match the replay shows the result screen only on its last step.</para>
    /// <para>When to use: Set by the client when it opens the match.</para>
    /// <para>Expected outcome: Without it, the result screen stays where it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Action<bool>? ResultAside { get; init; }

    /// <summary>Raised once, when the last view of a finished match has been shown.</summary>
    /// <remarks>
    /// <para>Purpose: The client opens the new-game screen over the finished match with this result.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised with the heading, the date line and the result line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<MatchResultText>? ResultReady;

    /// <summary>Raised when the connection goes on in another match after this one, in its lobby or already running.</summary>
    /// <remarks>
    /// <para>Purpose: The client frees this screen and gives the same session to the lobby flow, which reads the update first.</para>
    /// <para>When to use: Subscribe once, when the match is built.</para>
    /// <para>Expected outcome: Raised once with the first update of the other match, from <c>_Process</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ClientUpdate>? HandedBack;

    /// <summary>Whether the connection to the host has ended for good.</summary>
    /// <remarks>
    /// <para>Purpose: The strip below the result of a network match asks whether anything is left to wait for.</para>
    /// <para>When to use: Each frame while the result shows.</para>
    /// <para>Expected outcome: True after the host's goodbye or a lost connection that will not mend.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ConnectionEnded => _reader?.ConnectionEnded == true;

    /// <summary>Why the connection ended for good, or null while it has not.</summary>
    public AgentWars.Presentation.Players.ConnectionEndCause? EndCause => _reader?.EndCause;

    /// <summary>Gives up the session without closing it, so the lobby can go on with it.</summary>
    /// <remarks>
    /// <para>Purpose: Freeing this screen closes its session, and the next lobby needs the same connection.</para>
    /// <para>When to use: Just before freeing the screen, when <see cref="HandedBack"/> was raised.</para>
    /// <para>Expected outcome: The session of a network match, which this screen no longer reads or closes, or null for any other match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatRequestSession? TakeSession()
    {
        var session = _session as SeatRequestSession;
        if (session is not null)
        {
            _session = null;
        }

        return session;
    }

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
    public bool IsRunning => _reader?.MatchEnded != true && !_resultShown;

    /// <summary>Whether the replay of a past turn is on over the match.</summary>
    /// <remarks>
    /// <para>Purpose: The strip under a network match's result steps aside while a past turn shows and the result screen is set aside.</para>
    /// <para>When to use: By the client's result flow, each frame.</para>
    /// <para>Expected outcome: True from the moment replay is asked for until it is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReplayOn => _replay?.On == true;

    /// <summary>The match's map on screen.</summary>
    private MatchMap? _map;

    /// <summary>The interface over the match.</summary>
    private MatchChrome? _chrome;

    /// <summary>The reports of the running match, or none.</summary>
    private MatchReports? _reports;

    /// <summary>Keeps the Commanders tab and the status line in step with the host.</summary>
    private MatchCommanders? _commanders;

    /// <summary>The Players tab's feed, or null in solo play.</summary>
    private MatchPlayers? _players;

    /// <summary>The banner strip and the clock pill, or null in solo play.</summary>
    private MatchWaiting? _waiting;

    /// <summary>Keeps what the commanders say and shows it in the message window.</summary>
    /// <remarks>
    /// <para>Purpose: Words arrive apart from the views and open a window of their own.</para>
    /// <para>When to use: Read by <see cref="MatchUpdateReader"/> and each frame.</para>
    /// <para>Expected outcome: Null before the interface is built and after it is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchMessages? _messages;

    /// <summary>The chat panel of this match.</summary>
    /// <remarks>
    /// <para>Purpose: Players write to other sides from it.</para>
    /// <para>When to use: Read by <see cref="MatchUpdateReader"/>, <see cref="ShowView"/> and each frame.</para>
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

    /// <summary>The match's interface, or null before it is built, for a measuring tool.</summary>
    internal MatchChrome? Chrome => _chrome;

    /// <summary>The queue of views, or null before it is built, for a measuring tool.</summary>
    internal PlaybackRunner? Runner => _runner;

    /// <summary>Draws the live view, and puts it back after a replay.</summary>
    private LiveView? _live;

    /// <summary>The replay of the match's past turns.</summary>
    private LiveReplay? _replay;

    /// <summary>Sends what the Ready button asks for.</summary>
    private ReadyRequests? _readyRequests;

    /// <summary>The match's session, or null once closed.</summary>
    private IMatchSession? _session;

    /// <summary>The battles that the match tells this client about.</summary>
    private BattleHost? _battles;

    /// <summary>The match's battle state apart from the battle host: the theater and the newest battle view.</summary>
    private MatchBattles? _matchBattles;

    /// <summary>The turn on which the camera was last framed on the units.</summary>
    private int _framedTurn;

    /// <summary>Reads the session's updates and hands them to the screen, or null before the interface is built.</summary>
    private MatchUpdateReader? _reader;

    /// <summary>Whether the reopened lobby was handed to the client, which happens once.</summary>
    private bool _lobbyHanded;

    /// <summary>Whether the result of the match has been shown.</summary>
    private bool _resultShown;

    /// <summary>Applies a changed choice to the camera.</summary>
    private MatchMapSettings? _mapSettings;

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
        _readyRequests = new ReadyRequests(() => _session, () => _orders?.Drafts);
        _chrome.Events.ReadyChosen += _readyRequests.Chosen;
        InterfaceRoot.AddChild(_chrome);
        _reports = new MatchReports(_chrome);
        _reports.Prepare(Start.Loaded.Map);
        MatchCommanderSettings? settings = null;
        if (Desk is not null && _session.Commanders is { } controls)
        {
            var popover = new AgentWars.Godot.Chrome.CommanderPopover();
            _chrome.AddChild(popover);
            settings = new MatchCommanderSettings(controls, Desk, popover, (last, key) => RememberCommanders?.Invoke(last, key));
        }

        _commanders = new MatchCommanders(_session, _chrome, settings, Start.Resumed);
        if (_session is HostingMatchSession or JoinedMatchSession)
        {
            _players = new MatchPlayers(_chrome, (SeatRequestSession)_session, Network);
            _chrome.AddChild(_players);
            _chrome.Options.Hosting = () => (true, _players.Feed.Context.Dedicated);
            _waiting = new MatchWaiting(_chrome, (SeatRequestSession)_session, _players, new WaitingParts(() => (_orders?.Drafts ?? OrderDrafts.Empty).ToOrderSet(), () => LeaveChosen?.Invoke(), () => _reader?.MatchEnded == true, notice => _reports?.FileNotice(notice)) { Battle = () => _battles?.Others.Banner(), Watch = () => _battles?.Others.Watch(), BeatDrafts = beat => _battles?.Others.TimedBeat(beat) });
            _chrome.AddChild(_waiting);
        }
        settings?.Seed(CommanderSeeds);
        _reports.Toasted += _commanders.NoteToast;
        _matchBattles = new MatchBattles(_map.Input);
        _matchBattles.UseOffer(Settings, _session);
        _messages = new MatchMessages(_chrome, _commanders, _reports, () => _matchBattles.Newest);
        _messages.Closer = MessageWindowCloser.For(_messages, _chrome, _matchBattles);
        _chat = new MatchChat(_chrome, _session, () => _chrome.Ends.IsOpen || _resultShown);
        _chartData.ReplayTurn = () => _replay?.ShownTurn;
        _charts = new ChartsHost(InterfaceRoot, _chartData.Now, () => _chrome.Ends.IsOpen || _chrome.Options.Dialog.Visible, () => _chartData.Viewer);
        _chrome.AddChild(_charts);
        _map.Rig.KeysBlocked = () => _charts.IsOpen;
        Func<bool> worldBusy = () => _battles?.Active == true || _runner?.Busy == true || _waiting?.Holds == true;
        Func<bool> held = () => worldBusy() || _replay?.On == true;
        var files = new MatchFileMenu(_chrome, _session, Settings, new MatchFileSources(() => (_battles?.Active == true && _battles.Press.PlannedBeat() is null) || _runner?.Busy == true || _waiting?.Holds == true, () => _chrome.ReadyDriver.State, () => _reader?.MatchEnded == true || _reader?.ConnectionEnded == true, () => NewGameIsOpen(), () => _players?.Leave ?? AgentWars.Presentation.Players.LeaveKind.Solo, () => AgentWars.Presentation.Lobby.SaveFileName.Suggest(Start.Loaded.Map.Profile.DisplayName, _chartData.ShownTurn, _battles?.Press.PlannedBeat())) { Links = FileLinks, Hosted = () => _session is HostingMatchSession, Replay = new ReplayLinks(() => _replay?.On == true, () => AgentWars.Presentation.Replay.ReplayInput.BattleIsOpen(_matchBattles?.Theater.InBattle == true, _battles?.Active == true), () => _replay?.Toggle(), () => _replay?.Leave()) { Battle = () => (_battles?.Pause.OnScreen is not null, _battles?.Pause.CanPlayback != true) } });
        _chrome.AddChild(new GameMenuHost(_chrome, () => IsRunning, () => LeaveChosen?.Invoke(), () => ProgramExit.Quit(this), (() => NewGameRequested?.Invoke(), () => NewGameIsOpen()), _charts) { Offer = _matchBattles.Offer, Files = files, Kind = () => _players?.Leave ?? AgentWars.Presentation.Players.LeaveKind.Solo });
        _forcesTab = new ForcesTabHost(_chrome, _map, () => _chrome.Ends.IsOpen || _chrome.Options.Dialog.Visible || _charts.IsOpen || _charts.MenuOpen?.Invoke() == true || _charts.ConfirmOpen?.Invoke() == true);
        _chrome.AddChild(_forcesTab);
        _chrome.Attach(_map.Input, _matchBattles.Theater);
        _chrome.Builds.Attach(new BuildStage(_map.Inspection.Panels, _map.Rig, _map.ScreenOf, _map.PieceDistance, _map.GroundDistance));
        _buildTab = new BuildTabHost(_chrome, _map, (edit, turn) => _session?.Edit(turn, edit));
        _tips = new HexTips(() => _battles is { Active: true, Pause.Suspended: false } ? null : _map.Input.PointerHex, () => new OrderAiming(_map.Input.Selection.Units, _map.Input.Aim, _chrome.StrikeTarget), () => (_chrome.PopupOpen, _chrome.Playing), () => _map.Input.LonePiece);
        if (Tips is not null)
        {
            Tips.Hex = _tips;
        }

        _matchBattles.Theater.UseTips(Tips, _tips);
        _matchBattles.UseReady(new AutomaticReadySources(() => _reader?.MatchEnded == true || _reader?.ConnectionEnded == true, held, () => _chrome.ReadyDriver.State, () => _session!.CommandersWait, turn => _readyRequests.Chosen(ReadyPress.SendReady, turn), _chrome.Toast) { OfferOpen = () => _chrome.Ends.BattleList.Waiting });
        _session.Acted += _matchBattles.TakeOver;

        _chrome.Events.EditChosen += (edit, turn) => _session?.Edit(turn, edit);
        _chrome.Events.EditsChosen += (edits, turn) => _session?.Edits(turn, edits);
        _orders = new OrderInput(Start.Loaded.Map, _map.Input, _map.Orders, (edit, turn) => _session?.Edit(turn, edit), _chrome.Toast, () => _chrome.StrikeTarget);
        _orders.Gestured += _matchBattles.TakeOver;
        _orders.DraftsChanged += () =>
        {
            _chrome.Drafts = _orders.Drafts;
            _chrome.RefreshPanel();
        };
        _chrome.Events.OrderCancelled += (unit, isDraft) =>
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
        _chrome.Options.Planning = () => _session?.Commanders?.PlanningOn == true;
        _chrome.ShowRelief(MapLoader.ParseRelief(Relief));
        _mapSettings = new MatchMapSettings(_map, _chrome, Settings, Options.ReliefGiven);
        _chrome.Events.ViewAsChosen += seat => _session?.Observe(seat);
        _chrome.Ends.WatchRequested += () =>
        {
            _session?.Observe(null);
            _chrome.Console.AutoAdvance.ButtonPressed = true;
        };
        _chrome.Ends.LeaveRequested += () => LeaveChosen?.Invoke();
        _live = new LiveView(_map, _chrome, Start.Loaded.Map, _orders, _tips!, Look);
        _runner = new PlaybackRunner(_map, _chrome.Chips, ShowView, (playing, turn) => _chrome.SetPlayback(playing, turn)) { Hold = () => _replay?.On == true };
        _replay = new LiveReplay(new LiveReplayParts { Map = _map, Chrome = _chrome, InterfaceRoot = InterfaceRoot, Session = _session, GameMap = Start.Loaded.Map, Live = _live, Charts = _charts, Facts = files.ReplayFacts, Viewer = () => _live.Shown?.Viewer, KeysBlocked = () => (NewGameIsOpen() && _reader?.MatchEnded != true) || _chrome.Ends.IsOpen || _chrome.Options.Dialog.Visible, Release = update => _reader?.Release(update), Files = () => _session?.Files, MatchOver = () => _reader?.MatchEnded == true || _reader?.ConnectionEnded == true, ResultOpen = NewGameIsOpen, ResultAside = aside => ResultAside?.Invoke(aside), Battle = () => _battles?.Pause, Dialogs = new ReplayDialogs(Start.Loaded.Map, () => _reports, () => _messages), Stage = () => PlaybackStaging.Parts(new PlaybackStagingLinks { Parent = this, World = _map!, Start = Start, Options = Options, Settings = Settings, Chrome = _chrome!, Tips = Tips, Shown = () => _live!.Shown }) });
        _chrome.AddChild(_replay);
        _battles = new BattleHost(new BattleHostParts { Parent = this, World = _map, Chrome = _chrome, Session = _session, Loaded = Start.Loaded, Gate = Start.Gate, Settings = Settings, Options = Options, WorldBusy = () => _runner?.Busy == true || _replay?.On == true, Cards = () => _commanders?.Cards ?? [], Reports = () => _reports, Release = view => _runner?.Enqueue(view), Theater = _matchBattles.Theater, PartyBattleClosed = _matchBattles.ArmReady, OfferOn = () => Options.Measure is null && Options.BuildTime is null && _matchBattles.Offer?.On != false, ReplayOn = () => _replay?.On == true, MatchOver = () => _reader?.MatchEnded == true || _reader?.ConnectionEnded == true });
        _reader = new MatchUpdateReader(_session, Start.Loaded.Map, new UpdateSinks { Messages = _messages, Chat = _chat, Commanders = _commanders, ChartData = _chartData, Charts = _charts, MatchBattles = _matchBattles, Battles = _battles, Chrome = _chrome, Replay = _replay, Players = _players, Waiting = _waiting });
        GameLog.Info("Match on {0} started", Start.Loaded.Map.Profile.Id);
    }

    /// <summary>Turns on the automatic next turn, for the measurement.</summary>
    /// <remarks>
    /// <para>Purpose: A measured match advances by itself.</para>
    /// <para>When to use: When <c>measure=</c> is given.</para>
    /// <para>Expected outcome: The tick box is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void AutoAdvance() => _chrome?.Console.AutoAdvance.ButtonPressed = true;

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

        _reader?.Read();
        if (_reader?.HandedBack is { } next && !_lobbyHanded)
        {
            _lobbyHanded = true;
            HandedBack?.Invoke(next);
            return;
        }

        _runner?.Process(delta);
        _battles?.Process(delta);
        _matchBattles?.Process();
        _commanders?.Process(delta);
        bool pastShown = _runner?.Busy == true || _battles?.Busy == true || _replay?.On == true;
        _messages?.Process(delta, pastShown);
        _chat?.Process(pastShown);
        _buildTab?.Process();
        if (_chrome is not null)
        {
            _chrome.Console.AutoAdvanceHeld = _session.CommandersWait;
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
        _mapSettings?.Dispose();
        _mapSettings = null;
        _runner = null;
        _reader = null;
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
        Task[] scenes = [.. new[] { _battles?.Workers, _replay?.CloseStage() }.OfType<Task>()];
        if (scenes.Length > 0)
        {
            MapLoader.DisposeWhenIdle(Start.Loaded, null, Task.WhenAll(scenes));
        }
        else
        {
            Start.Loaded.Pack.Dispose();
        }

        _battles = null;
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
        _live!.Draw(view);
        _matchBattles?.NoteShown(view.View, view.Viewer, view.Board.IsObserving);
        _live.Update(view);
        _reports?.NoteBirths(view.Births);
        if (_battles?.Holds.HoldReport(view) != true)
        {
            _reports?.OnView(Start.Loaded.Map, view.View, player, view.Playback, view.Reports);
        }

        _commanders?.OnView(Start.Loaded.Map, view.View, view.Board.IsObserving);
        _players?.OnView(Start.Loaded.Map, view.View, view.Viewer, _battles?.Active == true);
        _messages?.OnView(Start.Loaded.Map, view.View, player);
        _chat?.OnView(Start.Loaded.Map, view.View, player, view.Seats);
        _buildTab?.OnView(Start.Loaded.Map, view.View, player);
        _forcesTab?.OnView(Start.Loaded.Map, view.View, player);
        _chrome?.ViewShown(view.View.Result is not null);
        _session?.PlaybackFinished(view.View.TurnNumber);
        _chartData.OnView(Start.Loaded.Map, view.View, player);
        _charts?.MarkChanged();
        _resultShown = view.View.Result is not null;
        var gate = new AutoFrameGate(view.Board.IsObserving, _chrome?.AutoAdvanceTicked == true, view.View.Phase, false, view.View.TurnNumber, _framedTurn);
        if (MapFraming.ShouldAutoFrame(gate))
        {
            _framedTurn = view.View.TurnNumber;
            _map!.FrameUnits(view.Board);
        }

        if (_chrome?.Ends.Show(Start.Loaded.Map, view.View, player) == true)
        {
            if (view.View.Result is not null)
            {
                ResultReady?.Invoke(MatchResults.Build(Start.Loaded.Map, view.View, player, _commanders?.Standings() ?? []));
            }

            if (KnockedOutChoices.Of(view.View, player).WatchesEverySide)
            {
                _session?.Observe(null);
            }
        }
    }
}
