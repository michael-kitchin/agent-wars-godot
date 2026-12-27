using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Network;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Network;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Leads a player from the join screen into a match that another computer hosts.</summary>
/// <remarks>
/// <para>Purpose: Owns the connection while the join screen, the lobby and the loading of the map are up. Connecting, stretching the password and signing in run on the thread pool, <see cref="_Process"/> polls their state and reads the updates, and nothing posts to the main thread from a worker. The screens decide nothing: each flag and text comes from a Presentation model.</para>
/// <para>When to use: Built once by <see cref="GameClient"/>. Join multiplayer on the title screen, a recent game or the <c>join=</c> option starts it.</para>
/// <para>Expected outcome: Ends in <see cref="MatchReady"/> with a started match, or in <see cref="Closed"/> when the player leaves.</para>
/// <para>Exceptions: None. A failed attempt shows its sentence on the join screen with the fields kept.</para>
/// </remarks>
internal sealed partial class JoinFlow : Node
{
    /// <summary>The attempt that is connecting, or null.</summary>
    private Task<RemoteState>? _connecting;

    /// <summary>Cancels the attempt that is connecting.</summary>
    private CancellationTokenSource? _attempt;

    /// <summary>The connection of the attempt, or null.</summary>
    private RemoteConnection? _connection;

    /// <summary>The session over the connection once it has signed in, or null.</summary>
    private SeatRequestSession? _session;

    /// <summary>The start of a lobby that this player hosts, and its controls.</summary>
    private readonly HostedLobbyStage _hosting = new();

    /// <summary>The recent games as the join screen lists them, so that its indexes mean something.</summary>
    private IReadOnlyList<RecentGame> _recentShown = [];

    /// <summary>The name that this attempt signs in with.</summary>
    private string _name = string.Empty;

    /// <summary>Reads the lobby's updates and draws the lobby.</summary>
    private JoinedLobby _lobby = null!;

    /// <summary>Loads the map of the match.</summary>
    private readonly JoinedMapLoad _map = new();

    /// <summary>Whether the map of the match is loading.</summary>
    private bool _starting;

    /// <summary>Opens the lobby of a match that this player hosts.</summary>
    private HostedLobbyOpener _opener = null!;

    /// <summary>The join screen.</summary>
    public required JoinScreen Join { get; init; }

    /// <summary>The multiplayer lobby.</summary>
    public required NetworkLobbyScreen Lobby { get; init; }

    /// <summary>The loading screen that the client shares.</summary>
    public required LoadingScreen Loading { get; init; }

    /// <summary>The map behind the lobby.</summary>
    public required LobbyPreview Preview { get; init; }

    /// <summary>The recent games of this computer.</summary>
    public required RecentGames Recent { get; init; }

    /// <summary>The saved choices of the player, which hold the name.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The gate for engine calls from workers.</summary>
    public required EngineGate Gate { get; init; }

    /// <summary>The host player's commander keys and model list, which a hosted lobby edits.</summary>
    /// <remarks>
    /// <para>Purpose: Keys stay on this computer and go only to the host's plan.</para>
    /// <para>When to use: Set by the client.</para>
    /// <para>Expected outcome: The same desk as the new-game screen's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CommanderDesk Commanders { get; init; }

    /// <summary>The folder of the map packs.</summary>
    public string Packs { get; set; } = string.Empty;

    /// <summary>The launch options, whose relief the map loads with.</summary>
    public Func<MapLaunchOptions> Options { get; set; } = () => new MapLaunchOptions();

    /// <summary>The maps that are installed, or none while they are read.</summary>
    public Func<ImmutableArray<MapSummary>> Maps { get; set; } = () => [];

    /// <summary>Whether the door of a lobby that this player hosts listens on this computer only.</summary>
    /// <remarks>
    /// <para>Purpose: The launch option <c>network=this-computer</c>, which every trial uses.</para>
    /// <para>When to use: Set once by the game client before a lobby opens.</para>
    /// <para>Expected outcome: The door never binds another interface while this is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ThisComputerOnly { get; set; }

    /// <summary>Tells whether the player is joining or in a joined lobby or load.</summary>
    /// <remarks>
    /// <para>Purpose: The client's Cancel on the loading screen leaves the match when this is true, and does what it did before when not.</para>
    /// <para>When to use: By the game client.</para>
    /// <para>Expected outcome: True from the sign-in until the match screen has taken over or the player has left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLoading => _starting;

