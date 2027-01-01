using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Lobby;

/// <summary>The lobby that runs before a match.</summary>
/// <remarks>
/// <para>Purpose: Gathers the players: they take seats, pick homes, change their names and chat, and the person in control starts the match. It has its own loop, so that nothing of the match is touched.</para>
/// <para>When to use: One for each lobby. Clients attach to it with <see cref="AttachAsync"/>, and <see cref="RunAsync"/> runs until a start has passed its checks.</para>
/// <para>Expected outcome: <see cref="RunAsync"/> returns the checked start. The clients stay attached, so that the next step can move them to the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="content">What the lobby starts with.</param>
/// <param name="register">The players of the run, shared with the gate and with the match's session.</param>
/// <param name="time">The clock of every limit.</param>
internal sealed class LobbySession(LobbyContent content, PlayerRegister register, TimeProvider time) : IClientSink
{
    /// <summary>The events of the lobby's loop.</summary>
    private readonly SessionQueue _queue = new();

    /// <summary>The seats.</summary>
    private readonly LobbyTable _table = new(content, register);

    /// <summary>The chat.</summary>
    private readonly LobbyChat _chat = new(time);

    /// <summary>The attached clients.</summary>
    private readonly List<ClientConnection> _clients = [];

    /// <summary>Whether the door to other computers is open.</summary>
    private bool _hostOpen;

    /// <summary>The start that passed its checks, or null.</summary>
    private LobbyStart? _start;

    /// <summary>The faults of this lobby's loop so far. It outlives each run of the loop, so a fault that comes back each time cannot fill the log with stacks: the first five are logged whole, and the rest by their type.</summary>
    private int _faults;

    /// <summary>The players of the run.</summary>
    public PlayerRegister Players => register;

    /// <summary>The attached clients, for the step that moves them to the match.</summary>
    public IReadOnlyList<ClientConnection> Clients => _clients;

    /// <summary>Called when the host player asks to open or close the door. The host carries it out and then calls <see cref="SetHostOpen"/>.</summary>
    public Action<bool>? OpenRequested { get; init; }

