using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>One end of a TCP connection that carries one JSON message on each line, inside TLS.</summary>
/// <remarks>
/// <para>Purpose: Carries the protocol between processes over an encrypted stream. Each message is one line of UTF-8 JSON ending in a newline, at most <see cref="SocketLimits.MaxLineBytes"/> long.</para>
/// <para>When to use: Made over the result of <see cref="SecureChannel"/>, by the code that accepts connections and by <see cref="SocketConnector"/>. A connection starts with the messages of the sign-in and, once it has signed in, <see cref="Reframe{TNewOutgoing, TNewIncoming}"/> gives it the game's messages over the same stream.</para>
/// <para>Expected outcome: Messages arrive whole whatever way the network splits or joins writes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TOutgoing">The base type of messages this end sends.</typeparam>
/// <typeparam name="TIncoming">The base type of messages this end receives.</typeparam>
public sealed class SocketTransport<TOutgoing, TIncoming> : ITransport<TOutgoing, TIncoming>
    where TOutgoing : class
    where TIncoming : class
{
    /// <summary>The lines of the connection, shared with every reframed transport of it.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the stream, the framing and the limits.</para>
    /// <para>When to use: By every member.</para>
    /// <para>Expected outcome: Open until a transport of the connection is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SocketLine _line;

    /// <summary>Wraps a connection whose handshake has finished.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to make a transport from outside, and it takes a result of <see cref="SecureChannel"/>, so no transport exists over a plain stream.</para>
    /// <para>When to use: By the code that accepts or makes connections, with the result of the handshake.</para>
    /// <para>Expected outcome: A transport ready to send and receive.</para>
    /// </remarks>
    /// <param name="connection">The connection, which this transport now owns.</param>
    /// <param name="lineLimit">The longest line to accept at first, from 1 to <see cref="SocketLimits.MaxLineBytes"/>. Callers that have no sign-in to wait for pass the maximum.</param>
    /// <exception cref="ArgumentOutOfRangeException">The limit is not from 1 to the maximum.</exception>
    internal SocketTransport(SecureConnection connection, int lineLimit = SocketLimits.MaxLineBytes)
        : this(new SocketLine(connection, lineLimit))
    {
    }

    /// <summary>Wraps lines that another transport of the same connection already uses.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Reframe{TNewOutgoing, TNewIncoming}"/> change the messages without changing the stream.</para>
    /// <para>When to use: By <see cref="Reframe{TNewOutgoing, TNewIncoming}"/> only.</para>
    /// <para>Expected outcome: A transport over the same lines.</para>
    /// </remarks>
    /// <param name="line">The lines of the connection.</param>
    private SocketTransport(SocketLine line) => _line = line;

    /// <summary>The fingerprint of the certificate of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the proofs of the sign-in. Each side reports the certificate that it sees or uses.</para>
    /// <para>When to use: When a proof is made or checked.</para>
    /// <para>Expected outcome: Thirty-two bytes, the same on both ends when nobody is in between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Fingerprint => _line.Fingerprint;

    /// <summary>The size of the line that the last receive returned.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the byte count of <see cref="ITransport{TOutgoing, TIncoming}"/> for the cap on what a session has not handled yet.</para>
    /// <para>When to use: Right after a receive, from the task that received.</para>
    /// <para>Expected outcome: The bytes of the line including its newline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastReceivedBytes => _line.LastReceivedBytes;

    /// <summary>Whether this connection crosses a network.</summary>
    /// <remarks>
    /// <para>Purpose: A socket can die without an error reaching either side, so it needs a heartbeat.</para>
    /// <para>When to use: By the host and the client when they set up a connection.</para>
    /// <para>Expected outcome: Always true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRemote => true;

    /// <inheritdoc />
    public ReceiveProgress Progress => _line.Progress;

    /// <summary>Raises the line limit to the maximum.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a connection that has signed in send the long lines of a match. It can only rise.</para>
    /// <para>When to use: Once, when the sign-in succeeded.</para>
    /// <para>Expected outcome: Later lines may be up to the maximum. A second call changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RaiseLineLimit() => _line.RaiseLineLimit();

    /// <summary>Carries other messages over the same connection.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that has signed in changes from the sign-in messages to the game's without a new stream, so no byte that was already read is lost.</para>
    /// <para>When to use: Once, right after the sign-in, by the code that ran it. Stop using this transport afterwards and dispose only the new one, because both close the same connection.</para>
    /// <para>Expected outcome: A transport that sends and receives the new kinds of messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="TNewOutgoing">The base type of messages to send from now on.</typeparam>
    /// <typeparam name="TNewIncoming">The base type of messages to receive from now on.</typeparam>
    public SocketTransport<TNewOutgoing, TNewIncoming> Reframe<TNewOutgoing, TNewIncoming>()
        where TNewOutgoing : class
        where TNewIncoming : class => new(_line);

    /// <summary>Writes the message and a newline.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the send of <see cref="ITransport{TOutgoing, TIncoming}"/> over the network.</para>
    /// <para>When to use: From the sending tasks, which take turns.</para>
    /// <para>Expected outcome: The line is written. A socket may accept a send or two after the other side closed before it notices.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <exception cref="InvalidOperationException">The encoded message is longer than the limit.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public Task SendAsync(TOutgoing message, CancellationToken cancellationToken)
    {
        GameLog.Debug("Sending a {0} over a socket", message.GetType().Name);
        return _line.SendAsync(MessageCodec.Encode(message), cancellationToken);
    }

    /// <summary>Reads the next line and decodes it.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the receive of <see cref="ITransport{TOutgoing, TIncoming}"/>.</para>
    /// <para>When to use: From the one receiving task. <see cref="DisposeAsync"/> may run on another task at the same time.</para>
    /// <para>Expected outcome: The message, or null when the other side has closed or this end is closing or closed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The line is too long or is not a message.</exception>
    /// <exception cref="IOException">The connection failed while this end was open.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Receiving over a socket");
        byte[]? line = await _line.ReceiveAsync(cancellationToken).ConfigureAwait(false);
        return line is null ? null : MessageCodec.Decode<TIncoming>(line);
    }

    /// <summary>Closes the connection and the reader.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the socket. A receive running on another task is woken and ends with null.</para>
    /// <para>When to use: When this end is finished, from either side, also while a receive waits.</para>
    /// <para>Expected outcome: The other side sees the connection end, and any later receive here returns null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        GameLog.Debug("Closing a socket connection");
        return _line.DisposeAsync();
    }
}