    /// <summary>Raised when the map has loaded and the match can be shown.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the started match to the client, which builds the match screen.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the started match, whose session is a <see cref="JoinedMatchSession"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<Started>? MatchReady;

    /// <summary>Raised when the player goes back to the title screen.</summary>
    /// <remarks>
    /// <para>Purpose: Back, Leave and a connection that ended all end here.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Every screen of the flow is hidden and the connection is closed or closing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Closed;

    /// <summary>Wires the screens' events.</summary>
    /// <remarks>
    /// <para>Purpose: Each button of the two screens does one thing here.</para>
    /// <para>When to use: Called by the engine when the node enters the tree.</para>
    /// <para>Expected outcome: The screens raise events that this class answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Join.Warning = ConnectionWarning.Text;
        _lobby = new JoinedLobby(Lobby, Preview, Maps);
        _opener = new HostedLobbyOpener
        {
            Name = "HostedLobbyOpener",
            Stage = _hosting,
            Screen = Lobby,
            Joined = _lobby,
            Commanders = Commanders,
            Settings = Settings,
            Packs = () => Packs,
            Options = Options,
            Maps = () => Maps(),
            ThisComputerOnly = () => ThisComputerOnly,
            FlowIsIdle = () => _session is null && _connecting is null,
            Session = () => _session as HostingMatchSession,
            ResetFlow = () =>
            {
                CloseSession();
                DropConnection();
                _lobby.Reset();
            },
            NameChosen = name => _name = name,
            Loading = Loading,
            LoadingShown = () => _starting = true,
        };
        AddChild(_opener);
        Join.JoinRequested += request => Begin(request, null);
        Join.RecentChosen += ChooseRecent;
        Join.RecentRemoved += index =>
        {
            if (index >= 0 && index < _recentShown.Count)
            {
                Recent.Remove(_recentShown[index].Host, _recentShown[index].Port);
                ListRecent();
            }
        };
        Join.CancelRequested += CancelAttempt;
        Join.BackRequested += () =>
        {
            CancelAttempt();
            Leave();
        };
        Lobby.LeaveRequested += Leave;
        Lobby.TakeSeatRequested += seat => JoinedLobby.Send(_session, client => client.Lobby.TakeSeatAsync(seat));
        Lobby.LeaveSeatRequested += () => JoinedLobby.Send(_session, client => client.Lobby.LeaveSeatAsync());
        Lobby.HomePicked += (seat, home) => JoinedLobby.Send(_session, client => client.Lobby.PickHomeAsync(seat, home));
        Lobby.NameChanged += name => JoinedLobby.Send(_session, client => client.Lobby.RenameAsync(name));
        Lobby.ChatSent += text => JoinedLobby.Send(_session, client => client.Lobby.ChatAsync(text));
        Lobby.StartRequested += confirmed => JoinedLobby.Send(_session, client => client.Lobby.StartAsync(confirmed));
        Lobby.ReleaseConfirmed += seat => JoinedLobby.Send(_session, client => client.Controls.ReleaseSeatAsync(new SeatId(seat)));
        Lobby.RemoveConfirmed += seat => JoinedLobby.Send(_session, client => client.Controls.RemovePlayerAsync(new SeatId(seat)));
        Preview.StatusChanged += Lobby.SetPreviewStatus;
    }

    /// <summary>Opens the join screen.</summary>
    /// <remarks>
    /// <para>Purpose: Join multiplayer on the title screen.</para>
    /// <para>When to use: When that button is pressed.</para>
    /// <para>Expected outcome: The join screen shows with the saved name, the last address and the recent games.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Open()
    {
        Join.Visible = true;
        Join.SetPhase(JoinPhase.Editing, null, 0);
        Join.Fill(Settings.Current.Nickname, null);
        ListRecent();
    }

    /// <summary>Joins at once, for the <c>join=</c> option.</summary>
    /// <remarks>
    /// <para>Purpose: The launch options give the address and a name, and the password comes only from the environment, because other programs can read a command line.</para>
    /// <para>When to use: Once the installed maps are known.</para>
    /// <para>Expected outcome: The join screen shows and the attempt starts. A refusal leaves the fields as they are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The network launch options.</param>
    public void StartFromOptions(NetworkLaunchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Join is not { } address)
        {
            return;
        }

        Open();
        string name = options.Player ?? Settings.Current.Nickname;
        string text = address.Port == HostAddress.DefaultPort ? address.Host : $"{address.Host}:{address.Port}";
        Join.Fill(name, text);
        string? password = System.Environment.GetEnvironmentVariable(NetworkLaunchOptions.PasswordVariable);
        RejoinToken? token = Recent.Entries.FirstOrDefault(game => game.Port == address.Port && string.Equals(game.Host, address.Host, StringComparison.OrdinalIgnoreCase))?.ToToken();
        Begin(new JoinRequest(name, text, password ?? string.Empty), token);
    }

    /// <summary>Opens a lobby that this player hosts.</summary>
    /// <remarks>
    /// <para>Purpose: Host multiplayer on the title screen, <c>host=on</c> and <c>host=on</c> with <c>load=</c> end here.</para>
    /// <para>When to use: By the title screen's router and the game client.</para>
    /// <para>Expected outcome: The opener starts the hosted game on a worker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostedLobbyOpener Hosting => _opener;

    /// <summary>The session that the lobby of another match goes on with, set when a match gives it back.</summary>
    /// <remarks>
    /// <para>Purpose: After a network match the same connection returns to the lobby, so this flow reads it again.</para>
    /// <para>When to use: By the client, after it pushed the lobby's first state back into the session.</para>
    /// <para>Expected outcome: <see cref="_Process"/> reads the lobby from the session and draws it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatRequestSession? ReturnedSession { set => _session = value; }

    /// <summary>Takes the hosted game that a worker started.</summary>
    /// <remarks>
    /// <para>Purpose: Seats the host player at the seat that the lobby was opened for, under their own name.</para>
    /// <para>When to use: When the start's poll reports a result.</para>
    /// <para>Expected outcome: The session is the hosted one, and the lobby shows when its first state arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The hosted session.</param>
    private void FinishHosting(HostingMatchSession session)
    {
        _session = session;
        _starting = false;
        Loading.Visible = false;
        HostedLobbyOpener.SeatHost(session, _hosting.HostSeat, _name);
    }

    /// <summary>Leaves the match or the lobby and goes back to the title screen.</summary>
    /// <remarks>
    /// <para>Purpose: Leave, Back, and Cancel while the map loads. A guest says that it leaves, so the host keeps the seat at once.</para>
    /// <para>When to use: When one of those is pressed, and when the connection has ended.</para>
    /// <para>Expected outcome: The load is cancelled, the session closes through the closings that the program waits for, and every screen of the flow hides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Leave()
    {
        _map.Cancel();
        _starting = false;
        _hosting.Drop();
        CloseSession();
        DropConnection();
        _lobby.Reset();
        _hosting.Driver?.Reset();
        Join.Visible = false;
        Loading.Visible = false;
        Closed?.Invoke();
    }

    /// <summary>Stops the work and closes the connection when the node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Closing the window while connecting, in the lobby or while the map loads ends the connection, and the program waits for it.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Nothing blocks the main thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _map.Cancel();
        _hosting.Drop();
        CloseSession();
        DropConnection();
    }

    /// <summary>Polls the attempt, reads the updates and finishes the load of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Everything that a worker made is taken here, on the main thread.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The screens follow the connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        _hosting.Driver?.Tick();
        switch (_hosting.Poll(out HostingMatchSession? hosted))
        {
            case HostingProgress.Started:
                FinishHosting(hosted!);
                break;
            case HostingProgress.Failed:
                _opener.ShowFailure();
                break;
        }

        if (_connecting is { IsCompleted: true } done)
        {
            _connecting = null;
            Finish(done);
        }

        if (_map.IsRunning && _map.Poll(Loading) is { } loaded)
        {
            FinishLoad(loaded);
        }

        if (_session is not null && !_starting)
        {
            switch (_lobby.Read(_session, _name))
            {
                case LobbyReading.MapNeeded:
                    BeginMap(_lobby.MapId!);
                    break;
                case LobbyReading.Ended:
                    EndedForGood();
                    break;
                default:
                    Join.Visible = Join.Visible && !Lobby.Visible;
                    break;
            }
        }
    }

    /// <summary>Starts an attempt to sign in.</summary>
    /// <remarks>
    /// <para>Purpose: Connects on the thread pool. The name is cleaned the way every name is, and an empty one becomes Player.</para>
    /// <para>When to use: When Join lobby is pressed, or a recent game is rejoined.</para>
    /// <para>Expected outcome: The join screen shows Connecting, and <see cref="_Process"/> sees the result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">What the player typed.</param>
    /// <param name="token">The token of a recent game, or null.</param>
    private void Begin(JoinRequest request, RejoinToken? token)
    {
        if (_connecting is not null || !HostAddress.TryParse(request.Address, HostAddress.DefaultPort, out HostAddress address))
        {
            return;
        }

        string cleaned = Nicknames.Normalize(request.Name);
        _name = cleaned.Length > 0 ? cleaned : "Player";
        Settings.SaveNickname(_name);
        string[] mapIds = [.. Maps().Select(map => map.Id)];
        var attempt = new SignInAttempt(_name, request.Password.Length > 0 ? request.Password : null, mapIds, token);
        var connection = new RemoteConnection(address, attempt, new RemoteConnectionOptions { Recent = Recent });
        _connection = connection;
        _attempt = new CancellationTokenSource();
        CancellationToken cancel = _attempt.Token;
        Join.SetPhase(JoinPhase.Connecting, null, 0);
        _connecting = Task.Run(() => connection.ConnectAsync(cancel), CancellationToken.None);
    }

    /// <summary>Takes the result of an attempt.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal shows its sentence on the join screen with the fields kept, and a sign-in opens the lobby or, for a player who comes back to a running match, loads its map.</para>
    /// <para>When to use: From <see cref="_Process"/> when the attempt has finished.</para>
    /// <para>Expected outcome: Either the join screen with a sentence, or a session that is read from now on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="done">The finished attempt.</param>
    private void Finish(Task<RemoteState> done)
    {
        RemoteConnection? connection = _connection;
        if (connection is null || done.IsCanceled)
        {
            return;
        }

        RemoteState state = done.IsFaulted ? new RemoteState(RemoteStage.Ended, 0, RemoteEnd.Unreachable, null, RemoteTexts.Unreachable) : done.Result;
        if (done.IsFaulted)
        {
            GameLog.Info("Signing in ended with a fault ({0})", done.Exception?.GetBaseException().GetType().Name);
        }

        if (state.Stage == RemoteStage.Ended)
        {
            DropConnection();
            Join.SetPhase(JoinPhase.Editing, state.Message, 0);
            ListRecent();
            return;
        }

        Join.ClearPassword();
        Join.SetPhase(JoinPhase.SigningIn, null, 0);
        _session = new JoinedMatchSession(connection);
        _starting = false;
    }

    /// <summary>Starts loading the map of the match.</summary>
    /// <remarks>
    /// <para>Purpose: On the start, and on the first view of a match that a returning player joins. The connection goes on answering pings meanwhile, because its own reading thread does that.</para>
    /// <para>When to use: When the start or the first view has been read.</para>
    /// <para>Expected outcome: The loading screen shows and the load runs on a worker. The updates read so far go back to the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The ID of the host's map.</param>
    private void BeginMap(string mapId)
    {
        _starting = true;
        _lobby.HandBack(_session!);
        Join.Visible = false;
        string name = Maps().FirstOrDefault(map => string.Equals(map.Id, mapId, StringComparison.Ordinal))?.DisplayName ?? "the match";
        Loading.Visible = true;
        Loading.Begin(name);
        _map.Begin(Packs, Options() with { MapId = mapId }, _session!, Gate);
    }

    /// <summary>Takes the loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the match to the client, or shows the failure on the loading screen.</para>
    /// <para>When to use: From <see cref="_Process"/> when the load has finished.</para>
    /// <para>Expected outcome: <see cref="MatchReady"/> is raised once, and this class lets go of the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="load">The finished load.</param>
    private void FinishLoad(Task<Started> load)
    {
        if (load.IsCanceled)
        {
            return;
        }

        if (load.IsFaulted)
        {
            Loading.Fail(load.Exception?.GetBaseException() is InvalidOperationException problem ? problem.Message : "The match could not be loaded.");
            return;
        }

        _starting = false;
        Started started = (_session is HostingMatchSession ? load.Result with { Seeds = _hosting.Setup.Seeds() } : load.Result) with { Resumed = _lobby.ResumesSavedMatch };
        _session = null;
        DropAttemptOnly();
        MatchReady?.Invoke(started);
    }

    /// <summary>Takes the end of a connection that will not be mended.</summary>
    /// <remarks>
    /// <para>Purpose: A goodbye or the last attempt returns the player to the join screen with the host's sentence and the fields kept.</para>
    /// <para>When to use: When the session gives the update that the connection closed.</para>
    /// <para>Expected outcome: The session is closed, the join screen shows the sentence and the recent games, and the lobby hides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void EndedForGood()
    {
        if (_session is HostingMatchSession)
        {
            Leave();
            return;
        }

        string sentence = _session?.Link?.Message is { Length: > 0 } message ? message : RemoteTexts.LostWithoutSeat;
        CloseSession();
        DropConnection();
        _lobby.Reset();
        Join.Visible = true;
        Join.SetPhase(JoinPhase.Editing, sentence, 0);
        ListRecent();
    }

    /// <summary>Answers Cancel on the join screen.</summary>
    /// <remarks>
    /// <para>Purpose: Stops an attempt that is connecting and lets the player edit again.</para>
    /// <para>When to use: When Cancel or Back is pressed during an attempt.</para>
    /// <para>Expected outcome: The attempt is cancelled and its connection closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void CancelAttempt()
    {
        CloseSession();
        DropConnection();
        Join.SetPhase(JoinPhase.Editing, null, 0);
    }

    /// <summary>Answers Rejoin or Join of a recent game.</summary>
    /// <remarks>
    /// <para>Purpose: A game with a token signs in at once and gets its seat back, and one without a token fills the form so that the player can type the password.</para>
    /// <para>When to use: When a button of the recent list is pressed.</para>
    /// <para>Expected outcome: An attempt starts, or the fields are filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The entry's place in the list that the screen shows.</param>
    private void ChooseRecent(int index)
    {
        if (index < 0 || index >= _recentShown.Count)
        {
            return;
        }

        RecentGame game = _recentShown[index];
        string address = game.Port == HostAddress.DefaultPort ? game.Host : game.Host.Contains(':', StringComparison.Ordinal) ? $"[{game.Host}]:{game.Port}" : $"{game.Host}:{game.Port}";
        if (game.ToToken() is { } token)
        {
            Begin(new JoinRequest(game.Name, address, string.Empty), token);
        }
        else
        {
            Join.Fill(game.Name, address);
        }
    }

    /// <summary>Lists the recent games on the join screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen's indexes refer to the list that is kept here.</para>
    /// <para>When to use: When the screen opens, and after an attempt or a removal.</para>
    /// <para>Expected outcome: The list shows the games, newest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ListRecent()
    {
        _recentShown = Recent.Entries;
        Join.SetRecent(LobbyAdapter.Recent(_recentShown));
    }

    /// <summary>Lets go of the attempt's connection through the closings that the program waits for.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that is still connecting must also end when the window closes.</para>
    /// <para>When to use: When an attempt ends, is cancelled or is left.</para>
    /// <para>Expected outcome: The connection is disposed on the thread pool, and no token or password is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void DropConnection()
    {
        _attempt?.Cancel();
        _attempt = null;
        _connecting = null;
        if (_connection is { } connection)
        {
            MatchSession.Closings.Run(async () => await connection.DisposeAsync().ConfigureAwait(false));
        }

        _connection = null;
    }

    /// <summary>Closes the session, which says goodbye and disposes its connection.</summary>
    /// <remarks>
    /// <para>Purpose: The session owns the connection once it has signed in, so the connection is not disposed twice.</para>
    /// <para>When to use: When the player leaves or the connection ended.</para>
    /// <para>Expected outcome: The close runs through the closings that the program waits for, and this class holds neither session nor connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void CloseSession()
    {
        if (_session is { } session)
        {
            session.Close();
            _connection = null;
        }

        _session = null;
    }

    /// <summary>Forgets the attempt's token source after the match screen has taken the connection.</summary>
    /// <remarks>
    /// <para>Purpose: The session now owns the connection and closes it.</para>
    /// <para>When to use: When the match is ready.</para>
    /// <para>Expected outcome: This class holds no connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void DropAttemptOnly()
    {
        _attempt?.Dispose();
        _attempt = null;
        _connection = null;
    }
}
