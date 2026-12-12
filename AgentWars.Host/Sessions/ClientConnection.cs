using System.Net.Sockets;
using System.Threading.Channels;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>One client's connection, with its own reader, writer and outgoing queue.</summary>
/// <remarks>
/// <para>Purpose: Keeps a slow or broken client from stalling the loop. <see cref="Send"/> only queues, and a full queue cuts the client off.</para>
/// <para>When to use: Made by <see cref="HostSession.AttachAsync"/> and started by the loop.</para>
/// <para>Expected outcome: Requests are posted to the loop, and queued messages are written in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="transport">The connection to the client.</param>
/// <param name="postAsync">Posts an event to the session's loop.</param>
internal sealed class ClientConnection(ITransport<HostMessage, ClientMessage> transport, Func<SessionEvent, Task> postAsync) : IAsyncDisposable
{
    /// <summary>The most messages that may wait for one client.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds memory and decides when a client has fallen too far behind.</para>
    /// <para>When to use: Used when the queue is made.</para>
    /// <para>Expected outcome: A client with more than this many unsent messages is cut off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxQueuedMessages = 256;

    /// <summary>The queue of messages for this client.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the loop has queued until the writer sends it.</para>
    /// <para>When to use: Written by <see cref="Send"/>, read by the writer.</para>
    /// <para>Expected outcome: A bounded queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<HostMessage> _outgoing = Channel.CreateBounded<HostMessage>(MaxQueuedMessages);

    /// <summary>Cancelled to cut this client off.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the reader and the writer together.</para>
    /// <para>When to use: Used by both tasks.</para>
    /// <para>Expected outcome: A source that is cancelled by a failed write, a full queue or disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The reader task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal wait for the reader to end.</para>
    /// <para>When to use: Set once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A completed task until <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _reading = Task.CompletedTask;

    /// <summary>The writer task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal wait for the writer to end.</para>
    /// <para>When to use: Set once by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A completed task until <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _writing = Task.CompletedTask;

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
    /// <para>Purpose: Never waits. When the queue is full or closed, the client is cut off instead.</para>
    /// <para>When to use: From the loop only.</para>
    /// <para>Expected outcome: The message is queued, or the connection is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    public void Send(HostMessage message)
    {
        GameLog.Debug("Queueing a {0}", message.GetType().Name);
        if (!_outgoing.Writer.TryWrite(message))
        {
            GameLog.Info("A client's queue is full or closed, so it is cut off");
            _stop.Cancel();
        }
    }

    /// <summary>Lets queued messages go out, then waits for the client to close, up to a limit.</summary>
    /// <remarks>
    /// <para>Purpose: Closing a socket that still has unread data can discard the last messages, so the host waits for the client to close first.</para>
    /// <para>When to use: At the end of the match, before disposal.</para>
    /// <para>Expected outcome: Returns when both tasks end or the limit passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limit">The longest to wait.</param>
    public async Task FlushAsync(TimeSpan limit)
    {
        GameLog.Debug("Flushing a client for up to {0} ms", limit.TotalMilliseconds);
        _outgoing.Writer.TryComplete();
        await Task.WhenAny(Task.WhenAll(_writing, _reading), Task.Delay(limit)).ConfigureAwait(false);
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
    /// <para>Purpose: Posts each request to the loop, then a drop event, so the seat is freed however the connection ended.</para>
    /// <para>When to use: Run by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A drop event is always posted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task ReadAllAsync()
    {
        try
        {
            while (await transport.ReceiveAsync(_stop.Token).ConfigureAwait(false) is { } message)
            {
                await postAsync(new RequestReceived(this, message)).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            GameLog.Error(exception, "Stopped reading");
        }

        await postAsync(new ClientDropped(this)).ConfigureAwait(false);
    }

    /// <summary>Sends queued messages until the queue is closed.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the loop's messages to the client without ever blocking the loop.</para>
    /// <para>When to use: Run by <see cref="Start"/>.</para>
    /// <para>Expected outcome: A failed write cancels the connection, which ends the reader.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task WriteAllAsync()
    {
        try
        {
            await foreach (HostMessage message in _outgoing.Reader.ReadAllAsync(_stop.Token).ConfigureAwait(false))
            {
                await transport.SendAsync(message, _stop.Token).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            GameLog.Error(exception, "Stopped writing");
            await _stop.CancelAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Tells whether an exception means only this connection failed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a bad client end without ending the match.</para>
    /// <para>When to use: Used by both tasks.</para>
    /// <para>Expected outcome: True for I/O, socket, format, state and cancellation errors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception to classify.</param>
    private static bool IsConnectionFailure(Exception exception) =>
        exception is IOException or SocketException or FormatException or InvalidOperationException or OperationCanceledException;
}
