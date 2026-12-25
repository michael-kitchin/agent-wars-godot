using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>A client's side of the conversation with the host.</summary>
/// <remarks>
/// <para>Purpose: Reads the host's messages on the thread pool, pairs each view with the playback of the turn before it, and queues the result as updates that a screen takes one at a time without blocking. The requests of a player go out through its methods.</para>
/// <para>When to use: One for each connection. Poll <see cref="TryRead"/> from the screen's own thread, for example once each frame, and send requests from the same thread.</para>
/// <para>Expected outcome: The queue ends with <see cref="ConnectionClosed"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatClient : IAsyncDisposable
{
    /// <summary>The connection to the host.</summary>
    /// <remarks>
    /// <para>Purpose: The messages go in and out through it.</para>
    /// <para>When to use: By the methods of this class.</para>
    /// <para>Expected outcome: Open until disposed or closed by the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITransport<ClientMessage, HostMessage> _transport;

    /// <summary>The updates that are ready.</summary>
    /// <remarks>
    /// <para>Purpose: Hands updates from the reading loop to the screen's thread.</para>
    /// <para>When to use: Written by the reading loop and read by <see cref="TryRead"/>.</para>
    /// <para>Expected outcome: In the order the host sent them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<(ClientUpdate Update, int Bytes)> _updates = new();

    /// <summary>Counts what waits in the queue.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the reading loop when a screen falls far behind.</para>
    /// <para>When to use: By the reading loop and <see cref="TryRead"/>.</para>
    /// <para>Expected outcome: Holds at most 1,024 updates or 64 MiB before reading stops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly UpdateBacklog _backlog = new();

    /// <summary>Sees each update on the reading thread, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="RemoteConnection"/> note a seat's token and a goodbye even when the screen has not polled yet.</para>
    /// <para>When to use: Called once for each update, before it is queued.</para>
    /// <para>Expected outcome: Quick and never throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Action<ClientUpdate>? _tap;

    /// <summary>Stops the reading loop.</summary>
    /// <remarks>
    /// <para>Purpose: Disposing cancels the loop through it.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Cancelled once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The reading loop.</summary>
    /// <remarks>
    /// <para>Purpose: Disposing waits for it.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Completes when the connection closes or the client is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task _reading;

    /// <summary>The heartbeat of a connection over a network, or null for one inside the process.</summary>
    /// <remarks>
    /// <para>Purpose: Notices a host that has gone silent, and measures the round trip.</para>
    /// <para>When to use: Fed by the reading loop and run by its own task.</para>
    /// <para>Expected outcome: Null for a connection inside the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Heartbeat? _heartbeat;

    /// <summary>The heartbeat task.</summary>
    /// <remarks>
    /// <para>Purpose: Disposing waits for it.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: A completed task for a connection with no heartbeat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task _beating = Task.CompletedTask;

    /// <summary>How many messages of a host may be refused before the client stops listening.</summary>
    /// <remarks>
    /// <para>Purpose: A few oversized messages could be a fault, many are a hostile host.</para>
    /// <para>When to use: By the reading loop.</para>
    /// <para>Expected outcome: Sixteen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxRefusedMessages = 16;

    /// <summary>Whether <see cref="DisposeAsync"/> has run, so that a second call does nothing.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="RemoteConnection"/> disposes a client that was lost and again when it closes.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Zero until the first disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _disposed;

    /// <summary>Starts reading from a connection.</summary>
    /// <remarks>
    /// <para>Purpose: Takes over the connection and begins queueing updates.</para>
    /// <para>When to use: Once for each connection.</para>
    /// <para>Expected outcome: The client owns the transport and disposes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The client's end of the connection.</param>
    /// <param name="time">The clock of the heartbeat, or null for the system clock.</param>
    /// <param name="tap">Sees every update on the reading thread, or null.</param>
    public SeatClient(ITransport<ClientMessage, HostMessage> transport, TimeProvider? time = null, Action<ClientUpdate>? tap = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        _transport = transport;
        _tap = tap;
        Lobby = new LobbyRequests(SendAsync);
        Controls = new HostControls(SendAsync);
        Replay = new ReplayAsks(SendAsync);
        if (transport.IsRemote)
        {
            _heartbeat = new Heartbeat(time ?? TimeProvider.System);
            _beating = Task.Run(() => _heartbeat.RunAsync(sequence => _ = SendAsync(new ClientPing(sequence)), () => _stop.Cancel(), () => transport.Progress, _stop.Token));
        }

        _reading = Task.Run(() => ReadAsync(_stop.Token));
    }

    /// <summary>The requests of the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a seat, picks a home, chats and starts the match, before there is one.</para>
    /// <para>When to use: While the stage is the lobby. A match refuses them.</para>
    /// <para>Expected outcome: Each request answers with an update or a rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyRequests Lobby { get; }

    /// <summary>The requests of the player in control.</summary>
    /// <remarks>
    /// <para>Purpose: Removes players, hands seats to an AI commander and answers what a drop asks.</para>
    /// <para>When to use: When the Players tab or the pause banner asks.</para>
    /// <para>Expected outcome: The host refuses a request from a player who is not in control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostControls Controls { get; }

    /// <summary>The requests of the replay.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for the turns of the match, or the beats of the open battle, and for one step of either.</para>
    /// <para>When to use: When the player turns replay on and steps through it.</para>
    /// <para>Expected outcome: The host answers every request with a replay message that carries its number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplayAsks Replay { get; }

    /// <summary>Completes when the client has stopped reading.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="RemoteConnection"/> notice a lost connection without polling.</para>
    /// <para>When to use: Await it. It never faults.</para>
    /// <para>Expected outcome: Completes after the host closed the connection, the heartbeat found it lost or the client was disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task Closed => _reading;

    /// <summary>The latest round trip to the host.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how good the connection is.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: Null for a connection inside the process, and until the host has answered a ping.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan? RoundTrip => _heartbeat?.RoundTrip;

    /// <summary>Takes the next update, if there is one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a screen poll without waiting.</para>
    /// <para>When to use: Once each frame, until it returns false.</para>
    /// <para>Expected outcome: True with the oldest update, or false when none is ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">Receives the update.</param>
    public bool TryRead(out ClientUpdate? update)
    {
        if (!_updates.TryDequeue(out (ClientUpdate Update, int Bytes) item))
        {
            update = null;
            return false;
        }

        _backlog.Removed(item.Bytes);
        update = item.Update;
        return true;
    }

    /// <summary>Asks to hold a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat is claimed before it plays.</para>
    /// <para>When to use: After the match starts.</para>
    /// <para>Expected outcome: A view, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public Task ClaimAsync(SeatId seat) => SendAsync(new ClaimSeatRequest(seat));

    /// <summary>Asks to observe.</summary>
    /// <remarks>
    /// <para>Purpose: Watches every side or one seat.</para>
    /// <para>When to use: When no human plays.</para>
    /// <para>Expected outcome: An observer view, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat to watch as, or null for every side.</param>
    public Task ObserveAsync(SeatId? viewAs) => SendAsync(new ObserveRequest(viewAs));

    /// <summary>Sends one edit.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the seat's standing orders, queues or hires.</para>
    /// <para>When to use: During planning, while not Ready.</para>
    /// <para>Expected outcome: A view, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that the edit is for.</param>
    /// <param name="edit">The edit.</param>
    public Task EditAsync(int turnNumber, SeatEdit edit) => SendAsync(new EditRequest(turnNumber, edit));

    /// <summary>Sends the edits of one change to many hexes, in as few requests as the rules allow.</summary>
    /// <remarks>
    /// <para>Purpose: A multi-hex build change costs the host one view for each request, so the edits go in batches (<see cref="EditRequests.Group"/>).</para>
    /// <para>When to use: During planning, while not Ready.</para>
    /// <para>Expected outcome: A view for each request, and a refusal for one with edits that could not apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that the edits are for.</param>
    /// <param name="edits">The edits, in order.</param>
    public async Task EditsAsync(int turnNumber, IReadOnlyList<SeatEdit> edits)
    {
        foreach (ClientMessage request in EditRequests.Group(turnNumber, edits))
        {
            await SendAsync(request).ConfigureAwait(false);
        }
    }

    /// <summary>Marks Ready with the orders, or asks for the turn as an observer.</summary>
    /// <remarks>
    /// <para>Purpose: Commits the seat's orders. An observer sends it with empty orders.</para>
    /// <para>When to use: When the player is done planning.</para>
    /// <para>Expected outcome: A view, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that the orders are for.</param>
    /// <param name="orders">The orders.</param>
    public Task ReadyAsync(int turnNumber, OrderSet orders) => SendAsync(new ReadyRequest(turnNumber, orders));

    /// <summary>Takes Ready back.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player change the plan again.</para>
    /// <para>When to use: After Ready, before the turn resolves.</para>
    /// <para>Expected outcome: A view, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    public Task UnreadyAsync(int turnNumber) => SendAsync(new UnreadyRequest(turnNumber));

    /// <summary>Writes a message that goes out when the turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: A player's message to one side, or to Public.</para>
    /// <para>When to use: While planning. A message to the same recipient replaces the earlier one.</para>
    /// <para>Expected outcome: A view, or a refusal that names the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="text">The text.</param>
    public Task StageMessageAsync(int turnNumber, SeatId? to, string text) => SendAsync(new StageMessageRequest(turnNumber, to, text));

    /// <summary>Takes back a message that has not gone out.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player change their mind.</para>
    /// <para>When to use: While planning.</para>
    /// <para>Expected outcome: A view. Nothing changes when there is no such message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    public Task CancelMessageAsync(int turnNumber, SeatId? to) => SendAsync(new CancelMessageRequest(turnNumber, to));

    /// <summary>Changes the options for messages and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host seat turn AI messages on or off and set each allowance for agreements, during the match.</para>
    /// <para>When to use: Only from the client that holds the host seat, which a view says with its flag for changing options.</para>
    /// <para>Expected outcome: Every client gets a new view, or the request is refused as not from the host seat or as invalid options.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="aiMessages">Whether AI commanders talk to each other.</param>
    /// <param name="agreements">The allowance for each kind of agreement.</param>
    /// <param name="sightCues">Whether sight cues are on, or null to keep the value.</param>
    /// <param name="humans">The options for several humans, or null to keep them.</param>
    /// <param name="battles">The battle options, or null to keep them.</param>
    public Task ChangeOptionsAsync(bool aiMessages, AgreementOptions agreements, bool? sightCues = null, HumanOptionValues? humans = null, BattleOptionValues? battles = null) =>
        SendAsync(new ChangeOptionsRequest(aiMessages, agreements, battles?.AiOnly, battles?.BeatLimit, battles?.WithHumans, sightCues) { TurnTimer = humans?.TurnTimer, PlayerDrops = humans?.PlayerDrops, PauseOnDisconnect = humans?.PauseOnDisconnect, HumanBeatLimit = battles?.HumanBeatLimit });

    /// <summary>Changes the victory rule, the turn limit and the bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host seat edit the rules while it plans a turn.</para>
    /// <para>When to use: Only from the client that holds the host seat, or the local observer of a match with no human, which a view says with its flag for changing options.</para>
    /// <para>Expected outcome: Every client gets a new view, or the request is refused as not from the host seat or as invalid options.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="rule">The victory rule.</param>
    /// <param name="turnLimit">The turn limit under the limit rule, otherwise ignored.</param>
    /// <param name="bonuses">The four bonus levels.</param>
    public Task ChangeRulesAsync(VictoryRule rule, int? turnLimit, MatchBonusLevels bonuses) => SendAsync(new ChangeRulesRequest(rule, turnLimit, bonuses));

    /// <summary>Answers a battle offer.</summary>
    /// <remarks>
    /// <para>Purpose: Fights one of the offered hexes, or declines them all, so that the match goes on.</para>
    /// <para>When to use: After a <see cref="BattleOffered"/>, always.</para>
    /// <para>Expected outcome: The battle opens, or the turn goes on, or the answer is refused.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn of the offer.</param>
    /// <param name="fight">The hex to fight, or null to decline.</param>
    public Task ChooseBattleAsync(int turnNumber, HexCell? fight) => SendAsync(new BattleChoiceRequest(turnNumber, fight));

    /// <summary>Marks the beat of the battle in progress as ready.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the beat resolve once every other party is ready. A party sends its orders with it, and an observer none.</para>
    /// <para>When to use: For the beat on screen.</para>
    /// <para>Expected outcome: The next beat arrives, or the request is refused. The host checks the orders as a whole.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="beat">The beat on screen.</param>
    /// <param name="orders">The party's orders for the beat, or null for none.</param>
    public Task ReadyBeatAsync(int beat, BeatOrders? orders = null) => SendAsync(new BeatReadyRequest(beat, orders ?? BeatOrders.None));

    /// <summary>Starts a battle on a contested hex during planning.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player fight a hex they see where two sides meet, from its marker on the map.</para>
    /// <para>When to use: While planning, with the seat not Ready.</para>
    /// <para>Expected outcome: The battle arrives, or the request is refused with a reason.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="cell">The contested hex.</param>
    public Task StartBattleAsync(HexCell cell) => SendAsync(new StartBattleRequest(cell));

    /// <summary>Sets whether the seat is offered tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the "Offer tactical battles" setting of the player to the host.</para>
    /// <para>When to use: When the first view of the seat is shown and at each change.</para>
    /// <para>Expected outcome: The host stops or starts asking the seat about contested hexes from the next turn.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="offer">Whether battles are offered.</param>
    public Task OfferBattlesAsync(bool offer) => SendAsync(new OfferBattlesRequest(offer));

    /// <summary>Edits a cargo slot in the battle in progress.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding, unloading and moving cargo in a battle go through the host at once, never with a beat's orders.</para>
    /// <para>When to use: While planning a beat of a battle the seat fights.</para>
    /// <para>Expected outcome: The same beat arrives again with the new cargo and no playback, or the edit is refused.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    /// <param name="cell">The battle cell of the carrier.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="unit">The unit to put in the slot, or null to empty it.</param>
    public Task EditBattleCargoAsync(HexCell cell, SubUnitId carrier, int slot, SubUnitId? unit) => SendAsync(new BattleCargoSlotRequest(cell, carrier, slot, unit));

    /// <summary>Leaves the battle in progress.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a watcher end the battle.</para>
    /// <para>When to use: When the player presses Exit Battle.</para>
    /// <para>Expected outcome: The battle ends after the beat in progress, or the request is refused.</para>
    /// <para>Exceptions: An object disposed exception when the client has been disposed.</para>
    /// </remarks>
    public Task ExitBattleAsync() => SendAsync(new ExitBattleRequest());

    /// <summary>Tells the host that the player is leaving.</summary>
    /// <remarks>
    /// <para>Purpose: The host sees at once that the player has gone, with no wait for the heartbeat. The seat and the token are kept, so the player can come back.</para>
    /// <para>When to use: When the player leaves the match on purpose, just before the client is disposed.</para>
    /// <para>Expected outcome: The host handles it as a drop. Nothing is sent when the connection has closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task LeaveAsync() => SendAsync(new LeaveRequest());

    /// <summary>Tells the host that the playback of the last turn has ended.</summary>
    /// <remarks>
    /// <para>Purpose: The turn clock starts when every connected player has seen what happened.</para>
    /// <para>When to use: When the playback of the turn before the named one ended, or at once when the client plays none back.</para>
    /// <para>Expected outcome: No answer. The host ignores it when no turn timer runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that is open for planning.</param>
    public Task PlaybackFinishedAsync(int turnNumber) => SendAsync(new PlaybackFinishedRequest(turnNumber));

    /// <summary>Answers a <see cref="SendNowArrived"/> for a turn with the draft orders.</summary>
    /// <remarks>
    /// <para>Purpose: Commits the drafts when the turn clock has run out.</para>
    /// <para>When to use: Only after the host asked, through the same code as Ready.</para>
    /// <para>Expected outcome: The host keeps the legal orders and tells the seat what it dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that was asked for.</param>
    /// <param name="orders">The draft orders.</param>
    public Task TimedReadyAsync(int turnNumber, OrderSet orders) => SendAsync(new TimedReadyRequest(turnNumber, orders));

    /// <summary>Answers a <see cref="SendNowArrived"/> for a beat with the draft orders.</summary>
    /// <remarks>
    /// <para>Purpose: Commits the drafts when the beat clock has run out.</para>
    /// <para>When to use: Only after the host asked.</para>
    /// <para>Expected outcome: The host commits the orders, or none when they were not legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that was asked for.</param>
    /// <param name="orders">The draft orders, or null for none.</param>
    public Task TimedBeatReadyAsync(int beat, BeatOrders? orders = null) => SendAsync(new TimedBeatReadyRequest(beat, orders ?? BeatOrders.None));

    /// <summary>Stops reading and closes the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the reading loop and the transport.</para>
    /// <para>When to use: When the screen leaves the match.</para>
    /// <para>Expected outcome: Nothing keeps running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        GameLog.Debug("Disposing a seat client");
        await _stop.CancelAsync().ConfigureAwait(false);
        await _transport.DisposeAsync().ConfigureAwait(false);
        await _reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await _beating.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    /// <summary>Sends one request.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that writes to the transport.</para>
    /// <para>When to use: By the request methods.</para>
    /// <para>Expected outcome: The request is sent, or the connection has closed and nothing is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private async Task SendAsync(ClientMessage request)
    {
        GameLog.Debug("Sending a {0}", request.GetType().Name);
        try
        {
            await _transport.SendAsync(request, _stop.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            GameLog.Debug("A request was not sent because the connection is closed");
        }
    }

    /// <summary>Handles a ping or a pong at once, from the reading loop.</summary>
    /// <remarks>
    /// <para>Purpose: The host's silence clock must not depend on how fast the screen takes its updates, so the answer goes out from the reading loop and the screen never sees these messages.</para>
    /// <para>When to use: By the reading loop for each message.</para>
    /// <para>Expected outcome: True for a ping or a pong.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message that was read.</param>
    private bool AnswerHeartbeat(HostMessage message)
    {
        switch (message)
        {
            case HostPing ping:
                // The send fails quietly when the connection is closed, so nothing waits for it here.
                _ = SendAsync(new ClientPong(ping.Sequence));
                return true;
            case HostPong pong:
                _heartbeat?.Ponged(pong.Sequence);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Reads messages until the connection closes.</summary>
    /// <remarks>
    /// <para>Purpose: Queues one update at the most for each message, and a last one when the connection ends.</para>
    /// <para>When to use: Started by the constructor.</para>
    /// <para>Expected outcome: Completes when the host closes the connection or the client is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="token">Stops the loop.</param>
    private async Task ReadAsync(CancellationToken token)
    {
        var pairing = new UpdatePairing();
        int refused = 0;
        try
        {
            while (true)
            {
                await WaitForRoomAsync(token).ConfigureAwait(false);
                if (await _transport.ReceiveAsync(token).ConfigureAwait(false) is not { } message)
                {
                    break;
                }

                _heartbeat?.Heard();
                if (AnswerHeartbeat(message))
                {
                    continue;
                }

                if (!HostMessageLimits.Accepts(message))
                {
                    // A host that keeps sending what no screen could show is not a host to listen to.
                    GameLog.Info("A {0} of the host was refused as too big", message.GetType().Name);
                    if (++refused >= MaxRefusedMessages)
                    {
                        break;
                    }

                    continue;
                }

                if (pairing.Accept(message) is { } update)
                {
                    Enqueue(update, _transport.LastReceivedBytes);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException or FormatException or InvalidOperationException or ArgumentException or NullReferenceException)
        {
            GameLog.Debug("The client stopped reading: {0}", exception.GetType().Name);
        }

        Enqueue(new ConnectionClosed(), 0);
    }

    /// <summary>Waits while a screen that is far behind holds updates.</summary>
    /// <remarks>
    /// <para>Purpose: Stops reading at the backlog's limit. The heartbeat does not count that time as silence, and pings go unanswered, so a host that is faster than the screen drops this client.</para>
    /// <para>When to use: Before each read.</para>
    /// <para>Expected outcome: Returns at once with room.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the client is closed.</para>
    /// </remarks>
    /// <param name="token">Stops the wait.</param>
    private async Task WaitForRoomAsync(CancellationToken token)
    {
        if (!_backlog.IsFull)
        {
            return;
        }

        GameLog.Info("The client stopped reading until the screen takes its updates");
        _heartbeat?.Hold();
        await _backlog.WaitForRoomAsync(token).ConfigureAwait(false);
        _heartbeat?.Resume();
    }

    /// <summary>Queues an update.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the update to the tap, counts it and queues it.</para>
    /// <para>When to use: By the reading loop only.</para>
    /// <para>Expected outcome: The update waits for <see cref="TryRead"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    /// <param name="bytes">The size of the message that made it.</param>
    private void Enqueue(ClientUpdate update, int bytes)
    {
        _tap?.Invoke(update);
        _backlog.Added(bytes);
        _updates.Enqueue((update, bytes));
    }
}
