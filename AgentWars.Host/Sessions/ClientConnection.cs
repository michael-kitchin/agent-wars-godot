using System.Threading.Channels;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>One client's connection, with its own reader, writer and outgoing queue.</summary>
/// <remarks>
/// <para>Purpose: Keeps a slow or broken client from stalling the loop. <see cref="Send"/> only queues, and a full queue cuts the client off. Only the newest unsent view is kept, so requests from one client cannot fill another client's queue.</para>
/// <para>When to use: Made by <see cref="HostSession.AttachAsync"/> and started by the loop.</para>
/// <para>Expected outcome: Requests are posted to the loop, and queued messages are written in order, with a newer view taking the place of an unsent one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="transport">The connection to the client.</param>
/// <param name="postAsync">Posts an event to the session's loop.</param>
/// <param name="time">The clock of the rate limit, or null for the system clock.</param>
internal sealed class ClientConnection(ITransport<HostMessage, ClientMessage> transport, Func<SessionEvent, Task> postAsync, TimeProvider? time = null) : IAsyncDisposable
{
    /// <summary>Makes a connection that posts to a queue it can later leave for another one.</summary>
    /// <remarks>
    /// <para>Purpose: A connection of a hosted game moves from the lobby's queue to the match's queue and back without reconnecting.</para>
    /// <para>When to use: In place of the constructor that takes a delegate, for a session that a hosted game may hand its connections to.</para>
    /// <para>Expected outcome: The connection posts to <paramref name="queue"/> until <see cref="Retarget"/> names another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The connection to the client.</param>
    /// <param name="queue">The queue of the session that the connection starts in.</param>
    /// <param name="time">The clock of the rate limit, or null for the system clock.</param>
    public ClientConnection(ITransport<HostMessage, ClientMessage> transport, SessionQueue queue, TimeProvider? time = null)
        : this(transport, queue.PostAsync, time) => _route.Use(queue);

    /// <summary>Where the reader's events go.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the connection change sessions and keeps a drop from being lost on the way.</para>
    /// <para>When to use: By the read loop and <see cref="Retarget"/>.</para>
    /// <para>Expected outcome: Posts to the delegate of the constructor until a queue is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConnectionRoute _route = new(postAsync);

    /// <summary>Whether <see cref="Start"/> has run.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that moved between sessions was started by the first one.</para>
    /// <para>When to use: Set by <see cref="Start"/>.</para>
    /// <para>Expected outcome: Zero until started, then one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _started;

    /// <summary>The most messages that may wait for one client.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds memory and decides when a client has fallen too far behind.</para>
    /// <para>When to use: When the outgoing queue is made.</para>
    /// <para>Expected outcome: The first message that does not fit cuts the client off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxQueuedMessages = 256;

    /// <summary>The longest the host waits for the last messages to go out at the end.</summary>
    /// <remarks>
    /// <para>Purpose: A client on a busy machine or a slow connection must still get its history and the end of the match. The limit only stops a client that no longer reads from holding the host.</para>
    /// <para>When to use: By <see cref="FlushAsync"/>.</para>
    /// <para>Expected outcome: 30 seconds, shared by all clients, because they are flushed at the same time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan SendLimit = TimeSpan.FromSeconds(30);

    /// <summary>The longest the host waits for a client to close once it has been sent everything.</summary>
    /// <remarks>
    /// <para>Purpose: Gives clients time to read their final view, because closing a socket with unread data can discard it.</para>
    /// <para>When to use: By <see cref="FlushAsync"/>, after the messages are out.</para>
    /// <para>Expected outcome: Two seconds, shared by all clients, because they are flushed at the same time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan CloseLimit = TimeSpan.FromSeconds(2);

    /// <summary>The queue of messages for this client.</summary>
    /// <remarks>
    /// <para>Purpose: Holds messages until the writer sends them, so the loop never waits for a client. A null entry marks the place of the view in <see cref="_unsentView"/>.</para>
    /// <para>When to use: Written by <see cref="Send"/>, read by the writer.</para>
    /// <para>Expected outcome: Bounded at <see cref="MaxQueuedMessages"/>, and closed when the match ends or the client is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<HostMessage?> _outgoing = Channel.CreateBounded<HostMessage?>(MaxQueuedMessages);