    /// <summary>Attaches a client to the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Posts the new client to the loop, which starts it and tells it the lobby.</para>
    /// <para>When to use: When a client signs in, or the host player's own client starts.</para>
    /// <para>Expected outcome: The client is told the lobby on the loop.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled. The transport has been disposed.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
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
            if (!attached)
            {
                await transport.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>Attaches a client unless the lobby's queue is closed.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that arrives as the lobby gives way to the match must go to the match, so the lobby gives the transport back.</para>
    /// <para>When to use: By the hosted game, which retries with the next stage on false.</para>
    /// <para>Expected outcome: True when the client is attached. False when the queue was closed, and the transport is untouched.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    /// <param name="local">True for the host player's own client.</param>
    /// <param name="playerId">The register's ID of a player who signed in, or null.</param>
    public async Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        var client = new ClientConnection(transport, _queue, time) { IsLocal = local, PlayerId = playerId };
        return await _queue.TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Says whether the door is open.</summary>
    /// <remarks>
    /// <para>Purpose: The host owns the listener, and the lobby only tells the players.</para>
    /// <para>When to use: When the host opens or closes the door.</para>
    /// <para>Expected outcome: Every client is told the lobby again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="open">Whether the door is open.</param>
    public void SetHostOpen(bool open) => _queue.TryPostNow(new LobbyDoorChanged(open));

    /// <summary>Runs the lobby until a start passes its checks.</summary>
    /// <remarks>
    /// <para>Purpose: Reads one event at a time, so that every change is one step.</para>
    /// <para>When to use: Once for each lobby.</para>
    /// <para>Expected outcome: The checked start. The clients stay attached.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token is cancelled. Any other exception from the handling of an event is logged and rethrown, and the hosted game resumes the lobby with a new run.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the lobby.</param>
    public async Task<LobbyStart> RunAsync(CancellationToken cancellationToken)
    {
        var seatless = new SeatlessRelease(client => _table.SeatOf(client) is not null, () => _clients, time, () => _queue.TryPostNow(new FeedWake())) { Full = () => register.ConnectedCount >= SignInLimits.MaxSignedIn };
        try
        {
            while (_start is null)
            {
                SessionEvent next = await _queue.ReadAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    await HandleAsync(next).ConfigureAwait(false);
                    seatless.Check();
                }
                finally
                {
                    // The room of a request is given back also when its handling threw, or each fault would shrink that client's budget for good.
                    if (next is RequestReceived done)
                    {
                        done.Client.Handled(done);
                    }
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (++_faults <= 5)
            {
                LoggedFaults.Error(exception, "The lobby failed");
            }
            else
            {
                GameLog.Error("The lobby failed again ({0})", exception.GetType().Name);
                LoggedFaults.Mark(exception);
            }

            throw;
        }
        finally
        {
            seatless.Stop();
        }

        return _start;
    }

    /// <summary>Tells every attached client something outside the loop.</summary>
    /// <remarks>
    /// <para>Purpose: A start that failed to build must tell the players why they are still in the lobby.</para>
    /// <para>When to use: While the loop is not running, after <see cref="RunAsync"/> returned a start and before <see cref="Reopen"/> and a new <see cref="RunAsync"/>. The clients are read without the loop.</para>
    /// <para>Expected outcome: Each client has the message queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    public void Tell(HostMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        foreach (ClientConnection client in _clients)
        {
            client.Send(message);
        }
    }

    /// <summary>Takes the lobby back after a start that could not be carried out.</summary>
    /// <remarks>
    /// <para>Purpose: A match that fails to build must leave the players where they were. The queue was never closed, so the events that arrived meanwhile wait for the loop.</para>
    /// <para>When to use: After <see cref="RunAsync"/> returned a start and before <see cref="Seal"/>. Then call <see cref="RunAsync"/> again.</para>
    /// <para>Expected outcome: The checked start is forgotten and the lobby runs again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reopen() => _start = null;

    /// <summary>Closes the lobby's queue and says what was left in it.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the lobby for good once the match is built. A client that attached late is listed and started. A drop is reported, so that the match's session can free the seat. Any other request is ignored and its room is given back.</para>
    /// <para>When to use: Once, after <see cref="RunAsync"/> returned the start, and after the match's session holds the attach event of every client.</para>
    /// <para>Expected outcome: The clients that are attached, and the clients whose drop or leave was still waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClientSeal Seal()
    {
        var dropped = new List<ClientConnection>();
        foreach (SessionEvent pending in _queue.CompleteAndDrain())
        {
            switch (pending)
            {
                case ClientAttached attached:
                    _clients.Add(attached.Client);
                    attached.Client.Start();
                    break;
                case ClientDropped gone:
                    dropped.Add(gone.Client);
                    break;
                case RequestReceived { Request: LeaveRequest } left:
                    dropped.Add(left.Client);
                    left.Client.Handled(left);
                    break;
                case RequestReceived ignored:
                    ignored.Client.Handled(ignored);
                    break;
            }
        }

        return new ClientSeal([.. _clients], dropped);
    }

    /// <summary>Takes over a connection that another session had.</summary>
    /// <remarks>
    /// <para>Purpose: After a match the same connections gather in a new lobby. The attach event is queued first, and only then does the connection post here, so that nothing of it arrives before it.</para>
    /// <para>When to use: By the hosted game, for each connection that it kept.</para>
    /// <para>Expected outcome: The client is told the lobby on the loop.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled.</para>
    /// </remarks>
    /// <param name="client">The connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    internal async Task AdoptAsync(ClientConnection client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        await QueueHandover.AdoptAsync(_queue, client, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Says goodbye to every client and lets go of them.</summary>
    /// <remarks>
    /// <para>Purpose: A lobby that ends without a match must not leave a client waiting.</para>
    /// <para>When to use: When the host closes before a match began.</para>
    /// <para>Expected outcome: The goodbye is out or two seconds have passed, and every client is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">Why the host ends the connections.</param>
    public async Task CloseClientsAsync(GoodbyeReason reason)
    {
        foreach (SessionEvent pending in _queue.CompleteAndDrain())
        {
            if (pending is ClientAttached attached)
            {
                // A client that attached too late for the loop was never started, and its goodbye would never be written.
                _clients.Add(attached.Client);
                attached.Client.Start();
            }
        }

        using var leaving = new CancellationTokenSource();
        await leaving.CancelAsync().ConfigureAwait(false);
        var goodbye = new Goodbye(reason);
        await Task.WhenAll(_clients.Select(async client =>
        {
            client.Send(goodbye);
            await client.FlushAsync(time, leaving.Token).ConfigureAwait(false);
            await client.DisposeAsync().ConfigureAwait(false);
        })).ConfigureAwait(false);
    }

    /// <summary>Tells whether a client may start the match and release and remove players.</summary>
    /// <remarks>
    /// <para>Purpose: On a dedicated host it is the player who signed in first among the connected players who hold a seat. Otherwise it is the host player's own client.</para>
    /// <para>When to use: By the request handlers and the state.</para>
    /// <para>Expected outcome: True for the person in control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public bool Controls(ClientConnection client)
    {
        if (!_table.Dedicated)
        {
            return client.IsLocal;
        }

        PlayerSnapshot? first = register.Players().Where(player => player.Connected && player.Seat is not null).OrderBy(player => player.Order).FirstOrDefault();
        return first is not null && first.Id == client.PlayerId;
    }

    /// <summary>Handles one event of the loop.</summary>
    /// <param name="sessionEvent">The event.</param>
    private async Task HandleAsync(SessionEvent sessionEvent)
    {
        switch (sessionEvent)
        {
            case ClientAttached attached:
                _clients.Add(attached.Client);
                attached.Client.Start();
                if (attached.Client.IsLocal && !_table.Dedicated && content.LocalSeat is { } seat && _table.SeatOf(attached.Client) is null)
                {
                    _table.Take(attached.Client, seat);
                }

                if (!_chat.History.IsEmpty)
                {
                    attached.Client.Send(new LobbyChatUpdate(true, _chat.History));
                }

                SendState();
                break;
            case LobbyDoorChanged door:
                _hostOpen = door.Open;
                SendState();
                break;
            case RequestReceived { Request: LeaveRequest } left:
                await DropAsync(left.Client).ConfigureAwait(false);
                break;
            case RequestReceived received:
                Handle(received.Client, received.Request);
                break;
            case ClientDropped dropped:
                await DropAsync(dropped.Client).ConfigureAwait(false);
                break;
            default:
                GameLog.Trace("The lobby ignored a {0}", sessionEvent.GetType().Name);
                break;
        }
    }

    /// <summary>Lets go of a client that left or dropped. A registered player keeps the seat as away.</summary>
    /// <param name="client">The client.</param>
    private async Task DropAsync(ClientConnection client)
    {
        if (!_clients.Remove(client))
        {
            return;
        }

        _table.ForgetLocal(client);
        _chat.Forget(client);
        await client.DisposeAsync().ConfigureAwait(false);
        SendState();
    }

    /// <summary>Answers a request and tells the clients when the lobby changed.</summary>
    /// <param name="client">The sender.</param>
    /// <param name="request">The request.</param>
    private void Handle(ClientConnection client, ClientMessage request)
    {
        if (request is ReplayTimelineRequest or ReplayTurnsRequest or ReplayStepRequest or ReplayBeatsRequest or ReplayBeatRequest)
        {
            // Every replay request is answered with its own number, so the client's read ends.
            ReplayRequests.Refuse(client, request, ReplayRequests.NotStarted);
            return;
        }

        bool host = client.IsLocal && !_table.Dedicated;
        RequestRejected? rejection = request switch
        {
            LobbyTakeSeatRequest take => _table.Take(client, take.Seat),
            LobbyLeaveSeatRequest => _table.Leave(client),
            LobbyHomeRequest home => _table.SetHome(client, home.Seat, home.HomeId, host),
            LobbyNameRequest name => _table.Rename(client, name.Name),
            LobbyChatRequest chat => Chat(client, chat),
            LobbyStartRequest start when Controls(client) => Start(start.Confirmed),
            ReleaseSeatRequest release when Controls(client) => Release(release.Seat),
            RemovePlayerRequest remove when Controls(client) => Remove(remove.Seat),
            LobbyStartRequest or ReleaseSeatRequest or RemovePlayerRequest => new RequestRejected(RejectionReason.NotHostSeat, "Only the person in control can do that."),
            LobbyMapRequest or LobbySeatKindRequest or LobbyCommanderRequest or LobbyOptionsRequest or LobbyOpenRequest when !host => new RequestRejected(RejectionReason.NotHostSeat, "Only the host player can change that."),
            LobbyMapRequest map => ChangeMap(map),
            LobbySeatKindRequest kind => _table.SetKind(kind.Seat, kind.Becomes, kind.Confirmed),
            LobbyCommanderRequest commander => _table.SetCommander(commander.Seat, commander.Name, commander.Model),
            LobbyOptionsRequest options => _table.SetSettings(options.Settings),
            LobbyOpenRequest open => Open(open.Open),
            _ => new RequestRejected(RejectionReason.NotInLobby, "The match has not started."),
        };
        if (rejection is not null)
        {
            GameLog.Debug("The lobby rejected a {0}: {1}", request.GetType().Name, rejection.Reason);
            client.Send(rejection);
            return;
        }

        if (request is not LobbyChatRequest)
        {
            SendState();
        }
    }

    /// <summary>Writes a chat line and sends it to everyone.</summary>
    /// <remarks>
    /// <para>Purpose: Chat travels apart from the lobby state.</para>
    /// <para>When to use: On a chat request.</para>
    /// <para>Expected outcome: Every client gets the line, or the sender gets a rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The writer.</param>
    /// <param name="chat">The request.</param>
    private RequestRejected? Chat(ClientConnection client, LobbyChatRequest chat)
    {
        RequestRejected? rejection = _chat.TryAdd(client, _table.NameOf(client), chat.Text, out LobbyChatLine? line);
        if (line is not null)
        {
            var update = new LobbyChatUpdate(false, [line]);
            _clients.ForEach(each => each.Send(update));
        }

        return rejection;
    }

    /// <summary>Changes the map to one that is installed.</summary>
    /// <param name="request">The request.</param>
    private RequestRejected? ChangeMap(LobbyMapRequest request) =>
        content.FindMap?.Invoke(request.MapId) is { } map
            ? _table.SetMap(map, request.Confirmed)
            : new RequestRejected(RejectionReason.LobbyRefused, "That map is not installed on the host.");

    /// <summary>Asks the host to open or close the door.</summary>
    /// <param name="open">True to open.</param>
    private RequestRejected? Open(bool open)
    {
        OpenRequested?.Invoke(open);
        return null;
    }

    /// <summary>Opens the seat of a player who is away.</summary>
    /// <param name="seat">The seat.</param>
    private RequestRejected? Release(SeatId seat)
    {
        if (register.HolderOf(seat) is not { } player)
        {
            return new RequestRejected(RejectionReason.NoSuchPlayer, $"No player holds {seat}.");
        }

        if (register.Players().Any(candidate => candidate.Id == player && candidate.Connected))
        {
            return new RequestRejected(RejectionReason.PlayerConnected, "That player is connected. Remove the player instead.");
        }

        _table.Evict(seat.Number);
        return null;
    }

    /// <summary>Opens the seat of a player and cuts the connection of a player who is there.</summary>
    /// <param name="seat">The seat.</param>
    private RequestRejected? Remove(SeatId seat)
    {
        if (register.HolderOf(seat) is not { } player)
        {
            return new RequestRejected(_table.HolderNames(seat.Number).Length > 0 ? RejectionReason.HostSeatKept : RejectionReason.NoSuchPlayer, _table.HolderNames(seat.Number).Length > 0 ? "The host's own seat cannot be removed." : $"No player holds {seat}.");
        }

        _table.Evict(seat.Number);
        _clients.FirstOrDefault(candidate => candidate.PlayerId == player)?.Retire(new Goodbye(GoodbyeReason.Removed));
        return null;
    }

    /// <summary>Starts the match when the checks pass.</summary>
    /// <param name="confirmed">Whether the sender confirmed that empty seats are left out.</param>
    private RequestRejected? Start(bool confirmed)
    {
        ImmutableArray<SeatView> views = _table.Views();
        StartCheckResult check = LobbyStartCheck.Check(views, _table.Dedicated, _table.Loaded);
        if (!check.CanStart)
        {
            return new RequestRejected(RejectionReason.LobbyRefused, "The match cannot start yet.");
        }

        if (check.NeedsConfirmation && !confirmed)
        {
            return new RequestRejected(RejectionReason.NeedsConfirmation, $"Seats {string.Join(", ", check.EmptySeats)} have no player and {(_table.Loaded ? "will follow their standing orders" : "will be left out")}.");
        }

        _start = LobbyStartCheck.Build(views, _table.Map.Id, _table.Settings, _table.Loaded) with { BattlesPicked = _table.BattlesPicked };
        return null;
    }

    /// <summary>Sends the lobby to every client.</summary>
    private void SendState()
    {
        ImmutableArray<SeatView> views = _table.Views();
        StartCheckResult check = LobbyStartCheck.Check(views, _table.Dedicated, _table.Loaded);
        ImmutableArray<LobbySeat> seats = [.. views.Select(ToSeat)];
        foreach (ClientConnection client in _clients)
        {
            client.Send(new LobbyStateUpdate(_table.Map.Id, seats, _table.Settings, _hostOpen, check.Reasons, check.CanStart, check.NeedsConfirmation, Controls(client), client.IsLocal && !_table.Dedicated, _table.Dedicated, _table.Loaded, _table.SeatOf(client)));
        }
    }

    /// <summary>Makes the row that clients see.</summary>
    /// <param name="view">The seat.</param>
    private static LobbySeat ToSeat(SeatView view) =>
        new(view.Number, view.Kind, view.Holder?.Name, view.Holder is null ? PlayerPresence.Open : view.Holder.Connected ? PlayerPresence.Connected : PlayerPresence.Away, view.HomeId, view.CommanderName, view.Model, view.FixedName is not null, view.HomeFixed, view.KnockedOut, view.Holder?.Person);
}
