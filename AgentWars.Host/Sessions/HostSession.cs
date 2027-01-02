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
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Recording;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Sessions.Clocks;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>The host's loop: it owns the game state and runs every seat through ready, commit and resolve.</summary>
/// <remarks>
/// <para>Purpose: The only code that changes the game state, rolls dice and decides what a seat may see. Every seat is a peer. Only the kind of a seat matters: AI seats are consulted, and human seats can be claimed or vacant.</para>
/// <para>When to use: Make one for a match, attach clients with <see cref="AttachAsync"/> before or during <see cref="RunAsync"/>, and await <see cref="RunAsync"/>.</para>
/// <para>Expected outcome: The match plays its turns and each seated client receives its final view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSession : IClientSink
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
    /// <para>Purpose: Lists every client, also those that have not claimed a seat, so the end of the match closes them all.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Set when the turn cycle exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ClientRoster _roster;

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

    /// <summary>Takes the connections after a normal end, or null to close them.</summary>
    private readonly Func<IReadOnlyList<ClientConnection>, Task>? _handback;

    /// <summary>What the goodbye says when the match is stopped before its end.</summary>
    private GoodbyeReason _stopReason;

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

    /// <summary>The pause that holds the match while it waits for a dropped player.</summary>
    /// <remarks>
    /// <para>Purpose: Decides each pass whether the match may go on.</para>
    /// <para>When to use: By the loop.</para>
    /// <para>Expected outcome: Made with the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Pausing.MatchPause _pause;

    /// <summary>Handles the requests of the clients.</summary>
    /// <remarks>
    /// <para>Purpose: Decides what each request from a client does.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: Fixed for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SessionRequests _requests;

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
        _handback = options.Handback;
        _stopReason = options.StopReason;
        _time = options.Time;
        Players = options.Players ?? new PlayerRegister();
        _claims = new SeatClaims(_seating, seat => match.State.Seats.Any(row => row.Id == seat && row.IsActive), Players);
        var control = new HostControl(options.HostSeat, options.Dedicated, Players, _seating);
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
        var optionRequests = new OptionRequests(match, control, _keeper);
        _broadcast = new SessionBroadcast(match, _claims, _observers, optionRequests);
        _seatRequests = new SeatRequests(match, _keeper);
        _commanderEvents = new CommanderEvents(roster, _consultations, match, _seatRequests, _keeper);
        Commanders = new CommanderControls(_queue, roster);
        var status = new CommanderStatusFeed(match, _claims, _observers, roster, options.Time, () => _queue.TryPostNow(new FeedWake()));
        if (options.Commanders.Board is { } statusBoard)
        {
            statusBoard.Changed = status.Wake;
        }

        _feed = new MessageFeed(match, _claims, _observers) { Live = new LiveFeeds(status, new PlayersFeed(match, new PlayersFeedParts { Claims = _claims, Observers = _observers, Players = Players, Control = control, Time = options.Time, Clients = () => _roster?.Clients ?? [], Handovers = () => _requests?.Handovers, Wake = () => _queue.TryPostNow(new FeedWake()) })) };
        var standIns = new StandIns.StandInSeats(new StandIns.StandInParts { Setup = options.StandIn, Match = match, Seating = _seating, Roster = roster, Keeper = _keeper, Consultations = _consultations, Battling = _battling, Claims = _claims, Commitments = () => _cycle!.Commitments });
        _pause = new Pausing.MatchPause(new Pausing.PauseParts { StandIns = standIns, Match = match, Seating = _seating, Claims = _claims, Control = control, Keeper = _keeper, Time = options.Time, Post = _queue.PostAsync });
        Opening = new TurnOpening(options.IsLoaded, () => match.Battles.Busy, () => match.State.Battle is not null, () => _consultations.Pending.Seats, match.IsActive);
        _consultations.MayAskNow = Opening.MayAskNow;
        Opening.Restored = match.State.TurnPlans;
        match.Adopt(match.State with { TurnPlans = null });
        Opening.ExpectTurn();
        _cycle = new TurnCycle(new TurnCycleParts { Opening = Opening, StandIns = standIns, Pause = _pause, Seating = _seating, Match = match, Claims = _claims, Observers = _observers, Broadcast = _broadcast, Feed = _feed, Consultations = _consultations, Keeper = _keeper, Battling = _battling, Offers = new BattleRequests(match, _claims, _observers, _keeper), TurnLimit = options.TurnLimit, WaitsForObserver = options.WaitsForObserver, Roster = roster, Control = control });
        _keeper.Plans = new TurnPlansSource(match, Opening, _consultations, () => _cycle.Commitments);
        _roster = new ClientRoster(_claims, _observers, _feed, _cycle, standIns);
        foreach (SeatId empty in options.EmptySeats)
        {
            // Nobody took the seat, so it follows its standing orders and the first turn does not wait for it.
            _claims.MarkClaimed(empty);
            _pause.Opened(empty);
        }
        _seatless = new SeatlessRelease(client => _claims.SeatOf(client) is not null, () => _roster.Clients, options.Time, () => _queue.TryPostNow(new FeedWake()));
        _requests = new SessionRequests(new SessionRequestsParts { Match = match, Claims = _claims, Observers = _observers, Broadcast = _broadcast, Options = optionRequests, Seats = _seatRequests, Cycle = _cycle }) { StandIns = standIns, Handovers = new SeatHandovers(match, _claims, _seating, _keeper, options.IsLoaded), Control = control, Replays = new ReplayRequests(store, match, _claims, _observers, _keeper.Sights, _queue.PostAsync), Pause = _pause, Players = new PlayerRequests(_claims, _observers, _feed, control, _pause) { Messages = new MessageRequests(match, _keeper) }, Clocks = new HostClocks(new ClockParts { Match = match, Claims = _claims, Observers = _observers, Cycle = _cycle, Offers = _cycle.Offers, Time = options.Time, Post = _queue.PostAsync }) };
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
    /// <param name="playerId">The ID that the register gave the player who signed in on this connection, or null for a connection that did not sign in. A seat that the player takes is kept for them, and a rejoin takes it back.</param>
    /// <exception cref="ArgumentNullException">The transport is null.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled. The transport has been disposed.</exception>
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        GameLog.Debug("Attaching a client");
        bool attached = false;
        try
        {
            attached = await ((IClientSink)this).TryAttachAsync(transport, cancellationToken, local, playerId).ConfigureAwait(false);
        }
        finally
        {
            if (!attached)
            {
                await transport.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    async Task<bool> IClientSink.TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local, string? playerId)
    {
        ArgumentNullException.ThrowIfNull(transport);
        var client = new ClientConnection(transport, _queue, _time) { IsLocal = local, PlayerId = playerId };
        return await _queue.TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false);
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
                MatchState shown = await new FinishedMatchServing { Match = _match, Queue = _queue, Requests = _requests, Cycle = _cycle, Claims = _claims, Observers = _observers, Feed = _feed, Broadcast = _broadcast }.ServeAsync(HandleAsync, stop.Token).ConfigureAwait(false);
                endedNormally = true;
                return shown;
            }

            await StartRecording.WriteAsync(_keeper, _match, _isLoaded, _fullDetail, _handed, stop.Token).ConfigureAwait(false);
            DiplomacyLog.Options(_match.State);
            BattleLog.Options(_match.State);
            _cycle.StartConsultations(stop.Token);
            while (!_match.IsEnded || _cycle.AwaitsRecording)
            {
                // A battle whose parties all commit at once, as between scripted seats in the console, plays beat after beat without reading an event, so the loop checks for the stop itself.
                stop.Token.ThrowIfCancellationRequested();
                _seatOpen = _claims.AnyOpen(Players);
                _seatless.Check();
                // A match that plays faster than the disk writes would run far ahead of its file, and lose those turns if the program stopped.
                await _store.WaitForRoomAsync(stop.Token).ConfigureAwait(false);
                if (_pause.Reconcile())
                {
                    _cycle.SendViews();
                }

                _requests.Clocks.Reconcile();
                if (_cycle.Resume(stop.Token))
                {
                    continue;
                }

                if (_cycle.CanResolve())
                {
                    _cycle.ResolveTurn(stop.Token);
                    continue;
                }

                SessionEvent next = await _queue.ReadAsync(stop.Token).ConfigureAwait(false);
                await HandleAsync(next).ConfigureAwait(false);
                _feed.FlushLive();
                if (next is RequestReceived done)
                {
                    done.Client.Handled(done);
                }
            }

            _feed.Flush();
            _feed.Live?.Final();
            _broadcast.SendEnd();
            GameLog.Info("Match ended on turn {0}", _match.State.TurnNumber);
            endedNormally = true;
            return _match.State;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Closing the clients below can make a player fail first and hide this cause, so log it here.
            _stopReason = GoodbyeReason.HostFailed;
            LoggedFaults.Error(exception, "The session failed on turn {0}", _match.State.TurnNumber);
            throw;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            _feed.Live?.Stop();
            _seatless.Stop();
            await SessionClosing.CloseAsync(_queue, _roster.Clients, _time, _consultations, _battling, new SessionEnd(endedNormally, cancellationToken, _handback, _stopReason)).ConfigureAwait(false);
        }
    }

    /// <summary>The queue of the session's events.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted game hands its connections to the session by posting their attach events here and then pointing each connection at this queue.</para>
    /// <para>When to use: Only by the hosted game, before the session runs.</para>
    /// <para>Expected outcome: The queue that the loop reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal SessionQueue Queue => _queue;

    /// <summary>Gets the map of the match, for the reads of the recorded steps.</summary>
    internal GameMap Map => _match.Map;

    /// <summary>Tells whether a new player could take a seat now.</summary>
    /// <remarks>
    /// <para>Purpose: The gate refuses a new player when every seat is taken, and it runs on another thread than the loop, so the loop publishes the answer after each pass.</para>
    /// <para>When to use: By the gate's seat check, from any thread.</para>
    /// <para>Expected outcome: True until the loop first says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnySeatOpen => _seatOpen;

    /// <summary>The answer of <see cref="AnySeatOpen"/>.</summary>
    private volatile bool _seatOpen = true;

    /// <summary>Lets go of a signed-in client that holds no seat for two minutes.</summary>
    private readonly SeatlessRelease _seatless;

    /// <summary>The players who signed in to this session.</summary>
    /// <remarks>
    /// <para>Purpose: The gate signs players in to this register, and the session keeps their seats in it.</para>
    /// <para>When to use: Give it to the gate of the host that listens for this session.</para>
    /// <para>Expected outcome: The register of the options when they gave one, and otherwise one of the session's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerRegister Players { get; }

    /// <summary>What a client calls to start and stop the commanders and to change one.</summary>
    /// <remarks>
    /// <para>Purpose: Every call posts a command to the loop.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: The calls never block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderControls Commanders { get; }

    /// <summary>How the consultations of the turn relate to the battles that open it: the loop reads which consultation answers still count, and tests read the gate and the number of times planning opened.</summary>
    internal TurnOpening Opening { get; }

    /// <summary>How many talks of the turn's round have not ended, for tests that stop the round, from any thread.</summary>
    internal int StillTalking => _consultations.StillTalking;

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
                _roster.Attach(attached.Client);
                _requests.Clocks.SendCurrent(attached.Client);
                break;
            case FeedWake:
                _feed.Live?.Woken();
                break;
            case ReplayAnswered answered:
                _requests.Replays.Send(answered);
                break;
            case ClockElapsed elapsed:
                _requests.Clocks.Take(elapsed);
                _pause.Take(elapsed);
                break;
            case RequestReceived { Request: LeaveRequest } left:
                // The player leaves on purpose, so the seat is vacant at once with no wait for a heartbeat. The token stays valid.
                await _roster.DropAsync(left.Client).ConfigureAwait(false);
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
                await _roster.DropAsync(dropped.Client).ConfigureAwait(false);
                break;
            case ConsultationSettled or CommanderCancelRequested:
                // While the turn is held, or its consultations wait for a battle that a human started, an answer was made on an older state and counts for nothing.
                if (!_cycle.Held && !Opening.Due && _consultations.Take(sessionEvent) is { } plan)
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
}
