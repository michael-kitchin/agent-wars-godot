using System.Collections.Concurrent;
using System.Threading.Channels;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A transport that a test feeds by hand and reads by hand.</summary>
/// <remarks>
/// <para>Purpose: Stands for one end of a connection over a network without any socket, so a test can look at exactly what an end sent and decide what it hears and when.</para>
/// <para>When to use: In tests of the heartbeat, the goodbye and the limits on a connection.</para>
/// <para>Expected outcome: Everything sent is kept in <see cref="Sent"/>, and a receive waits until a message is fed or the input ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TOutgoing">The messages this end sends.</typeparam>
/// <typeparam name="TIncoming">The messages this end receives.</typeparam>
/// <param name="isRemote">Whether the connection says that it crosses a network.</param>
internal sealed class ScriptedTransport<TOutgoing, TIncoming>(bool isRemote = true) : ITransport<TOutgoing, TIncoming>
    where TOutgoing : class
    where TIncoming : class
{
    /// <summary>The messages that wait to be received.</summary>
    /// <remarks>
    /// <para>Purpose: Hands fed messages to the reader.</para>
    /// <para>When to use: Written by <see cref="Feed"/> and <see cref="EndInput"/>.</para>
    /// <para>Expected outcome: In the order fed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<TIncoming> _incoming = Channel.CreateUnbounded<TIncoming>();

    /// <summary>Backs <see cref="WaitingSends"/>.</summary>
    private int _waitingSends;

    /// <summary>Everything that this end sent.</summary>
    /// <remarks>
    /// <para>Purpose: The test reads what went out.</para>
    /// <para>When to use: After waiting for a condition on it.</para>
    /// <para>Expected outcome: Oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentQueue<TOutgoing> Sent { get; } = new();

    /// <summary>Whether this end has been disposed.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the connection was closed.</para>
    /// <para>When to use: After a close.</para>
    /// <para>Expected outcome: False until disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Disposed { get; private set; }

    /// <summary>Says that this connection crosses a network.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that says so gets a heartbeat.</para>
    /// <para>When to use: By the host and the client.</para>
    /// <para>Expected outcome: The value given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRemote => isRemote;

    /// <summary>The size of every message, so the limits on unhandled requests apply.</summary>
    /// <remarks>
    /// <para>Purpose: A host counts what it has read and not handled.</para>
    /// <para>When to use: By the host's reader.</para>
    /// <para>Expected outcome: 100 bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastReceivedBytes => 100;

    /// <summary>What this transport reports as received, for the heartbeat. A test sets it by hand.</summary>
    public ReceiveProgress Progress { get; set; }

    /// <summary>Makes a message arrive.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test speak for the other end.</para>
    /// <para>When to use: At any time.</para>
    /// <para>Expected outcome: The next receive returns it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    public void Feed(TIncoming message) => _incoming.Writer.TryWrite(message);

    /// <summary>The messages that were fed and not yet read.</summary>
    /// <remarks>
    /// <para>Purpose: A test of a client that stops reading counts what is left.</para>
    /// <para>When to use: After feeding.</para>
    /// <para>Expected outcome: The count at this moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int PendingCount => _incoming.Reader.Count;

    /// <summary>Ends the input, as an orderly close by the other end does.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test close the connection from the other end.</para>
    /// <para>When to use: At any time.</para>
    /// <para>Expected outcome: Receives return null after the messages that were fed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EndInput() => _incoming.Writer.TryComplete();

    /// <summary>Keeps the message.</summary>
    /// <remarks>
    /// <para>Purpose: Records what was sent.</para>
    /// <para>When to use: By the end under test.</para>
    /// <para>Expected outcome: Completes at once, or once <see cref="HeldSends"/> completes. A cancelled send records nothing.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token is cancelled while the send is held.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">Cancels a held send.</param>
    public async Task SendAsync(TOutgoing message, CancellationToken cancellationToken)
    {
        if (HeldSends is { } held)
        {
            Interlocked.Increment(ref _waitingSends);
            await held.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        Sent.Enqueue(message);
    }

    /// <summary>A task that every send waits for, as a slow network would make it, or null to send at once.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test hold the writer of a connection in the middle of a send.</para>
    /// <para>When to use: Set before the send to hold, and complete it to let the sends go on.</para>
    /// <para>Expected outcome: Sends wait for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task? HeldSends { get; set; }

    /// <summary>The number of sends that began to wait for <see cref="HeldSends"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait until the writer is held.</para>
    /// <para>When to use: After setting <see cref="HeldSends"/>.</para>
    /// <para>Expected outcome: Zero until a held send begins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int WaitingSends => Volatile.Read(ref _waitingSends);

    /// <summary>Waits for a fed message, or the end of the input.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for a socket that is quiet until the test speaks.</para>
    /// <para>When to use: By the end under test.</para>
    /// <para>Expected outcome: The next message, or null after <see cref="EndInput"/>.</para>
    /// <para>Exceptions: An operation cancelled exception when the token is cancelled.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        while (await _incoming.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (_incoming.Reader.TryRead(out TIncoming? message))
            {
                return message;
            }
        }

        return null;
    }

    /// <summary>Closes this end.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the end as closed.</para>
    /// <para>When to use: By the end under test.</para>
    /// <para>Expected outcome: <see cref="Disposed"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
