using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Connections;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>One object that hosts a game from the open door to the last goodbye.</summary>
/// <remarks>
/// <para>Purpose: Owns the certificate, the listener, the gate, the register of players and the sessions of a run, and moves the signed-in connections from the lobby to the match, and from the match to a waiting state and the next lobby, without reconnecting. It starts closed, with no listener and no port.</para>
/// <para>When to use: One for each run of a host program or of a game that lets others join. Call <see cref="BeginLobby"/>, then <see cref="OpenAsync"/> when the host wants players, <see cref="StartMatchAsync"/> to carry out the start that the person in control asked for, <see cref="ReturnToLobbyAsync"/> after a match, and <see cref="CloseAsync"/> at the end.</para>
/// <para>Expected outcome: A connection that signed in reaches the stage that is current, also while the stage changes: it waits for the next one. Players and their tokens outlive each match.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> for a call that does not fit the stage.</para>
/// </remarks>
public sealed class HostedGame : IClientSink, IAsyncDisposable
{
    /// <summary>The players of the run, shared by the gate, the lobby and every match.</summary>
    private readonly PlayerRegister _players = new();

    /// <summary>The password of the run.</summary>
    private readonly SignInSecrets _secrets = new(null);

    /// <summary>The gate that every socket connection passes.</summary>
    private readonly ConnectionGate _gate;

    /// <summary>The door.</summary>
    private readonly HostedDoor _door;

    /// <summary>The clock of every limit.</summary>
    private readonly TimeProvider _time;

    /// <summary>Ends everything the game runs, such as the lobby's loop.</summary>
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>Serialises the changes of stage.</summary>
    private readonly SemaphoreSlim _change = new(1, 1);

    /// <summary>Points new connections at the stage that is current.</summary>
    private readonly StageRoute _route = new();

    /// <summary>The lobby, while there is one.</summary>
    private LobbySession? _lobby;

    /// <summary>The lobby's loop, which ends with a checked start.</summary>
    private Task<LobbyStart>? _lobbyRun;

    /// <summary>The lobby's content and plan.</summary>
    private HostedLobby? _hosted;

    /// <summary>The checked start of the match that was built last, for the next lobby.</summary>
    private LobbyStart? _started;

    /// <summary>The match, while there is one or until the next lobby opens.</summary>
    private HostedRun? _run;

    /// <summary>The room that the connections wait in after a match.</summary>
    private MatchOverRoom? _room;

    /// <summary>Remembers the last opening and answers the lobby's door requests.</summary>
    private readonly DoorKeeper _keeper;

    /// <summary>Whether the game was closed.</summary>
    private int _closed;

    /// <summary>Makes a hosted game that is closed and has no stage.</summary>
    /// <remarks>
    /// <para>Purpose: The host program or the client makes one and then calls <see cref="BeginLobby"/>.</para>
    /// <para>When to use: Once for each run.</para>
    /// <para>Expected outcome: No listener, no port and no player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The clock of every limit, or null for the system clock. A test passes a clock that it moves by hand.</param>
    public HostedGame(TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;
        _gate = new ConnectionGate(_secrets, _players, null, new RefusalLog(_time), _time) { SeatOpen = () => _run?.Session.AnySeatOpen ?? true };
        _door = new HostedDoor(_gate, _secrets, this);
        _keeper = new DoorKeeper(_door, () => _lobby);
        _door.Changed = _keeper.DoorChanged;
    }

    /// <summary>Called with true when the door opens and with false when it closes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the screen follow the door, also when the listener breaks by itself.</para>
    /// <para>When to use: Set before the first opening.</para>
    /// <para>Expected outcome: Called from a worker thread. The screen must not touch a node in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Action<bool>? DoorChanged
    {
        get => _keeper.Changed;
        set => _keeper.Changed = value;
    }

    /// <summary>The sentence that says why the door closed when the listener broke, or null.</summary>
    public string? DoorProblem => _keeper.Problem;

    /// <summary>Whether the door is open.</summary>
    public bool IsOpen => _door.IsOpen;

    /// <summary>The port that the door holds, or 0 while it is closed.</summary>
    public int Port => _door.Port;

    /// <summary>What the host player's own client reads about the commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Statuses, activity lines and stop reasons, read from the client's frame like the views.</para>
    /// <para>When to use: Poll <see cref="CommanderNews.TryRead"/> each frame.</para>
    /// <para>Expected outcome: One instance for the whole run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderNews News { get; } = new();

