using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Commanders;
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
    /// <summary>The clock of the limits at the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test reach a limit without waiting for it.</para>
    /// <para>When to use: When the clients are flushed.</para>
    /// <para>Expected outcome: The clock from the session's options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TimeProvider _time;

    /// <summary>The one queue of session events.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the loop the only code that touches the state, so nothing needs a lock.</para>
    /// <para>When to use: Clients, consultations and the controls write to it. Only the loop and <see cref="CloseAsync"/> read it.</para>
    /// <para>Expected outcome: Bounded, and closed when the match ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionQueue _queue = new();

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Every rule about who must commit, be consulted or be shown loops over it.</para>
    /// <para>When to use: Never compare it with a fixed seat or count, so that any seat list works.</para>
    /// <para>Expected outcome: Two to six seats, fixed for the match.</para>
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

    /// <summary>Applies the commands that change how the commanders plan.</summary>
    /// <remarks>
    /// <para>Purpose: Start, Stop and a change of a commander run on the loop.</para>
    /// <para>When to use: For each commander command.</para>
    /// <para>Expected outcome: One handler for all of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CommanderEvents _commanderEvents;

    /// <summary>The consultations of the AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Starts each turn's consultations and lets the end of the match wait for those still running.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: One for the whole session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly AiConsultations _consultations;

    /// <summary>The match: its map, its whole state and its random sources.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the whole truth, including what no client may see in full, and is the only code that changes it.</para>
    /// <para>When to use: From the loop only. Never send its state. Send a view made by <see cref="HostedMatch.ViewFor"/>.</para>
    /// <para>Expected outcome: One match for the whole session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HostedMatch _match;

    /// <summary>Keeps the opening state and the state after each resolved turn.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the match to its file without making the loop wait. Player edits during a turn are stored with the next resolved turn, so a crash loses at most the current turn.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: One store call for the opening and one for each resolved turn, the last included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IMatchStore _store;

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

    /// <summary>The observing clients.</summary>
    /// <remarks>
    /// <para>Purpose: Tells who watches, what each looks at and what each asked for.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Empty until a client observes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Observers _observers = new();

    /// <summary>Whether the match waits for an observer while no human plays.</summary>
    /// <remarks>
    /// <para>Purpose: The client's own matches use it, and the console runner does not.</para>
    /// <para>When to use: By <see cref="ObserversAllow"/>.</para>
    /// <para>Expected outcome: Fixed at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly bool _waitsForObserver;

    /// <summary>Sends views, playbacks and the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Decides what each client receives.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionBroadcast _broadcast;

    /// <summary>Answers the requests of observers.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the rules for observing out of the loop.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ObserverRequests _observerRequests;

    /// <summary>Answers the edits and the Ready of players, and commits the plans of commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the checks of both out of the loop.</para>
    /// <para>When to use: Only the loop calls it, with the commitments of the turn.</para>
    /// <para>Expected outcome: A rejection or null for each request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeatRequests _seatRequests;

    /// <summary>Answers the requests that write and cancel messages.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the checks of those requests out of the loop.</para>
    /// <para>When to use: Only the loop calls it.</para>
    /// <para>Expected outcome: A rejection or null for each request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MessageRequests _messageRequests;

    /// <summary>Answers the requests to change the options.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the rule that only the holder of the host seat changes them.</para>
    /// <para>When to use: Only the loop calls it.</para>
    /// <para>Expected outcome: A rejection, or null when the options changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly OptionRequests _optionRequests;

    /// <summary>Answers the requests to change the victory rule, the turn limit and the bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the rule that only the host seat, or the local observer of a match with no human seat, changes them, with the same right as the options.</para>
    /// <para>When to use: Only the loop calls it.</para>
    /// <para>Expected outcome: A rejection, or null when the rules changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly RuleRequests _ruleRequests;

    /// <summary>Sends each client the messages it may read.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each client has had, so it gets its history once and then only what is new.</para>
    /// <para>When to use: Only the loop calls it, after every send of views.</para>
    /// <para>Expected outcome: Every client with a role has its messages up to date.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MessageFeed _feed;

    /// <summary>Creates a session for a match that is already set up.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the claim rules for the seat list around a match and the store that keeps its turns. A test may start from a prepared state, such as one with a seat already knocked out.</para>
    /// <para>When to use: From <see cref="Runner.MatchRunner.CreateSession"/> and from tests.</para>
    /// <para>Expected outcome: A session that has not started.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="options">The turn limit, the seats that models lead and whether the match waits for an observer.</param>
    /// <param name="commanders">The commander pool for AI seats.</param>
    /// <param name="match">The match to play.</param>
    /// <param name="store">Keeps the opening state and the state after each resolved turn.</param>
    /// <exception cref="ArgumentNullException">The seats, the options, the commander pool, the match or the store is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The turn limit is below 1.</exception>
    internal HostSession(SeatList seats, SessionOptions options, CommanderPool commanders, HostedMatch match, IMatchStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(commanders);
        ArgumentNullException.ThrowIfNull(match);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.TurnLimit, 1, nameof(options));
        GameLog.Debug("Creating a session of {0} turns for {1} seats", options.TurnLimit, seats.Seats.Length);
        _seats = seats;
        _turnLimit = options.TurnLimit;
        _time = options.Time;
        _claims = new SeatClaims(seats);
        _match = match;
        var roster = new CommanderRoster(options.ModelSeats, options.Commanders.Setups, options.Commanders.Calls, options.Commanders.Mode, options.Commanders.PlanningOn, options.Commanders.Board);
        match.SetLedSeats(roster.LedSeats);
        _consultations = new AiConsultations(commanders, match, _queue.PostAsync, roster, options.Time);
        _waitsForObserver = options.WaitsForObserver;
        _optionRequests = new OptionRequests(match, options.HostSeat);
        _ruleRequests = new RuleRequests(match, _optionRequests);
        _broadcast = new SessionBroadcast(match, _claims, _observers, _optionRequests);
        _observerRequests = new ObserverRequests(match, _observers, _broadcast);
        _seatRequests = new SeatRequests(match);
        _commanderEvents = new CommanderEvents(roster, _consultations, match, _seatRequests);
        Commanders = new CommanderControls(_queue, roster);
        _messageRequests = new MessageRequests(match);
        _feed = new MessageFeed(match, _claims, _observers);
    }

    /// <summary>Hands a client's transport to the session.</summary>
    /// <remarks>
    /// <para>Purpose: Posts the connection to the loop, which starts its reader and writer. If the session has already ended, the transport is disposed instead.</para>
    /// <para>When to use: For each client, before or while the session runs.</para>
    /// <para>Expected outcome: The client can claim a seat.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="cancellationToken">Cancels the wait for room in the queue.</param>
    /// <param name="local">True only for the connection that the host's own process made. With no human seat its observer may change the options.</param>
    /// <exception cref="ArgumentNullException">The transport is null.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled. The transport has been disposed.</exception>
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false)
    {
        ArgumentNullException.ThrowIfNull(transport);
        GameLog.Debug("Attaching a client");
        var client = new ClientConnection(transport, _queue.PostAsync) { IsLocal = local };
        bool attached = false;
        try
        {
            attached = await _queue.TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false);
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
    /// <para>Expected outcome: The final state, which is an ended match. Clients are flushed and disposed before it returns.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the match early.</param>
    /// <exception cref="InvalidOperationException">The session has already run.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<MatchState> RunAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Running a match of {0} turns for {1} seats", _turnLimit, _seats.Seats.Length);
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            throw new InvalidOperationException("The session has already run.");
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bool endedNormally = false;
        try
        {
            _store.Store(_match.State);
            DiplomacyLog.Options(_match.State);
            _consultations.Start(_seats, stop.Token);
            while (!_match.IsEnded)
            {
                if (CanResolve())
                {
                    ResolveTurn(stop.Token);
                    continue;
                }

                await HandleAsync(await _queue.ReadAsync(stop.Token).ConfigureAwait(false)).ConfigureAwait(false);
            }

            _feed.Flush();
            _broadcast.SendEnd();
            GameLog.Info("Match ended on turn {0}", _match.State.TurnNumber);
            endedNormally = true;
            return _match.State;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Closing the clients below can make a player fail first and hide this cause, so log it here.
            GameLog.Error(exception, "The session failed on turn {0}", _match.State.TurnNumber);
            throw;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await CloseAsync(endedNormally).ConfigureAwait(false);
        }
    }

    /// <summary>Tells whether the current turn can resolve.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for every human seat to have joined once, then for each seat to commit, be a vacant human seat or be knocked out.</para>
    /// <para>When to use: Before the loop reads each event.</para>
    /// <para>Expected outcome: True when the turn may resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool CanResolve() =>
        _claims.EveryHumanSeatWasClaimed
        && _seats.Seats.All(seat => _commitments.HasCommitted(seat.Id) || _claims.IsVacant(seat) || !_match.IsActive(seat.Id))
        && ObserversAllow();

    /// <summary>Tells whether the observers let the turn resolve.</summary>
    /// <remarks>
    /// <para>Purpose: While a human seat is playing, observers do not matter. With none playing and an observer watching, the turn waits until every observer has asked for it. With none playing and no observer, a match that waits for an observer waits, and any other runs on.</para>
    /// <para>When to use: By <see cref="CanResolve"/>.</para>
    /// <para>Expected outcome: True when the turn may resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool ObserversAllow() =>
        AnyHumanPlays() || (_observers.Count == 0 ? !_waitsForObserver : _observers.AllAskedFor(_match.State.TurnNumber));

    /// <summary>Tells whether any human seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Observing is allowed only when none is, and a vacant human seat counts as playing.</para>
    /// <para>When to use: By <see cref="ObserversAllow"/> and the observe request.</para>
    /// <para>Expected outcome: True when some human seat has not been knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool AnyHumanPlays() => _seats.Seats.Any(seat => seat.Kind == SeatKind.Human && _match.IsActive(seat.Id));

    /// <summary>Resolves the turn and starts the next one.</summary>
    /// <remarks>
    /// <para>Purpose: Resolves the turn with all committed moves, ends the match at the turn limit, then consults AI seats and sends new views.</para>
    /// <para>When to use: When <see cref="CanResolve"/> is true.</para>
    /// <para>Expected outcome: The state moves to the next turn. After the last turn no consultation starts and no view is sent, because the match-end message replaces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stop">Ends the new consultations when the match ends.</param>
    private void ResolveTurn(CancellationToken stop)
    {
        _match.Resolve(_commitments.Orders);
        _commitments = new TurnCommitments();
        _observers.DropOutSeats(_match.IsActive);
        _broadcast.SendPlaybacks();
        if (!_match.IsEnded && _match.State.TurnNumber > _turnLimit)
        {
            _match.EndByHost();
        }

        _store.Store(_match.State);
        DiplomacyLog.Counts(_match.State);
        GameLog.Debug("Resolved to turn {0}", _match.State.TurnNumber);
        if (_match.IsEnded)
        {
            return;
        }

        _consultations.Start(_seats, stop);
        SendViews();
    }

    /// <summary>What a client calls to start and stop the commanders and to change one.</summary>
    /// <remarks>
    /// <para>Purpose: Every call posts a command to the loop.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: The calls never block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderControls Commanders { get; }

    /// <summary>Stops one commander's consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The Stop of one AI seat's commander. The seat's standing orders run and the others' calls go on.</para>
    /// <para>When to use: By the host's own code, from any thread.</para>
    /// <para>Expected outcome: The request is queued and the loop applies it. A seat with nothing running is left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat whose commander stops.</param>
    internal Task CancelCommanderAsync(SeatId seat) => _consultations.CancelAsync(seat);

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
            case ConsultationSettled or CommanderCancelRequested:
                if (_consultations.Take(sessionEvent) is { } plan)
                {
                    _seatRequests.CommitPlan(plan, _commitments);
                    SendViews();
                }

                break;
            case CommanderCommand command:
                if (_commanderEvents.Handle(command, _commitments))
                {
                    SendViews();
                }

                break;
            case TalkRoundSettled talked:
                if (_consultations.Settle(talked))
                {
                    SendViews();
                }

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
        _observers.Remove(client);
        _feed.Forget(client);
        if (_claims.Release(client) is { } seat)
        {
            GameLog.Info("{0} is vacant", seat);
            SendViews();
        }

        await client.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Tells whether a connection is the host's own observer.</summary>
    /// <remarks>
    /// <para>Purpose: With no human seat the local observer counts as the host for the options.</para>
    /// <para>When to use: When a change of options arrives or a view is made.</para>
    /// <para>Expected outcome: True for a local connection that observes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The connection.</param>
    private bool IsLocalObserver(ClientConnection client) => client.IsLocal && _observers.Contains(client);

    /// <summary>Handles one request from a client.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the seat from the connection, then claims, edits, commits or withdraws.</para>
    /// <para>When to use: For each request the loop reads.</para>
    /// <para>Expected outcome: An accepted request sends new views to every seated client, except an edit that only its own seat hears about. A rejection goes back only to the sender. It changes nothing, except that a queue edit may apply in part: its seat then gets the rejection and after it a new view.</para>
    /// </remarks>
    /// <param name="client">The connection that sent the request.</param>
    /// <param name="request">The request.</param>
    /// <exception cref="InvalidOperationException">The type is one the loop does not know, which means a type was added without a case here.</exception>
    private void HandleRequest(ClientConnection client, ClientMessage request)
    {
        MatchState before = _match.State;
        RequestRejected? rejection = (request, _claims.SeatOf(client)) switch
        {
            (ObserveRequest observe, _) => _observerRequests.Observe(client, observe, AnyHumanPlays(), _claims.Statuses(_commitments)),
            (EditRequest, _) when _observers.Contains(client) => new RequestRejected(RejectionReason.ObserveRefused, "An observer gives no orders."),
            (StageMessageRequest or CancelMessageRequest, _) when _observers.Contains(client) => new RequestRejected(RejectionReason.ObserveRefused, "An observer writes no messages."),
            (ReadyRequest ready, _) when _observers.Contains(client) => _observerRequests.Ask(client, ready.TurnNumber, true),
            (UnreadyRequest unready, _) when _observers.Contains(client) => _observerRequests.Ask(client, unready.TurnNumber, false),
            (ChangeOptionsRequest change, var held) => _optionRequests.Change(held, IsLocalObserver(client), change),
            (ChangeRulesRequest rules, var held) => _ruleRequests.Change(held, IsLocalObserver(client), rules),
            (ClaimSeatRequest claim, _) => _claims.TryClaim(client, claim.Seat) is { } reason ? new RequestRejected(reason, $"{claim.Seat} cannot be claimed.") : null,
            (_, null) => new RequestRejected(RejectionReason.NoSeat, "Claim a seat first."),
            (EditRequest edit, { } seat) => _seatRequests.Edit(seat, edit, _commitments),
            (ReadyRequest ready, { } seat) => _seatRequests.Commit(seat, ready, _commitments),
            (UnreadyRequest unready, { } seat) => _seatRequests.Withdraw(seat, unready, _commitments),
            (StageMessageRequest stage, { } seat) => _messageRequests.Stage(seat, stage, _seatRequests.IsReady(seat, _commitments)),
            (CancelMessageRequest cancel, { } seat) => _messageRequests.Cancel(seat, cancel, _seatRequests.IsReady(seat, _commitments)),
            _ => throw new InvalidOperationException($"Unknown request {request.GetType().Name}."),
        };
        if (rejection is not null)
        {
            GameLog.Debug("Rejected a {0}: {1}", request.GetType().Name, rejection.Reason);
            client.Send(rejection);
            if (!ReferenceEquals(before, _match.State) && _claims.SeatOf(client) is { } partlyApplied)
            {
                // A queue edit keeps the entries that fit and refuses the rest, so the seat must see the queue it now has.
                client.Send(_broadcast.SeatView(partlyApplied, _claims.Statuses(_commitments)));
            }

            return;
        }

        if ((request is EditRequest { Edit: not DismissMercenaryEdit } || MessageRequests.IsMessageRequest(request)) && _claims.SeatOf(client) is { } editor)
        {
            // Only a dismissal changes what other seats may see, so any other edit answers its own seat alone.
            client.Send(_broadcast.SeatView(editor, _claims.Statuses(_commitments)));
            return;
        }

        SendViews();
    }

    /// <summary>Sends each client its own view.</summary>
    /// <remarks>
    /// <para>Purpose: Seated clients get a seat view and observers an observer view, each built for one seat or for every side only, which is how fog is enforced.</para>
    /// <para>When to use: After every change that other players can see: a claim, a drop, a commitment, a withdrawal, a dismissal or a resolution.</para>
    /// <para>Expected outcome: Every client with a role gets its own view and the public status of all seats. A client that reads slowly may get only the newest of several seat views. Clients with no role get nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SendViews()
    {
        _broadcast.SendViews(_claims.Statuses(_commitments));
        _feed.Flush();
    }

    /// <summary>Ends the session.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the queue, adopts clients that attached too late to be started, then flushes every client after a normal end, disposes them all and waits for the consultations.</para>
    /// <para>When to use: Once, when the loop ends for any reason.</para>
    /// <para>Expected outcome: No client task or consultation of this session is left running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="endedNormally">Whether the match ended. A cancelled or failed one does not wait for its clients.</param>
    private async Task CloseAsync(bool endedNormally)
    {
        foreach (SessionEvent pending in _queue.CompleteAndDrain())
        {
            if (pending is ClientAttached attached)
            {
                _clients.Add(attached.Client);
            }
        }

        await Task.WhenAll(_clients.Select(async client =>
        {
            if (endedNormally)
            {
                await client.FlushAsync(_time).ConfigureAwait(false);
            }

            await client.DisposeAsync().ConfigureAwait(false);
        })).ConfigureAwait(false);
        await _consultations.WhenAllAsync().ConfigureAwait(false);
    }
}
