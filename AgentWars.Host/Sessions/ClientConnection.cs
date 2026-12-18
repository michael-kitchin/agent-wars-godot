using System.Threading.Channels;
using AgentWars.Core.Logging;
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
    /// <para>When to use: Once, from the loop, when the client is attached.</para>
    /// <para>Expected outcome: The reader posts requests, then a drop event when the connection ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Start()
    {
        GameLog.Debug("Starting a client connection");
        _reading = Task.Run(ReadAllAsync);
        _writing = Task.Run(WriteAllAsync);
    }

    /// <summary>Queues a message for the client.</summary>
    /// <remarks>
    /// <para>Purpose: Never waits. A view replaces an unsent view in its place in the queue. When the queue is full or closed, the client is cut off instead.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: The message is queued, or the connection is cancelled. Nothing happens for a client that is already cut off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    public void Send(HostMessage message)
    {
        GameLog.Debug("Queueing a {0}", message.GetType().Name);
        if (_stop.IsCancellationRequested)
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
            GameLog.Info("A client's queue is full or closed, so it is cut off");
            _stop.Cancel();
        }
    }

    /// <summary>Cuts the connection off at once.</summary>
    /// <remarks>
    /// <para>Purpose: A returning player's old connection, which the host may still count as alive, and a removed player's connection must end before anything else is sent. The reader then posts its drop, which finds no seat to free.</para>
    /// <para>When to use: From the loop, when a seat changes hands or its player is removed.</para>
    /// <para>Expected outcome: Nothing more is read or sent. The connection is disposed when its drop is handled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Retire()
    {
        GameLog.Debug("Retiring a client connection");
        _outgoing.Writer.TryComplete();
        _stop.Cancel();
    }

    /// <summary>Lets queued messages go out, then waits for the client to close, each up to a limit.</summary>
    /// <remarks>
    /// <para>Purpose: Closing a socket that still has unread data can discard the last messages, so the host waits for the client to close first. The two limits are apart because a client on a busy machine can need longer to get its last messages than a client that has them needs to close.</para>
    /// <para>When to use: At the end of the match, before disposal.</para>
    /// <para>Expected outcome: Returns when both tasks end or their limits pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The clock that the limits run on.</param>
    public async Task FlushAsync(TimeProvider time)
    {
        GameLog.Debug("Flushing a client for up to {0} ms", (SendLimit + CloseLimit).TotalMilliseconds);
        _outgoing.Writer.TryComplete();
        // WaitAsync stops its timer when the task ends first. Running out of time is expected, so it must not throw.
        await _writing.WaitAsync(SendLimit, time).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await _reading.WaitAsync(CloseLimit, time).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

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
        await Task.WhenAll(_writing, _reading).ConfigureAwait(false);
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
                    await _budget.WaitForRoomAsync(_stop.Token).ConfigureAwait(false);
                    await rate.WaitAsync(_stop.Token).ConfigureAwait(false);
                }

                if (await transport.ReceiveAsync(_stop.Token).ConfigureAwait(false) is not { } message)
                {
                    break;
                }

                // A request from this process counts for nothing, so its bytes are left at zero and are never released.
                int bytes = rate is null ? 0 : Math.Max(1, transport.LastReceivedBytes);
                if (bytes > 0)
                {
                    _budget.Add(bytes);
                }

                await postAsync(new RequestReceived(this, message, bytes)).ConfigureAwait(false);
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

        await postAsync(new ClientDropped(this)).ConfigureAwait(false);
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