    /// <summary>The match that is being played or was played last, or null.</summary>
    public HostedRun? Run => _run;

    /// <summary>The fingerprint of the run's certificate, or null before the door first opened.</summary>
    public byte[]? Fingerprint => _door.Fingerprint;

    /// <summary>The ID of this run, which a rejoining client compares with the one it remembers.</summary>
    internal byte[] RunId => _secrets.RunId;

    /// <summary>The players of the run.</summary>
    internal PlayerRegister Players => _players;

    /// <summary>The gate that every socket connection passes.</summary>
    internal ConnectionGate Gate => _gate;

    /// <summary>Opens the door to other computers.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the listener. The first call makes the run's certificate.</para>
    /// <para>When to use: In a lobby or during a match, once the host chose the port and the password.</para>
    /// <para>Expected outcome: The port that the door holds. A changed password applies to the sign-ins that follow.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no lobby or match exists, or the door is open. <see cref="System.Net.Sockets.SocketException"/> when the port is busy.</para>
    /// </remarks>
    /// <param name="port">The port, or 0 for a free one.</param>
    /// <param name="password">The password, or null for none.</param>
    /// <param name="scope">Whether to listen on this computer only or on every network.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public async Task<int> OpenAsync(int port, string? password, ListenScope scope, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) == 1, this);
        if (_lobby is null && _run is null && _room is null)
        {
            throw new InvalidOperationException("Begin a lobby before the door opens.");
        }

