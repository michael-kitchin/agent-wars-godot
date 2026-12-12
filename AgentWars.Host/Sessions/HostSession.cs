using System.Collections.Immutable;
using System.Threading.Channels;
using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>The host's loop: it owns the game state and runs every seat through ready, commit and resolve.</summary>
/// <remarks>
/// <para>Purpose: The only code that changes the game state, rolls dice and decides what a seat may see. Every seat is a peer. Only the kind of a seat matters: AI seats are consulted, and human seats can be claimed or vacant.</para>
/// <para>When to use: Make one for a match, attach clients with <see cref="AttachAsync"/> before or during <see cref="RunAsync"/>, and await <see cref="RunAsync"/>.</para>
/// <para>Expected outcome: The match plays its turns and each seated client receives its final view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSession
{
    /// <summary>The most events that may wait for the loop.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds memory when many clients post at once.</para>
    /// <para>When to use: When the event queue is made.</para>
    /// <para>Expected outcome: A client or consultation that posts to a full queue waits until the loop catches up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxQueuedEvents = 1024;

    /// <summary>The longest the host waits for each client to close at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Gives clients time to read their final view, because closing a socket with unread data can discard it.</para>
    /// <para>When to use: After a match that ended normally. A cancelled match does not wait.</para>
    /// <para>Expected outcome: Two seconds, shared by all clients, because they are flushed at the same time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan FlushLimit = TimeSpan.FromSeconds(2);

    /// <summary>The one queue of session events.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the loop the only code that touches the state, so nothing needs a lock.</para>
    /// <para>When to use: Clients, consultations and <see cref="AttachAsync"/> write to it. Only the loop and <see cref="CloseAsync"/> read it.</para>
    /// <para>Expected outcome: Bounded at <see cref="MaxQueuedEvents"/>, and closed when the match ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<SessionEvent> _events = Channel.CreateBounded<SessionEvent>(MaxQueuedEvents);

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Every rule about who must commit, be consulted or be shown loops over it.</para>
    /// <para>When to use: Never compare it with a fixed seat or count, so that any seat list works.</para>
    /// <para>Expected outcome: Two to four seats, fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeatList _seats;

    /// <summary>The number of turns to play.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the loop when to stop.</para>
    /// <para>When to use: Compared with the state's turn number, which is one past the limit at the end.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _turnLimit;

    /// <summary>The commander pool used for AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Gets orders for AI seats within a deadline, whatever a commander does.</para>
    /// <para>When to use: Once for each AI seat at the start of each turn.</para>
    /// <para>Expected outcome: One pool serves every AI seat, with consultations running at the same time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CommanderPool _commanders;

    /// <summary>The host's random source.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies every die roll, so a seed replays a match.</para>
    /// <para>When to use: Only turn resolution draws from it.</para>
    /// <para>Expected outcome: One draw for each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IRandomSource _random;

    /// <summary>Which client holds which seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ties each connection to a seat, so Ready and un-Ready never say which seat they are for.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Changes when a client claims a seat or drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeatClaims _claims;

    /// <summary>The attached clients.</summary>
    /// <remarks>
    /// <para>Purpose: Includes clients that have not claimed a seat, so the end of the match closes those too.</para>
    /// <para>When to use: From the loop only. A client is added when it attaches and removed when it drops.</para>
    /// <para>Expected outcome: Every client that still needs disposing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<ClientConnection> _clients = [];

    /// <summary>The running consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the end of the match wait for consultations that are still running.</para>
    /// <para>When to use: From the loop only. Finished ones are removed when a turn starts new ones.</para>
    /// <para>Expected outcome: This turn's consultations, and any of an earlier turn that had not quite finished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Task> _consultations = [];

    /// <summary>The whole game state, which only this loop may change.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the whole truth, including what no client may see in full.</para>
    /// <para>When to use: From the loop only. Never send it. Send a view made by <see cref="SeatViewProjection"/>.</para>
    /// <para>Expected outcome: An immutable value, replaced by each resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private GameState _state;

    /// <summary>The orders committed for the current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Records who is done planning, which decides when the turn can resolve.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Replaced by an empty one after each resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TurnCommitments _commitments = new();

    /// <summary>Set to 1 when the loop starts.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a second <see cref="RunAsync"/> an error, because the state and the queue are used up.</para>
    /// <para>When to use: Swapped atomically at the start of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: 0 before the run and 1 from then on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _started;

    /// <summary>Creates a session for a match.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the starting state and the claim rules for the seat list.</para>
    /// <para>When to use: Once for each match.</para>
    /// <para>Expected outcome: A session that has not started.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="turnLimit">The number of turns to play.</param>
    /// <param name="commanders">The commander pool for AI seats.</param>
    /// <param name="random">The host's random source.</param>
    /// <exception cref="ArgumentNullException">The seats, the commander pool or the random source is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The turn limit is below 1.</exception>
    public HostSession(SeatList seats, int turnLimit, CommanderPool commanders, IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(commanders);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfLessThan(turnLimit, 1);
        GameLog.Debug("Creating a session of {0} turns for {1} seats", turnLimit, seats.Seats.Length);
        _seats = seats;
        _turnLimit = turnLimit;
        _commanders = commanders;
        _random = random;
        _claims = new SeatClaims(seats);
        _state = StubScenario.CreateInitialState(seats);
    }

    /// <summary>Hands a client's transport to the session.</summary>
    /// <remarks>
    /// <para>Purpose: Posts the connection to the loop, which starts its reader and writer. If the session has already ended, the transport is disposed instead.</para>
    /// <para>When to use: For each client, before or while the session runs.</para>
    /// <para>Expected outcome: The client can claim a seat.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    /// <exception cref="ArgumentNullException">The transport is null.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled. The transport has been disposed.</exception>
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transport);
        GameLog.Debug("Attaching a client");
        var client = new ClientConnection(transport, PostAsync);
        bool attached = false;
        try
        {
            attached = await TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (!attached)
            {
                await client.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>Plays the match from the first turn to the last.</summary>
    /// <remarks>
    /// <para>Purpose: Reads events one at a time and resolves each turn when every seat has committed or is a vacant human seat. The first turn waits until every human seat has been claimed once. At the end each seated client gets its final view.</para>
    /// <para>When to use: Once for each session.</para>
    /// <para>Expected outcome: The final state. Clients are flushed and disposed before it returns.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="InvalidOperationException">The session has already run.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<GameState> RunAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Running a match of {0} turns for {1} seats", _turnLimit, _seats.Seats.Length);
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            throw new InvalidOperationException("The session has already run.");
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        TimeSpan flushLimit = TimeSpan.Zero;
        try
        {
            StartConsultations(stop.Token);
            while (_state.TurnNumber <= _turnLimit)
            {
                if (CanResolve())
                {
                    ResolveTurn(stop.Token);
                    continue;
                }

                await HandleAsync(await _events.Reader.ReadAsync(stop.Token).ConfigureAwait(false)).ConfigureAwait(false);
            }

            foreach ((SeatId seat, ClientConnection client) in _claims.Holders)
            {
                client.Send(new MatchEnded(SeatViewProjection.ProjectFor(_state, seat)));
            }

            GameLog.Info("Match ended after {0} turns", _turnLimit);
            flushLimit = FlushLimit;
            return _state;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Closing the clients below can make a player fail first and hide this cause, so log it here.
            GameLog.Error(exception, "The session failed on turn {0}", _state.TurnNumber);
            throw;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await CloseAsync(flushLimit).ConfigureAwait(false);
        }
    }

    /// <summary>Tells whether the current turn can resolve.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for every human seat to have joined once, then for each seat to commit or be a vacant human seat.</para>
    /// <para>When to use: Before the loop reads each event.</para>
    /// <para>Expected outcome: True when the turn may resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool CanResolve() =>
        _claims.EveryHumanSeatWasClaimed && _seats.Seats.All(seat => _commitments.HasCommitted(seat.Id) || _claims.IsVacant(seat));

    /// <summary>Resolves the turn and starts the next one.</summary>
    /// <remarks>
    /// <para>Purpose: Applies all committed orders with one die roll, then consults AI seats and sends new views.</para>
    /// <para>When to use: When <see cref="CanResolve"/> is true.</para>
    /// <para>Expected outcome: The state moves to the next turn. After the last turn no consultation starts and no view is sent, because the match-end message replaces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the new consultations when the match ends.</param>
    private void ResolveTurn(CancellationToken stop)
    {
        _state = TurnResolution.Resolve(_state, _commitments.Envelopes, _random);
        _commitments = new TurnCommitments();
        GameLog.Debug("Resolved to turn {0} with roll {1}", _state.TurnNumber, _state.LastRoll);
        if (_state.TurnNumber > _turnLimit)
        {
            return;
        }

        StartConsultations(stop);
        SendViews();
    }

    /// <summary>Starts one consultation for each AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets AI seats plan at the same time as each other and as the humans.</para>
    /// <para>When to use: At the start of each turn, including the first.</para>
    /// <para>Expected outcome: Each consultation posts its answer later. The tasks are kept so the end of the match can wait for them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Cancels the consultations.</param>
    private void StartConsultations(CancellationToken stop)
    {
        _consultations.RemoveAll(task => task.IsCompleted);
        _consultations.AddRange(_seats.Seats.Where(seat => seat.Kind == SeatKind.Ai)
            .Select(seat => ConsultAsync(SeatViewProjection.ProjectFor(_state, seat.Id), stop)));
    }

    /// <summary>Consults one commander and posts its answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a commander.</para>
    /// <para>When to use: Started by <see cref="StartConsultations"/>.</para>
    /// <para>Expected outcome: One settled event for the view's turn.</para>
    /// </remarks>
    /// <param name="view">The AI seat's view.</param>
    /// <param name="stop">Cancels the consultation.</param>
    /// <exception cref="OperationCanceledException">The match ended first. <see cref="CloseAsync"/> ignores it.</exception>
    private async Task ConsultAsync(SeatView view, CancellationToken stop)
    {
        OrderEnvelope envelope = await _commanders.ConsultAsync(view, stop).ConfigureAwait(false);
        await PostAsync(new ConsultationSettled(envelope)).ConfigureAwait(false);
    }

    /// <summary>Posts an event and logs it if the session has already ended.</summary>
    /// <remarks>
    /// <para>Purpose: Lets clients and consultations report without caring about the end.</para>
    /// <para>When to use: By client connections and consultations, which may finish after the match has ended.</para>
    /// <para>Expected outcome: The event is queued, or dropped with a trace line when the queue is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event to post.</param>
    private async Task PostAsync(SessionEvent sessionEvent)
    {
        if (!await TryPostAsync(sessionEvent, CancellationToken.None).ConfigureAwait(false))
        {
            GameLog.Trace("Dropped a late {0}", sessionEvent.GetType().Name);
        }
    }

    /// <summary>Writes an event to the queue, waiting for room.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for room instead of failing, and reports a closed queue instead of throwing.</para>
    /// <para>When to use: Through <see cref="PostAsync"/>, or directly when the caller must know whether the event was queued.</para>
    /// <para>Expected outcome: True when queued, false when the queue is closed.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event to post.</param>
    /// <param name="cancellationToken">Cancels the wait for room.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private async Task<bool> TryPostAsync(SessionEvent sessionEvent, CancellationToken cancellationToken)
    {
        while (await _events.Writer.WaitToWriteAsync(cancellationToken).ConfigureAwait(false))
        {
            if (_events.Writer.TryWrite(sessionEvent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Handles one event.</summary>
    /// <remarks>
    /// <para>Purpose: Sends each kind of event to the code that applies it.</para>
    /// <para>When to use: By the loop, one event at a time.</para>
    /// <para>Expected outcome: The event has been applied in full before the next one is read.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event to handle.</param>
    /// <exception cref="InvalidOperationException">The type is one the loop does not know, which means a type was added without a case here.</exception>
    private async Task HandleAsync(SessionEvent sessionEvent)
    {
        switch (sessionEvent)
        {
            case ClientAttached attached:
                _clients.Add(attached.Client);
                attached.Client.Start();
                break;
            case RequestReceived received:
                HandleRequest(received.Client, received.Request);
                break;
            case ClientDropped dropped:
                await DropAsync(dropped.Client).ConfigureAwait(false);
                break;
            case ConsultationSettled settled:
                CommitCommanderOrders(settled.Envelope);
                SendViews();
                break;
            default:
                throw new InvalidOperationException($"Unknown event {sessionEvent.GetType().Name}.");
        }
    }

    /// <summary>Frees a dropped client's seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat is vacant at once, and orders it already committed still count.</para>
    /// <para>When to use: When a client's reader reports that its connection ended.</para>
    /// <para>Expected outcome: The client is disposed, and if it held a seat, the remaining players see that seat as vacant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    private async Task DropAsync(ClientConnection client)
    {
        _clients.Remove(client);
        if (_claims.Release(client) is { } seat)
        {
            GameLog.Info("{0} is vacant", seat);
            SendViews();
        }

        await client.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Commits an AI seat's answer after checking it.</summary>
    /// <remarks>
    /// <para>Purpose: Illegal orders are logged and count as no orders, so a faulty commander cannot stop the match.</para>
    /// <para>When to use: When a consultation settles, including one that failed and is already empty.</para>
    /// <para>Expected outcome: The seat is Ready with legal orders or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="envelope">The commander's answer.</param>
    private void CommitCommanderOrders(OrderEnvelope envelope)
    {
        if (OrderGuards.FindProblem(_state, envelope) is { } problem)
        {
            GameLog.Info("The commander of {0} gave illegal orders on turn {1}, so they count as none: {2}", envelope.Seat, _state.TurnNumber, problem);
            envelope = OrderEnvelope.Empty(envelope.Seat, _state.TurnNumber);
        }

        _commitments.Commit(envelope);
    }

    /// <summary>Handles one request from a client.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the seat from the connection, then claims, commits or withdraws.</para>
    /// <para>When to use: For each request the loop reads.</para>
    /// <para>Expected outcome: An accepted request sends new views to every seated client. A rejection goes back only to the sender and changes nothing.</para>
    /// </remarks>
    /// <param name="client">The connection that sent the request.</param>
    /// <param name="request">The request.</param>
    /// <exception cref="InvalidOperationException">The type is one the loop does not know, which means a type was added without a case here.</exception>
    private void HandleRequest(ClientConnection client, ClientMessage request)
    {
        RequestRejected? rejection = (request, _claims.SeatOf(client)) switch
        {
            (ClaimSeatRequest claim, _) => Claim(client, claim.Seat),
            (_, null) => new RequestRejected(RejectionReason.NoSeat, "Claim a seat first."),
            (ReadyRequest ready, { } seat) => Commit(seat, ready),
            (UnreadyRequest unready, { } seat) => Withdraw(seat, unready),
            _ => throw new InvalidOperationException($"Unknown request {request.GetType().Name}."),
        };
        if (rejection is not null)
        {
            GameLog.Debug("Rejected a {0}: {1}", request.GetType().Name, rejection.Reason);
            client.Send(rejection);
            return;
        }

        SendViews();
    }

    /// <summary>Applies a claim.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a vacant human seat to the client.</para>
    /// <para>When to use: Called by <see cref="HandleRequest"/>.</para>
    /// <para>Expected outcome: Null when the client now holds the seat, or the rejection to send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The claiming client.</param>
    /// <param name="seat">The seat it asks for.</param>
    private RequestRejected? Claim(ClientConnection client, SeatId seat) =>
        _claims.TryClaim(client, seat) is { } reason ? new RequestRejected(reason, $"{seat} cannot be claimed.") : null;

    /// <summary>Applies a ready request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the turn and the orders, then commits them in place of any earlier ones.</para>
    /// <para>When to use: Called by <see cref="HandleRequest"/>.</para>
    /// <para>Expected outcome: Null when the orders are committed, or the rejection to send. A rejection leaves earlier orders in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the connection.</param>
    /// <param name="ready">The request.</param>
    private RequestRejected? Commit(SeatId seat, ReadyRequest ready)
    {
        if (ready.TurnNumber != _state.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        var envelope = new OrderEnvelope(seat, ready.TurnNumber, ready.Orders);
        if (OrderGuards.FindProblem(_state, envelope) is { } problem)
        {
            return new RequestRejected(RejectionReason.InvalidOrders, problem);
        }

        _commitments.Commit(envelope);
        return null;
    }

    /// <summary>Applies an unready request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the turn, then withdraws the seat's orders.</para>
    /// <para>When to use: Called by <see cref="HandleRequest"/>.</para>
    /// <para>Expected outcome: Null when the seat has no commitment any more, even if it had none before, or the rejection to send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the connection.</param>
    /// <param name="unready">The request.</param>
    private RequestRejected? Withdraw(SeatId seat, UnreadyRequest unready)
    {
        if (unready.TurnNumber != _state.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        _commitments.Withdraw(seat);
        return null;
    }

    /// <summary>Sends each seated client its own view.</summary>
    /// <remarks>
    /// <para>Purpose: Builds each view for one seat only, which is how fog is enforced.</para>
    /// <para>When to use: After every change that a player can see: a claim, a drop, a commitment, a withdrawal or a resolution.</para>
    /// <para>Expected outcome: Every client with a seat gets its own view and the public status of all seats. A client that reads slowly may get only the newest of several views. Clients without a seat get nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SendViews()
    {
        ImmutableArray<SeatStatus> statuses = [.. _seats.Seats.Select(seat => new SeatStatus(
            seat.Id, seat.Kind, seat.Nickname, _claims.IsVacant(seat) ? SeatPhase.Vacant : _commitments.HasCommitted(seat.Id) ? SeatPhase.Ready : SeatPhase.Planning))];
        foreach ((SeatId seat, ClientConnection client) in _claims.Holders)
        {
            client.Send(new SeatViewUpdate(SeatViewProjection.ProjectFor(_state, seat), statuses));
        }
    }

    /// <summary>Ends the session.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the queue, adopts clients that attached too late to be started, then flushes and disposes every client and waits for the consultations.</para>
    /// <para>When to use: Once, when the loop ends for any reason.</para>
    /// <para>Expected outcome: No client task or consultation of this session is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flushLimit">How long to wait for each client to close, or zero.</param>
    private async Task CloseAsync(TimeSpan flushLimit)
    {
        _events.Writer.TryComplete();
        while (_events.Reader.TryRead(out SessionEvent? pending))
        {
            if (pending is ClientAttached attached)
            {
                _clients.Add(attached.Client);
            }
        }

        await Task.WhenAll(_clients.Select(async client =>
        {
            await client.FlushAsync(flushLimit).ConfigureAwait(false);
            await client.DisposeAsync().ConfigureAwait(false);
        })).ConfigureAwait(false);
        await Task.WhenAll(_consultations).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
