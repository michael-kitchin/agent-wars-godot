using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Recording;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.Battles;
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
    /// <para>When to use: Clients, consultations and the controls write to it. Only the loop and <see cref="SessionClosing.CloseAsync"/> read it.</para>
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
    private readonly SessionSeats _seating;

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

    /// <summary>Consults the model-led parties of battles.</summary>
    private readonly BattleConsultations _battling;

    /// <summary>The match: its map, its whole state and its random sources.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the whole truth, including what no client may see in full, and is the only code that changes it.</para>
    /// <para>When to use: From the loop only. Never send its state. Send a view made by <see cref="HostedMatch.ViewFor"/>.</para>
    /// <para>Expected outcome: One match for the whole session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HostedMatch _match;

    /// <summary>Keeps the state after each resolved turn.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the opening state when the loop starts.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionKeeper _keeper;

    /// <summary>Where the match is written.</summary>
    /// <remarks>
    /// <para>Purpose: The loop waits here when its turns come faster than the disk takes them.</para>
    /// <para>When to use: Only to wait. Every write goes through <see cref="_keeper"/>.</para>
    /// <para>Expected outcome: The store of this match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IMatchStore _store;

    /// <summary>The last turn of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Names the turn limit in the log.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _turnLimit;

    /// <summary>Whether the match was over when it was loaded.</summary>
    /// <remarks>
    /// <para>Purpose: A finished match is shown and never played, written or consulted.</para>
    /// <para>When to use: Read once, at the start of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: False for a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly bool _finished;

    /// <summary>Whether the match came from a file, which the first record says.</summary>
    private readonly bool _isLoaded;

    /// <summary>Whether this run keeps full detail, which the first record says.</summary>
    private readonly bool _fullDetail;

    /// <summary>The seats that the load handed over, which the first record names.</summary>
    private readonly System.Collections.Immutable.ImmutableArray<SeatId> _handed;

    /// <summary>Sends views, playbacks and the end of the match to the clients.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the end of the match.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionBroadcast _broadcast;

    /// <summary>The turn's readiness rules, resolution and commitments.</summary>
    /// <remarks>
    /// <para>Purpose: Decides when the turn resolves and holds who is done planning.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TurnCycle _cycle;

    /// <summary>Handles the requests of the clients.</summary>
    /// <remarks>
    /// <para>Purpose: Decides what each request from a client does.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionRequests _requests;

    /// <summary>How the consultations of the turn relate to the battles that open it.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the loop which consultation answers still count.</para>
    /// <para>When to use: Read when a consultation settles.</para>
    /// <para>Expected outcome: The session's opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TurnOpening _opening;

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

    /// <summary>Answers the edits and the Ready of players, and commits the plans of commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the checks of both out of the loop.</para>
    /// <para>When to use: Only the loop calls it, with the commitments of the turn.</para>
    /// <para>Expected outcome: A rejection or null for each request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeatRequests _seatRequests;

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
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(commanders);
        ArgumentNullException.ThrowIfNull(match);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.TurnLimit, 1, nameof(options));
        GameLog.Debug("Creating a session of {0} turns for {1} seats", options.TurnLimit, seats.Seats.Length);
        _seating = new SessionSeats(seats);
        _turnLimit = options.TurnLimit;
        _finished = options.IsLoaded && match.IsEnded;
        _isLoaded = options.IsLoaded;
        _handed = options.HandedSeats;
        _time = options.Time;
        _claims = new SeatClaims(_seating, seat => match.State.Seats.Any(row => row.Id == seat && row.IsActive));
        _match = match;
        var roster = new CommanderRoster(options.ModelSeats, options.Commanders.Setups, options.Commanders.Calls, options.Commanders.Mode, options.Commanders.PlanningOn, options.Commanders.Board);
        match.SetLedSeats(roster.LedSeats);
        if (options.Commanders.Board is { } board)
        {
            match.CostOf = board.CostOf;
        }

        _consultations = new AiConsultations(commanders, match, _queue.PostAsync, roster, options.Time);
        _battling = new BattleConsultations(match, roster, _queue.PostAsync, CommanderPool.ModelDeadline, options.Time);
        _store = store;
        _keeper = new SessionKeeper(match, roster, _battling, store);
        SessionRecording.Attach(_keeper, roster, options.Detail);
        _fullDetail = options.Detail is not null;
        SessionRestore.Apply(match, roster, _battling);
        var optionRequests = new OptionRequests(match, options.HostSeat, _keeper);
        _broadcast = new SessionBroadcast(match, _claims, _observers, optionRequests);
        _seatRequests = new SeatRequests(match, _keeper);
        _commanderEvents = new CommanderEvents(roster, _consultations, match, _seatRequests, _keeper);
        Commanders = new CommanderControls(_queue, roster);
        _feed = new MessageFeed(match, _claims, _observers);
        _opening = new TurnOpening(options.IsLoaded, () => match.Battles.Busy, () => match.State.Battle is not null, () => _consultations.Pending.Seats, match.IsActive);
        _consultations.MayAskNow = _opening.MayAskNow;
        _opening.Restored = match.State.TurnPlans;
        match.Adopt(match.State with { TurnPlans = null });
        _opening.ExpectTurn();
        _cycle = new TurnCycle(new TurnCycleParts { Opening = _opening, Seating = _seating, Match = match, Claims = _claims, Observers = _observers, Broadcast = _broadcast, Feed = _feed, Consultations = _consultations, Keeper = _keeper, Battling = _battling, Offers = new BattleRequests(match, _claims, _observers, _keeper), TurnLimit = options.TurnLimit, WaitsForObserver = options.WaitsForObserver, Roster = roster });
        _keeper.Plans = new TurnPlansSource(match, _opening, _consultations, () => _cycle.Commitments);
        _requests = new SessionRequests(match, _claims, _observers, _broadcast, optionRequests, _seatRequests, _cycle) { Handovers = new SeatHandovers(match, _claims, _seating, optionRequests, _keeper, options.IsLoaded) };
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
        GameLog.Debug("Running a match of {0} turns for {1} seats", _turnLimit, _seating.Current.Seats.Length);
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            throw new InvalidOperationException("The session has already run.");
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bool endedNormally = false;
        try
        {
            if (_finished)
            {
                MatchState shown = await ServeFinishedAsync(stop.Token).ConfigureAwait(false);
                endedNormally = true;
                return shown;
            }

            RecordStart();
            DiplomacyLog.Options(_match.State);
            BattleLog.Options(_match.State);
            _cycle.StartConsultations(stop.Token);
            while (!_match.IsEnded)
            {
                // A battle whose parties all commit at once, as between scripted seats in the console, plays beat after beat without reading an event, so the loop checks for the stop itself.
                stop.Token.ThrowIfCancellationRequested();
                // A match that plays faster than the disk writes would run far ahead of its file, and lose those turns if the program stopped.
                await _store.WaitForRoomAsync(stop.Token).ConfigureAwait(false);
                if (_cycle.Resume(stop.Token))
                {
                    continue;
                }

                if (_cycle.CanResolve())
                {
                    _cycle.ResolveTurn(stop.Token);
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
            await SessionClosing.CloseAsync(_queue, _clients, _time, _consultations, _battling, endedNormally).ConfigureAwait(false);
        }
    }

    /// <summary>What a client calls to start and stop the commanders and to change one.</summary>
    /// <remarks>
    /// <para>Purpose: Every call posts a command to the loop.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: The calls never block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderControls Commanders { get; }

    /// <summary>How the consultations of the turn relate to the battles that open it, for tests.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the gate and the number of times planning opened.</para>
    /// <para>When to use: In tests only.</para>
    /// <para>Expected outcome: The session's opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal TurnOpening Opening => _opening;

    /// <summary>How many talks of the turn's round have not ended, for tests.</summary>
    /// <remarks>
    /// <para>Purpose: A stop keeps only the talks that had ended, so a test of that must know which had.</para>
    /// <para>When to use: In tests only, from any thread.</para>
    /// <para>Expected outcome: Zero when every talk has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal int StillTalking => _consultations.StillTalking;

    /// <summary>Shows the result of a match that was over when it was loaded.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the queue until one client has claimed a seat or asked to observe, sends it its view and the end of the match, and returns. Nothing is written and no consultation starts.</para>
    /// <para>When to use: By <see cref="RunAsync"/> for a finished loaded match.</para>
    /// <para>Expected outcome: The state of the match. Every other request is refused as stale, so nothing changes the match.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the session is stopped first.</para>
    /// </remarks>
    /// <param name="stop">Stops the wait.</param>
    private async Task<MatchState> ServeFinishedAsync(CancellationToken stop)
    {
        GameLog.Info("The loaded match is over on turn {0}, so it is only shown", _match.State.TurnNumber);
        foreach (MatchSeat seat in _match.State.Seats)
        {
            // As after the last turn of a played match, no seat is shown as planning.
            _cycle.Commitments.Commit(seat.Id, OrderSet.Empty);
        }

        while (true)
        {
            SessionEvent next = await _queue.ReadAsync(stop).ConfigureAwait(false);
            switch (next)
            {
                case RequestReceived { Request: ClaimSeatRequest or ObserveRequest } received:
                    _requests.Handle(received.Client, received.Request);
                    if (_claims.SeatOf(received.Client) is not null || _observers.Contains(received.Client))
                    {
                        _feed.Flush();
                        _broadcast.SendEnd();
                        return _match.State;
                    }

                    break;
                case RequestReceived refused:
                    refused.Client.Send(new RequestRejected(RejectionReason.StaleTurn, "The match is over."));
                    break;
                case ClientAttached or ClientDropped:
                    await HandleAsync(next).ConfigureAwait(false);
                    break;
                default:
                    // A command for a commander would start a consultation or write the file, and a finished match does neither.
                    GameLog.Debug("Ignored a {0}, because the match is over", next.GetType().Name);
                    break;
            }
        }
    }

    /// <summary>Writes the first step of the file: the start of a new match, or the load of a saved one.</summary>
    /// <remarks>
    /// <para>Purpose: Says which build and map wrote the file. A new match gets its first frame. A load gets a frame only when the load handed seats over, because only then did it change the state.</para>
    /// <para>When to use: Once, before the first consultation.</para>
    /// <para>Expected outcome: One <c>match_started</c> or <c>match_loaded</c> event in the first step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RecordStart()
    {
        var facts = new MatchStartedFacts(typeof(HostSession).Assembly.GetName().Version?.ToString() ?? "unknown", _match.Map.Profile.Id, _fullDetail, [.. _handed.Select(seat => seat.Number)]);
        var step = AgentWars.Core.Storage.Records.StepKey.Of(_match.State);
        _keeper.Recorder.Add(step, _isLoaded ? RecordTypes.MatchLoaded : RecordTypes.MatchStarted, null, facts);
        if (!_isLoaded || !_handed.IsEmpty)
        {
            _keeper.KeepStep();
            return;
        }

        _keeper.Keep();
    }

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
                MatchState before = _match.State;
                _requests.Handle(received.Client, received.Request);

                // A battle's start, its slot edits and its end come from requests and are written as they happen, and so is every change that a person or the host made.
                if (!ReferenceEquals(before, _match.State) && (before.Battle is not null || _match.State.Battle is not null))
                {
                    _keeper.Keep();
                }
                else
                {
                    _keeper.KeepIfChanged();
                }

                break;
            case ClientDropped dropped:
                await DropAsync(dropped.Client).ConfigureAwait(false);
                break;
            case ConsultationSettled or CommanderCancelRequested:
                // While the turn is held, or its consultations wait for a battle that a human started, an answer was made on an older state and counts for nothing.
                if (!_cycle.Held && !_opening.Due && _consultations.Take(sessionEvent) is { } plan)
                {
                    _seatRequests.CommitPlan(plan, _cycle.Commitments);
                    _cycle.SendViews();
                }

                break;
            case BattleConsultationSettled battled:
                _cycle.BattleConsulted(battled);
                break;
            case BattleTalkSettled battleTalked:
                if (_battling.Talked(battleTalked))
                {
                    _cycle.SendViews();
                }

                break;
            case CommanderCommand command:
                if (_commanderEvents.Handle(command, _cycle.Commitments))
                {
                    _cycle.SendViews();
                }

                // A change of a commander's model, effort or provider is part of what a load brings back.
                if (command is PlanningStarted)
                {
                    _battling.ResumePlanning();
                }

                if (command is CommanderChanged)
                {
                    _keeper.Keep();
                }
                else
                {
                    _keeper.KeepIfChanged();
                }

                break;
            case TalkRoundSettled talked:
                if (_consultations.Settle(talked))
                {
                    _cycle.SendViews();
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
            _cycle.SendViews();
        }

        await client.DisposeAsync().ConfigureAwait(false);
    }
}