        return await _keeper.OpenAsync(port, password, scope).ConfigureAwait(false);
    }

    /// <summary>Closes the door and keeps the connected players.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody can join or rejoin until the door opens again.</para>
    /// <para>When to use: When the host stops letting players in.</para>
    /// <para>Expected outcome: The listener is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task CloseDoorAsync() => _door.CloseAsync();

    /// <summary>Opens the first lobby.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby gathers the players. A saved match opens a lobby whose map, options and seats are fixed.</para>
    /// <para>When to use: Once, before the door opens.</para>
    /// <para>Expected outcome: The lobby runs, and the host player's own client may attach.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when a lobby or a match already exists.</para>
    /// </remarks>
    /// <param name="lobby">The lobby's content and plan.</param>
    internal void BeginLobby(HostedLobby lobby)
    {
        ArgumentNullException.ThrowIfNull(lobby);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) == 1, this);
        if (_lobby is not null || _run is not null || _room is not null)
        {
            throw new InvalidOperationException("A lobby or a match exists already.");
        }

        _route.Route(CreateLobby(lobby));
    }

    /// <summary>Gives a connection to the stage that is current.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that signed in while the stage changes waits for the next stage, and one that reaches a stage as it closes is handed on, so nobody is lost between the lobby and the match.</para>
    /// <para>When to use: By the accept loop, and for the host player's own client.</para>
    /// <para>Expected outcome: The client is attached to a stage, or the transport is disposed when the game closed or the token was cancelled.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled. The transport has been disposed.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <param name="local">True for the host player's own client.</param>
    /// <param name="playerId">The register's ID of a player who signed in, or null.</param>
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        bool attached = false;
        try
        {
            attached = await TryAttachAsync(transport, cancellationToken, local, playerId).ConfigureAwait(false);
        }
        finally
        {
            if (!attached && !local && Volatile.Read(ref _closed) == 1)
            {
                // The game ended before a stage took this connection, so it still reads why.
                await LateGoodbye.SayAsync(transport, StopReason).ConfigureAwait(false);
            }
            else if (!attached)
            {
                await transport.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);

        // Closing the door cancels the accepting, and a player who signed in a moment before must keep the connection. Only the game's own end or the caller of a local attach may cancel the wait.
        cancellationToken = local ? cancellationToken : _lifetime.Token;
        return await _route.TryAttachAsync(transport, local, playerId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Connects the host player's own client.</summary>
    /// <remarks>
    /// <para>Purpose: The host player's client uses the same messages as a joined one, over the in-process transport. It skips the gate and is never listed as a guest.</para>
    /// <para>When to use: Once, after <see cref="BeginLobby"/>. The connection moves with the stages like every other.</para>
    /// <para>Expected outcome: The client's end of the connection.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is no lobby or match.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public async Task<ITransport<ClientMessage, HostMessage>> AttachLocalAsync(CancellationToken cancellationToken = default)
    {
        if (_lobby is null && _run is null && _room is null)
        {
            throw new InvalidOperationException("Begin a lobby before the host player's client attaches.");
        }

        InProcessConnection connection = InProcessConnection.Create();
        try
        {
            await AttachAsync(connection.HostEnd, cancellationToken, local: true).ConfigureAwait(false);
        }
        catch
        {
            await connection.ClientEnd.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        return connection.ClientEnd;
    }

    /// <summary>Carries out the start that the person in control asked for.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for the lobby's checked start, builds the map, the match file and the session, and only then moves the connections: for each one it sends <see cref="MatchStarting"/>, attaches it already seated with its player, and then points it at the match. The register's seats move to the match's numbering, so a player who drops and rejoins gets their own seat.</para>
    /// <para>When to use: Once for each lobby, in a loop that waits for the end of the match and then calls <see cref="ReturnToLobbyAsync"/> or <see cref="CloseAsync"/>.</para>
    /// <para>Expected outcome: The running match. When it cannot be built, nobody is disconnected: the lobby opens again, tells the players so, and the result is null.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no lobby is open. <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait for the start and the build.</param>
    public async Task<HostedRun?> StartMatchAsync(CancellationToken cancellationToken = default)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        await _change.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            LobbySession lobby = _lobby ?? throw new InvalidOperationException("No lobby is open.");
            HostedLobby hosted = _hosted!;
            LobbyStart start;
            try
            {
                start = await _lobbyRun!.WaitAsync(linked.Token).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The lobby's loop logged its fault and ended. Everyone stays in the lobby, which runs again, and reads one sentence, every time.
                Resume(lobby, FaultTexts.Lobby);
                return null;
            }

            _route.Pend();
            BuiltMatch built;
            try
            {
                built = await MatchBuilder.BuildAsync(hosted, start, Parts(hosted), linked.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                Resume(lobby, null);
                throw;
            }
            catch (Exception exception)
            {
                // Nobody has been moved, so the lobby simply goes on. The type and stack are logged and not the message, which a build can fill with a path that a player gave.
                GameLog.Error("The match could not be built: {0}", LoggedFaults.Outline(exception));
                Resume(lobby, FaultTexts.Start);
                return null;
            }

            return await MoveToMatchAsync(lobby, built, start, linked.Token).ConfigureAwait(false);
        }
        finally
        {
            _change.Release();
        }
    }

    /// <summary>Opens the next lobby over the connections that the last match left.</summary>
    /// <remarks>
    /// <para>Purpose: The same people gather again without joining again. Their tokens stay valid, and their seats are cleared, because the old numbers mean nothing in the new lobby.</para>
    /// <para>When to use: After the match ended by its own rules.</para>
    /// <para>Expected outcome: The match's file is closed and the new lobby holds every connection that was still open. Sign-ins are admitted again.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when a lobby is open or the match is still running.</para>
    /// </remarks>
    /// <param name="next">The next lobby's content and plan.</param>
    /// <param name="cancellationToken">Cancels the move.</param>
    internal Task ReturnToLobbyAsync(HostedLobby next, CancellationToken cancellationToken = default) => ReturnAsync(next, false, cancellationToken);

    /// <summary>Opens the lobby of another match with the same people, seats and options.</summary>
    /// <remarks>
    /// <para>Purpose: The New match button of the host player after a network match. The players keep their connections and their seats, and the lobby holds the map, the seats and the options of the match that ended.</para>
    /// <para>When to use: After the match ended by its own rules, on a game that a player hosts. A dedicated host exits instead, so it is refused here.</para>
    /// <para>Expected outcome: True when the lobby is open. False for a dedicated host, or when no match was played.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match is still running or a lobby is open.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the move.</param>
    public async Task<bool> NewMatchAsync(CancellationToken cancellationToken = default)
    {
        if (_hosted is not { Content.Dedicated: false } played || _started is not { } start)
        {
            return false;
        }

        await ReturnAsync(NextLobby.After(played, start), true, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>Opens the next lobby over the connections that the last match left.</summary>
    /// <param name="next">The next lobby's content and plan.</param>
    /// <param name="keepSeats">Whether the players keep their seats, because the next lobby numbers them as the match did.</param>
    /// <param name="cancellationToken">Cancels the move.</param>
    private async Task ReturnAsync(HostedLobby next, bool keepSeats, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        await _change.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_lobby is not null)
            {
                throw new InvalidOperationException("A lobby is open already.");
            }

            if (_run is not { } finished || !finished.Running.IsCompleted)
            {
                throw new InvalidOperationException("The match has not ended.");
            }

            _route.Pend();
            await finished.DisposeAsync().ConfigureAwait(false);
            _run = null;
            IReadOnlyList<ClientConnection> clients = [];
            if (_room is { } room)
            {
                clients = await room.StopAsync().ConfigureAwait(false);
                room.Dispose();
                _room = null;
            }

            if (!keepSeats)
            {
                _players.ClearSeats();
            }
            else if (_started is { } start)
            {
                // The lobby lists the seats by their numbers before the match, so each player's seat goes back to its own.
                _players.RemapSeats(start.Seats.ToDictionary(seat => seat.Number, seat => seat.Original));
            }

            LobbySession lobby = CreateLobby(next);
            foreach (ClientConnection client in clients)
            {
                await lobby.AdoptAsync(client, cancellationToken).ConfigureAwait(false);
            }

            _route.Route(lobby);
        }
        finally
        {
            _change.Release();
        }
    }

    /// <summary>Says goodbye in every state and closes everything.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the listener first, then the session, and last closes the match file, so that no connection is left waiting and no turn is lost from the file.</para>
    /// <para>When to use: When the host leaves or stops. Safe to call more than once.</para>
    /// <para>Expected outcome: Every connection has had its goodbye, which reads that the host left for a game of a player and that the host stopped for a dedicated one, or two seconds have passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task CloseAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
        {
            return;
        }

        await _lifetime.CancelAsync().ConfigureAwait(false);
        await _change.WaitAsync().ConfigureAwait(false);
        try
        {
            await _door.CloseAsync().ConfigureAwait(false);
            GoodbyeReason reason = StopReason;
            if (_lobby is { } lobby)
            {
                await ((Task)_lobbyRun!).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                await lobby.CloseClientsAsync(reason).ConfigureAwait(false);
                _lobby = null;
                if (_hosted?.Plan.Loaded is { } opened)
                {
                    // No match took the saved file over, so the lobby still holds its lock.
                    await opened.DiscardAsync().ConfigureAwait(false);
                }
            }

            if (_run is { } run)
            {
                await run.DisposeAsync().ConfigureAwait(false);
                _run = null;
            }

            if (_room is { } room)
            {
                await room.CloseAsync(reason).ConfigureAwait(false);
                room.Dispose();
                _room = null;
            }

            _route.Route(new ClosedSink(reason));
            _door.Dispose();
            _gate.Refusals.Flush();
        }
        finally
        {
            _change.Release();
        }

        _lifetime.Dispose();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() => await CloseAsync().ConfigureAwait(false);

    /// <summary>Closes the game for the host player who leaves, and then the player's own client.</summary>
    /// <remarks>
    /// <para>Purpose: A client that went first would leave the host's seat vacant, and a vacant seat counts as ready, so the open turn could be played and written without the player before the match stops.</para>
    /// <para>When to use: In place of closing the two, when the host player leaves. Neither may be closed again.</para>
    /// <para>Expected outcome: The file holds the turn that the player left, and the client is disposed also when the close fails.</para>
    /// <para>Exceptions: An argument null exception without a client.</para>
    /// </remarks>
    /// <param name="client">The host player's client, made on <see cref="AttachLocalAsync"/>.</param>
    public async Task LeaveAsync(Clients.SeatClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        try
        {
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>What a goodbye says when the host ends the connections.</summary>
    private GoodbyeReason StopReason => _hosted?.Content.Dedicated == true ? GoodbyeReason.HostStopped : GoodbyeReason.HostLeft;

    /// <summary>Makes the parts that every match of the run shares.</summary>
    /// <param name="hosted">The lobby that starts.</param>
    private MatchParts Parts(HostedLobby hosted) => new(_players, News, _time, hosted.Content.Dedicated, TakeBackAsync, hosted.Content.Dedicated ? GoodbyeReason.HostStopped : GoodbyeReason.HostLeft);

    /// <summary>Makes the lobby and starts its loop.</summary>
    /// <param name="next">The lobby's content and plan.</param>
    private LobbySession CreateLobby(HostedLobby next)
    {
        var lobby = new LobbySession(next.Content, _players, _time) { OpenRequested = open => _ = _keeper.AnswerOpenRequestAsync(open) };
        _hosted = next;
        _lobby = lobby;
        _gate.Stage = SignInStage.Lobby;
        _gate.RequiredMapId = next.Content.Map.Id;
        _gate.RefusesAll = null;
        _lobbyRun = Task.Run(() => lobby.RunAsync(_lifetime.Token), CancellationToken.None);
        lobby.SetHostOpen(_door.IsOpen);
        return lobby;
    }

    /// <summary>Goes back to the lobby after a start that could not be carried out.</summary>
    /// <param name="lobby">The lobby.</param>
    /// <param name="sentence">What to tell the players, or null for nothing.</param>
    private void Resume(LobbySession lobby, string? sentence)
    {
        lobby.Reopen();
        if (sentence is not null)
        {
            lobby.Tell(new RequestRejected(RejectionReason.LobbyRefused, sentence));
        }

        _lobbyRun = Task.Run(() => lobby.RunAsync(_lifetime.Token), CancellationToken.None);
        _route.Route(lobby);
    }

    /// <summary>Moves every connection of the lobby into the match and starts it.</summary>
    /// <param name="lobby">The lobby.</param>
    /// <param name="built">The match.</param>
    /// <param name="start">The checked start.</param>
    /// <param name="cancellationToken">Cancels the move.</param>
    private async Task<HostedRun> MoveToMatchAsync(LobbySession lobby, BuiltMatch built, LobbyStart start, CancellationToken cancellationToken)
    {
        _players.RemapSeats(start.Seats.ToDictionary(seat => seat.Original, seat => seat.Number));
        _gate.RequiredMapId = start.MapId;
        _gate.Stage = SignInStage.Match;
        ClientSeal seal = lobby.Seal();
        HostedRun run;
        try
        {
            foreach (ClientConnection client in seal.Clients)
            {
                LobbyStartSeat? seat = start.Seats.FirstOrDefault(row => !row.Empty && row.Kind == LobbySeatKind.Human && (client.PlayerId is not null ? row.PlayerId == client.PlayerId : client.IsLocal && row.PlayerId is null));
                client.StartSeat = seat is null ? null : new SeatId(seat.Number);
                client.Send(new MatchStarting(start.MapId, seat?.Number));
                await QueueHandover.AdoptAsync(built.Session.Queue, client, cancellationToken).ConfigureAwait(false);
            }

            foreach (ClientConnection dropped in seal.Dropped)
            {
                await built.Session.Queue.PostAsync(new ClientDropped(dropped)).ConfigureAwait(false);
            }

            _lobby = null;
            _lobbyRun = null;
            _started = start;
            run = new HostedRun(built, _lifetime.Token);
            _run = run;
        }
        catch
        {
            // The lobby stays sealed and CloseAsync, which is what cancels the token here, says goodbye to its clients as it does today. Only the built match is freed.
            await built.Database.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        _route.Route(built.Session);
        _ = WatchAsync(run);
        return run;
    }

    /// <summary>Takes the connections that a match that ended by its own rules hands back.</summary>
    /// <remarks>
    /// <para>Purpose: The players stay connected for another match. New sign-ins are refused until the next lobby opens.</para>
    /// <para>When to use: Called by the session as it closes.</para>
    /// <para>Expected outcome: The room holds the connections and takes new ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clients">The connections that are still open.</param>
    private async Task TakeBackAsync(IReadOnlyList<ClientConnection> clients)
    {
        var room = new MatchOverRoom(_time);
        room.Start();
        foreach (ClientConnection client in clients)
        {
            await room.AdoptAsync(client, CancellationToken.None).ConfigureAwait(false);
        }

        _room = room;
        _gate.RefusesAll = RefusalReason.MatchOver;
        _route.Route(room);
    }

    /// <summary>Closes the stage's door to new connections when a match ended without handing its clients back.</summary>
    /// <param name="run">The match.</param>
    private async Task WatchAsync(HostedRun run)
    {
        await run.Running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (ReferenceEquals(_run, run) && _room is null && Volatile.Read(ref _closed) == 0)
        {
            // A cancelled or failed match closed its clients, so nothing waits and nothing may attach.
            _gate.RefusesAll = RefusalReason.MatchOver;
            _route.Route(new ClosedSink(run.Failed ? GoodbyeReason.HostFailed : StopReason));
        }
    }
}