    /// <summary>Cancelled to cut this client off.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the reader and the writer together.</para>
    /// <para>When to use: Every transport call of this connection takes its token.</para>
    /// <para>Expected outcome: Cancelled by a failed write, a full queue or disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The newest view that the writer has not taken yet.</summary>
    /// <remarks>
    /// <para>Purpose: Views are whole snapshots, so a newer one replaces an unsent one instead of taking another place in the queue.</para>
    /// <para>When to use: Swapped atomically, because <see cref="Send"/> sets it on the loop and the writer takes it on its own task.</para>
    /// <para>Expected outcome: Not null exactly while a null entry for it waits in <see cref="_outgoing"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatViewUpdate? _unsentView;

    /// <summary>The reader task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets flushing and disposal wait for the reader.</para>
    /// <para>When to use: Set once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A completed task until <see cref="Start"/>, so a client that never started can be disposed. It does not fail when the connection does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _reading = Task.CompletedTask;

    /// <summary>The writer task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets flushing and disposal wait for the writer.</para>
    /// <para>When to use: Set once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A completed task until <see cref="Start"/>, so a client that never started can be disposed. It does not fail when the connection does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _writing = Task.CompletedTask;

    /// <summary>The heartbeat of a connection over a network, or null for one inside the process.</summary>
    /// <remarks>
    /// <para>Purpose: Notices a dead connection and measures its round trip, outside the session's loop.</para>
    /// <para>When to use: Made with the connection when its transport crosses a network. The read loop feeds it and its own task pings.</para>
    /// <para>Expected outcome: Null for every connection that is inside the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Heartbeat? _heartbeat = transport.IsRemote ? new Heartbeat(time ?? TimeProvider.System) : null;

    /// <summary>The heartbeat task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal wait for the heartbeat.</para>
    /// <para>When to use: Set once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A completed task until <see cref="Start"/>, and for a connection with no heartbeat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _beating = Task.CompletedTask;

    /// <summary>Whether the host has let this connection go.</summary>
    /// <remarks>
    /// <para>Purpose: A retired connection is still allowed to write its goodbye, but it reads nothing more and takes no new message.</para>
    /// <para>When to use: Set by <see cref="Retire"/>, read by the read loop and <see cref="Send"/> from other threads.</para>
    /// <para>Expected outcome: False until retired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private volatile bool _retired;

    /// <summary>The latest round trip of this connection.</summary>
    /// <remarks>
    /// <para>Purpose: The Players tab shows it for each player.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: Null for a connection inside the process, and until the first ping has been answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan? RoundTrip => _heartbeat?.RoundTrip;

    /// <summary>Whether the host's own process made this connection.</summary>
    /// <remarks>
    /// <para>Purpose: With no human seat, the local observer may change the options, and a socket's observer may not.</para>
    /// <para>When to use: Set only by the host's own process, never from a socket.</para>
    /// <para>Expected outcome: False unless <see cref="HostSession.AttachAsync"/> was told so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLocal { get; init; }

    /// <summary>The ID that the register gave the player who signed in on this connection.</summary>
    /// <remarks>
    /// <para>Purpose: Ties the connection to a player, so that a seat is kept for the player and not for the connection.</para>
    /// <para>When to use: Set by <see cref="HostSession.AttachAsync"/> for a connection that came through the gate. Never logged and never sent to another client.</para>
    /// <para>Expected outcome: Null for the host's own client and for a client of a test or a solo match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? PlayerId { get; init; }

    /// <summary>The seat that the host seated this connection in when the match began.</summary>
    /// <remarks>
    /// <para>Purpose: The host player's own client has no entry in the register, so a hosted game names its seat here before it hands the connection to the match's session.</para>
    /// <para>When to use: Set once, before the connection is attached to the match.</para>
    /// <para>Expected outcome: The session seats the connection when it attaches. Null for every other connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? StartSeat { get; set; }

    /// <summary>What this client has sent and the session has not handled.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the read loop when 32 requests or 2 MiB wait, so the memory stays bounded while the loop is busy.</para>
    /// <para>When to use: By the read loop, and by <see cref="Handled"/>.</para>
    /// <para>Expected outcome: Used only for a client that came over a socket.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly RequestBudget _budget = new();

    /// <summary>Gives back the room of a request that the session has handled.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the read loop go on when it was held back by the cap on unhandled requests.</para>
    /// <para>When to use: By the loop of the session, after it handled each <see cref="RequestReceived"/>.</para>
    /// <para>Expected outcome: The request no longer counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="received">The request that was handled.</param>
    public void Handled(RequestReceived received)
    {
        ArgumentNullException.ThrowIfNull(received);
        if (received.Bytes > 0)
        {
            _budget.Release(received.Bytes);
        }
    }

