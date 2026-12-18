namespace AgentWars.Host.Transports;

/// <summary>One end of a connection that carries whole messages.</summary>
/// <remarks>
/// <para>Contract: One task sends and one task receives at a time. <see cref="ReceiveAsync"/> returns null when the other side has closed, after everything it sent has been read. Disposing either end closes both directions, and may run while that end's receive waits: that receive, and any later one, then ends without an error, at the latest with null.</para>
/// <para>When to use: The host and every client talk only through this interface, so a transport can change without changing either.</para>
/// <para>Expected outcome: Messages arrive whole and in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TOutgoing">The base type of messages this end sends.</typeparam>
/// <typeparam name="TIncoming">The base type of messages this end receives.</typeparam>
public interface ITransport<in TOutgoing, TIncoming> : IAsyncDisposable
    where TOutgoing : class
    where TIncoming : class
{
    /// <summary>Sends one message.</summary>
    /// <remarks>
    /// <para>Contract: Returns when the message is queued or written. After an orderly close of an in-process pair it throws; a socket may accept a send or two before it notices.</para>
    /// <para>When to use: From the one sending task.</para>
    /// <para>Expected outcome: The other side can receive the message.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    /// <exception cref="IOException">The connection is closed or failed.</exception>
    /// <exception cref="InvalidOperationException">The message is too long for this transport.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    Task SendAsync(TOutgoing message, CancellationToken cancellationToken);

    /// <summary>Receives the next message.</summary>
    /// <remarks>
    /// <para>Contract: Waits until a message arrives or the other side closes.</para>
    /// <para>When to use: From the one receiving task, in a loop.</para>
    /// <para>Expected outcome: The message, or null at an orderly end.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The received data is not a valid message.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken);

    /// <summary>The size in bytes of the message that the last receive returned.</summary>
    /// <remarks>
    /// <para>Contract: Read from the receiving task right after a receive. A transport that does not measure its messages reports zero.</para>
    /// <para>When to use: By the host, to bound how many bytes it has read from one client and not yet handled.</para>
    /// <para>Expected outcome: The bytes on the wire, including the newline of a socket line.</para>
    /// </remarks>
    int LastReceivedBytes => 0;

    /// <summary>Whether this connection crosses a network.</summary>
    /// <remarks>
    /// <para>Contract: True for a socket and false for a connection inside the process. Fixed for the life of the connection.</para>
    /// <para>When to use: By the host and the client, to decide whether the connection needs a heartbeat. A connection inside the process cannot fail silently.</para>
    /// <para>Expected outcome: False unless the transport says otherwise.</para>
    /// </remarks>
    bool IsRemote => false;

    /// <summary>What this connection has received so far.</summary>
    /// <remarks>
    /// <para>Contract: Read from any task. A transport that does not count its bytes reports nothing received, and the heartbeat then relies on whole messages alone.</para>
    /// <para>When to use: By the heartbeat, so that bytes of a long message that is still arriving count as a sign of life.</para>
    /// <para>Expected outcome: The total only grows.</para>
    /// </remarks>
    ReceiveProgress Progress => default;
}