    /// <summary>Starts the reader and the writer.</summary>
    /// <remarks>
    /// <para>Purpose: Begins moving messages in both directions, each on its own task.</para>
    /// <para>When to use: From the loop, when the client is attached. A second call does nothing.</para>
    /// <para>Expected outcome: The reader posts requests, then a drop event when the connection ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            // A connection that moved from one session to the next was started by the first.
            return;
        }

        GameLog.Debug("Starting a client connection");
        _reading = Task.Run(ReadAllAsync);
        _writing = Task.Run(WriteAllAsync);
        if (_heartbeat is not null)
        {
            _beating = Task.Run(() => _heartbeat.RunAsync(sequence => Send(new HostPing(sequence)), LoseConnection, () => transport.Progress, _stop.Token));
        }
    }

    /// <summary>Queues a message for the client.</summary>
    /// <remarks>
    /// <para>Purpose: Never waits. A view replaces an unsent view in its place in the queue. When the queue is full or closed, the client is cut off instead.</para>
    /// <para>When to use: From the loop, and from the heartbeat for its pings.</para>
    /// <para>Expected outcome: The message is queued, or the connection is cancelled. Nothing happens for a client that is already cut off or retired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    public void Send(HostMessage message)
    {
        GameLog.Debug("Queueing a {0}", message.GetType().Name);
        if (_stop.IsCancellationRequested || _retired)
        {
            return;
        }

        var view = message as SeatViewUpdate;
        if (view is not null && Interlocked.Exchange(ref _unsentView, view) is not null)
        {
            // The entry queued for the older view now stands for this one.
            return;
        }

        if (!_outgoing.Writer.TryWrite(view is null ? message : null))
        {
            if (_retired)
            {
                // The goodbye closed the queue between the check above and the write.
                return;
            }

            GameLog.Info("A client's queue is full or closed, so it is cut off");
            _stop.Cancel();
        }
    }

    /// <summary>Lets the connection go, with a goodbye when there is one.</summary>
    /// <remarks>
    /// <para>Purpose: A returning player's old connection, which the host may still count as alive, and a removed player's connection must end before anything else is sent. Nothing more is read from it, and the reader then posts its drop, which finds no seat to free. A goodbye tells the client why, and is given up to two seconds to go out, because a client that does not read must not hold the host.</para>
    /// <para>When to use: From the loop, when a seat changes hands or its player is removed.</para>
    /// <para>Expected outcome: With no goodbye the connection is cut off at once. With one it is cut off when the goodbye is out and the client has closed, or after two seconds for each of the two steps. The connection is disposed when its drop is handled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="goodbye">The last message to send, or null to cut off at once.</param>
    public void Retire(Goodbye? goodbye = null)
    {
        GameLog.Debug("Retiring a client connection");
        if (goodbye is not null)
        {
            Send(goodbye);
        }

        _retired = true;
        _outgoing.Writer.TryComplete();
        if (goodbye is null)
        {
            _stop.Cancel();
            return;
        }

        _ = Task.Run(CutOffAfterGoodbyeAsync);
    }

    /// <summary>Lets queued messages go out, then waits for the client to close, each up to a limit.</summary>
    /// <remarks>
    /// <para>Purpose: Closing a socket that still has unread data can discard the last messages, so the host waits for the client to close first. The two limits are apart because a client on a busy machine can need longer to get its last messages than a client that has them needs to close.</para>
    /// <para>When to use: At the end of the match, before disposal.</para>
    /// <para>Expected outcome: Returns when both tasks end or their limits pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The clock that the limits run on.</param>
    /// <param name="leaving">Cancelled when the host wants to leave. From then on both waits together get two seconds, also when they had already begun, so that a client that does not read cannot hold a close that was asked for.</param>
    public async Task FlushAsync(TimeProvider time, CancellationToken leaving = default)
    {
        GameLog.Debug("Flushing a client for up to {0} ms", (SendLimit + CloseLimit).TotalMilliseconds);
        _outgoing.Writer.TryComplete();
        using var grace = new CancellationTokenSource();
        ITimer? timer = null;
        // A timer on the session's clock, because a test moves that clock by hand.
        using CancellationTokenRegistration registration = leaving.Register(() => timer = time.CreateTimer(_ => CancelQuietly(grace), null, CloseLimit, Timeout.InfiniteTimeSpan));
        try
        {
            // WaitAsync stops its timer when the task ends first. Running out of time is expected, so it must not throw.
            await _writing.WaitAsync(SendLimit, time, grace.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (_heartbeat is not null || !leaving.IsCancellationRequested)
            {
                // A connection inside the process loses nothing that it holds, so a close that was asked for does not wait for its client to close.
                await _reading.WaitAsync(CloseLimit, time, grace.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
        finally
        {
            registration.Dispose();
            timer?.Dispose();
        }
    }

    /// <summary>Moves the connection to another session's queue.</summary>
    /// <remarks>
    /// <para>Purpose: Events that the old queue refuses go to the new one, so a drop is never lost.</para>
    /// <para>When to use: After the new session's queue holds this connection's attach event, so that no event of it can reach the new queue first.</para>
    /// <para>Expected outcome: The reader posts to <paramref name="queue"/> from now on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queue">The queue of the session that takes over.</param>
    public void Retarget(SessionQueue queue) => _route.Retarget(this, queue);

    /// <summary>Waits until everything queued for the client has been written.</summary>
    /// <remarks>
    /// <para>Purpose: At the end of a match whose connections stay open, the last messages must be out before the connection moves on. Unlike <see cref="FlushAsync"/> it leaves the writer running.</para>
    /// <para>When to use: By a session that hands its connections on after a normal end.</para>
    /// <para>Expected outcome: Returns when a marker behind the queued messages was written, or when the limit or the grace period passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The clock that the limits run on.</param>
    /// <param name="leaving">Cancelled when the host wants to leave. From then on the wait is at most two seconds.</param>
    public async Task WaitSentAsync(TimeProvider time, CancellationToken leaving = default)
    {
        var marker = new SentMarker();
        Send(marker);
        using var grace = new CancellationTokenSource();
        ITimer? timer = null;
        using CancellationTokenRegistration registration = leaving.Register(() => timer = time.CreateTimer(_ => CancelQuietly(grace), null, CloseLimit, Timeout.InfiniteTimeSpan));
        try
        {
            await marker.Written.Task.WaitAsync(SendLimit, time, grace.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
        finally
        {
            registration.Dispose();
            timer?.Dispose();
        }
    }

    /// <summary>Cancels a source that may have been disposed meanwhile.</summary>
    /// <remarks>
    /// <para>Purpose: A timer callback can run just as the flush ends, and an exception on a timer thread would end the program.</para>
    /// <para>When to use: By the grace timer of <see cref="FlushAsync"/>.</para>
    /// <para>Expected outcome: The source is cancelled, or nothing happens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The source to cancel.</param>
    private static void CancelQuietly(CancellationTokenSource source)
    {
        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            GameLog.Trace("The flush had ended before its grace period");
        }
    }

    /// <summary>Cuts off a retired connection once its goodbye is out and, for a socket, the client has closed, or after two seconds for each step.</summary>
    /// <remarks>
    /// <para>Purpose: The goodbye must not be cut off, and a client that never reads must not keep a retired connection.</para>
    /// <para>When to use: Started once by <see cref="Retire"/> with a goodbye.</para>
    /// <para>Expected outcome: The connection is cancelled, which ends its reader and posts the drop. Nothing is thrown when it was disposed first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task CutOffAfterGoodbyeAsync()
    {
        TimeProvider clock = time ?? TimeProvider.System;
        await _writing.WaitAsync(CloseLimit, clock).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (_heartbeat is not null)
        {
            // Closing a socket that still holds unread data can discard the goodbye, so the host lets the client close first. A connection inside the process loses nothing.
            await _reading.WaitAsync(CloseLimit, clock).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        try
        {
            await _stop.CancelAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            GameLog.Trace("A retired connection was disposed before its grace period ended");
        }
    }

    /// <summary>Cuts the connection off because the heartbeat found it lost.</summary>
    /// <remarks>
    /// <para>Purpose: The same as a failed read: the reader ends and posts the drop.</para>
    /// <para>When to use: By the heartbeat, once.</para>
    /// <para>Expected outcome: Nothing more is read or sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void LoseConnection() => _stop.Cancel();

    /// <summary>Cuts the client off, waits for both tasks, and disposes the transport.</summary>
    /// <remarks>
    /// <para>Purpose: Releases everything the connection holds.</para>
    /// <para>When to use: When the client drops or the match ends.</para>
    /// <para>Expected outcome: Both tasks have ended and the transport is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        GameLog.Debug("Disposing a client connection");
        _outgoing.Writer.TryComplete();
        await _stop.CancelAsync().ConfigureAwait(false);
        await Task.WhenAll(_writing, _reading, _beating).ConfigureAwait(false);
        await transport.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
    }

    /// <summary>Reads requests until the connection ends.</summary>
    /// <remarks>
    /// <para>Purpose: Posts each request to the loop. Every failure is caught, because a bad client must not end the match.</para>
    /// <para>When to use: Started once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A drop event is posted last, however the connection ended, so the seat is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task ReadAllAsync()
    {
        // A client of this process is the host's own and is exempt from both limits.
        RequestRate? rate = IsLocal ? null : new RequestRate(time ?? TimeProvider.System);
        try
        {
            while (true)
            {
                if (rate is not null)
                {
                    await HeldAsync(_budget.WaitForRoomAsync(_stop.Token)).ConfigureAwait(false);
                    await HeldAsync(rate.WaitAsync(_stop.Token)).ConfigureAwait(false);
                }

                if (await transport.ReceiveAsync(_stop.Token).ConfigureAwait(false) is not { } message || _retired)
                {
                    break;
                }

                _heartbeat?.Heard();
                if (AnswerHeartbeat(message))
                {
                    continue;
                }

                // A request from this process counts for nothing, so its bytes are left at zero and are never released.
                int bytes = rate is null ? 0 : Math.Max(1, transport.LastReceivedBytes);
                if (bytes > 0)
                {
                    _budget.Add(bytes);
                }

                if (!await _route.PostAsync(this, new RequestReceived(this, message, bytes)).ConfigureAwait(false) && bytes > 0)
                {
                    // No session took the request, so its room is given back.
                    _budget.Release(bytes);
                }
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            // The connection was cut off or disposed on purpose, which is not a failure.
            GameLog.Debug("Stopped reading from a client that was cut off");
        }
        catch (Exception exception)
        {
            // Any failure here concerns this client only, and the drop below must still be posted.
            // Only the kind is logged, because the text of a connection's exception can quote its address or the input.
            GameLog.Error("Stopped reading from a client ({0})", exception.GetType().Name);
        }

        await _route.PostAsync(this, new ClientDropped(this)).ConfigureAwait(false);
    }

    /// <summary>Waits for a limit to let the reader on, with the silence clock stopped while it waits.</summary>
    /// <remarks>
    /// <para>Purpose: While the reader holds back for the rate limit or the cap on unhandled requests, a pong of the client waits unread, and the host must not blame the client. When the reader goes on, the silence counts from zero.</para>
    /// <para>When to use: By the read loop around each wait.</para>
    /// <para>Expected outcome: Returns when the wait ends. A wait that needs no time leaves the clock alone.</para>
    /// <para>Exceptions: An operation cancelled exception when the connection is cut off.</para>
    /// </remarks>
    /// <param name="wait">The wait.</param>
    private async Task HeldAsync(Task wait)
    {
        if (wait.IsCompletedSuccessfully || _heartbeat is null)
        {
            await wait.ConfigureAwait(false);
            return;
        }

        _heartbeat.Hold();
        try
        {
            await wait.ConfigureAwait(false);
        }
        finally
        {
            _heartbeat.Resume();
        }
    }

    /// <summary>Handles a ping or a pong at once, outside the loop of the session.</summary>
    /// <remarks>
    /// <para>Purpose: Resolving a global turn can take longer than a ping, so the answer must not wait for the loop. A ping or a pong takes no room in the cap on unhandled requests.</para>
    /// <para>When to use: By the read loop for each message that it read.</para>
    /// <para>Expected outcome: True for a ping or a pong, which the session never sees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message that was read.</param>
    private bool AnswerHeartbeat(ClientMessage message)
    {
        switch (message)
        {
            case ClientPing ping:
                Send(new HostPong(ping.Sequence));
                return true;
            case ClientPong pong:
                _heartbeat?.Ponged(pong.Sequence);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Sends queued messages until the queue is closed.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the loop's messages to the client. Every failure is caught, because a bad client must not end the match.</para>
    /// <para>When to use: Started once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: Ends when the queue is closed and empty. A failed write cancels the connection, which ends the reader too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task WriteAllAsync()
    {
        try
        {
            await foreach (HostMessage? queued in _outgoing.Reader.ReadAllAsync(_stop.Token).ConfigureAwait(false))
            {
                if ((queued ?? Interlocked.Exchange(ref _unsentView, null)) is { } message)
                {
                    if (message is SentMarker marker)
                    {
                        marker.Written.TrySetResult();
                        continue;
                    }

                    await transport.SendAsync(message, _stop.Token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            // The connection was cut off or disposed on purpose, which is not a failure.
            GameLog.Debug("Stopped writing to a client that was cut off");
        }
        catch (Exception exception)
        {
            // Any failure here concerns this client only. Cancelling ends the reader, which posts the drop.
            GameLog.Error("Stopped writing to a client ({0})", exception.GetType().Name);
            await _stop.CancelAsync().ConfigureAwait(false);
        }
    }
}
