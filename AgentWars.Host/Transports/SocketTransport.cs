using System.Buffers;
using System.IO.Pipelines;
using System.Net.Security;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>One end of a TCP connection that carries one JSON message on each line, inside TLS.</summary>
/// <remarks>
/// <para>Purpose: Carries the protocol between processes over an encrypted stream. Each message is one line of UTF-8 JSON ending in a newline, at most <see cref="SocketLimits.MaxLineBytes"/> long.</para>
/// <para>When to use: Made over the result of <see cref="SecureChannel"/>, by the code that accepts connections and by <see cref="SocketConnector"/>.</para>
/// <para>Expected outcome: Messages arrive whole whatever way the network splits or joins writes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TOutgoing">The base type of messages this end sends.</typeparam>
/// <typeparam name="TIncoming">The base type of messages this end receives.</typeparam>
public sealed class SocketTransport<TOutgoing, TIncoming> : ITransport<TOutgoing, TIncoming>
    where TOutgoing : class
    where TIncoming : class
{
    /// <summary>The connection after its handshake.</summary>
    /// <remarks>
    /// <para>Purpose: Owns the socket and the encrypted stream.</para>
    /// <para>When to use: Closed by <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Authenticated when the transport is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SecureConnection _connection;

    /// <summary>The encrypted stream.</summary>
    /// <remarks>
    /// <para>Purpose: Writes outgoing lines.</para>
    /// <para>When to use: Only <see cref="SendAsync"/> writes to it. Read through <see cref="_reader"/>, never from the stream, or buffered bytes are missed.</para>
    /// <para>Expected outcome: The stream of <see cref="_connection"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SslStream _stream;

    /// <summary>The gate that lets one send write at a time.</summary>
    /// <remarks>
    /// <para>Purpose: An encrypted stream throws when a second write starts before the first has finished, and a client can send from two tasks at once.</para>
    /// <para>When to use: Held by <see cref="SendAsync"/> for the write and the flush.</para>
    /// <para>Expected outcome: Open, except while a send runs. Never disposed, so a late send fails on the closed stream and not on the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    /// <summary>A reader over the stream.</summary>
    /// <remarks>
    /// <para>Purpose: Buffers incoming bytes, so a line can arrive in pieces and several lines can arrive at once.</para>
    /// <para>When to use: Only <see cref="ReceiveAsync"/> reads from it.</para>
    /// <para>Expected outcome: Keeps the bytes after each newline for the next call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly PipeReader _reader;

    /// <summary>The gate that lets one receive or the close use the reader at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the close from completing the reader while a receive holds its buffer, which made the receive throw and could hand the buffer back to the pool while it was being decoded.</para>
    /// <para>When to use: Held by <see cref="ReceiveAsync"/> for its whole run, and by <see cref="DisposeAsync"/> while it completes the reader.</para>
    /// <para>Expected outcome: Open, except while one of them runs. Never disposed, so a late receive can still take it and see the close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SemaphoreSlim _readerGate = new(1, 1);

    /// <summary>Whether this end has been closed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a receive that runs during or after the close report the end instead of failing.</para>
    /// <para>When to use: Set once by <see cref="DisposeAsync"/>, read by <see cref="ReceiveAsync"/>.</para>
    /// <para>Expected outcome: False until the close starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private volatile bool _closed;

    /// <summary>The longest line that this end accepts now, in bytes, not counting the newline.</summary>
    /// <remarks>
    /// <para>Purpose: A connection that has not signed in may send only a small line, and the limit is raised once, to <see cref="SocketLimits.MaxLineBytes"/>, when it has.</para>
    /// <para>When to use: Read by <see cref="ReadLineAsync"/>, set by the constructor and by <see cref="RaiseLineLimit"/>.</para>
    /// <para>Expected outcome: At most <see cref="SocketLimits.MaxLineBytes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _lineLimit;

    /// <summary>The size of the line that the last receive returned.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host count how many bytes a client has sent that its session has not handled yet.</para>
    /// <para>When to use: Read through <see cref="LastReceivedBytes"/>.</para>
    /// <para>Expected outcome: The line and its newline, or zero before the first receive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _lastReceivedBytes;

    /// <summary>Wraps a connection whose handshake has finished.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to make a transport, and it takes a result of <see cref="SecureChannel"/>, so no transport exists over a plain stream.</para>
    /// <para>When to use: By the code that accepts or makes connections, with the result of the handshake.</para>
    /// <para>Expected outcome: A transport ready to send and receive.</para>
    /// </remarks>
    /// <param name="connection">The connection, which this transport now owns.</param>
    /// <param name="lineLimit">The longest line to accept at first, from 1 to <see cref="SocketLimits.MaxLineBytes"/>. Callers that have no sign-in to wait for pass the maximum.</param>
    /// <exception cref="ArgumentOutOfRangeException">The limit is not from 1 to the maximum.</exception>
    internal SocketTransport(SecureConnection connection, int lineLimit = SocketLimits.MaxLineBytes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lineLimit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lineLimit, SocketLimits.MaxLineBytes);
        _lineLimit = lineLimit;
        _connection = connection;
        _stream = connection.Stream;
        _reader = PipeReader.Create(_stream);
    }

    /// <summary>The fingerprint of the certificate of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the proofs of the sign-in. Each side reports the certificate that it sees or uses.</para>
    /// <para>When to use: When a proof is made or checked.</para>
    /// <para>Expected outcome: Thirty-two bytes, the same on both ends when nobody is in between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Fingerprint => _connection.Fingerprint;

    /// <summary>The size of the line that the last receive returned.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the byte count of <see cref="ITransport{TOutgoing, TIncoming}"/> for the cap on what a session has not handled yet.</para>
    /// <para>When to use: Right after a receive, from the task that received.</para>
    /// <para>Expected outcome: The bytes of the line including its newline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastReceivedBytes => Volatile.Read(ref _lastReceivedBytes);

    /// <summary>Raises the line limit to the maximum.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a connection that has signed in send the long lines of a match. It can only rise, and only to <see cref="SocketLimits.MaxLineBytes"/>.</para>
    /// <para>When to use: Once, when the sign-in succeeded.</para>
    /// <para>Expected outcome: Later lines may be up to the maximum. A second call changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RaiseLineLimit() => Volatile.Write(ref _lineLimit, SocketLimits.MaxLineBytes);

    /// <summary>Writes the message and a newline.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the send of <see cref="ITransport{TOutgoing, TIncoming}"/> over the network.</para>
    /// <para>When to use: From the one sending task.</para>
    /// <para>Expected outcome: The line is written. A socket may accept a send or two after the other side closed before it notices.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <exception cref="InvalidOperationException">The encoded message is longer than the limit.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task SendAsync(TOutgoing message, CancellationToken cancellationToken)
    {
        GameLog.Debug("Sending a {0} over a socket", message.GetType().Name);
        byte[] body = MessageCodec.Encode(message);
        if (body.Length > SocketLimits.MaxLineBytes)
        {
            throw new InvalidOperationException("The message is longer than the line limit.");
        }

        byte[] line = [.. body, (byte)'\n'];
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // A write or flush that is cancelled leaves the stream unusable, which ends the connection.
            await _stream.WriteAsync(line, cancellationToken).ConfigureAwait(false);
            await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    /// <summary>Reads the next line and decodes it.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the receive of <see cref="ITransport{TOutgoing, TIncoming}"/>. Two messages in one write are read as two, and one message in two writes as one. A line over the limit fails before it is buffered further.</para>
    /// <para>When to use: From the one receiving task. <see cref="DisposeAsync"/> may run on another task at the same time.</para>
    /// <para>Expected outcome: The message, or null when the other side has closed or this end is closing or closed. A last line with no newline is dropped.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The line is too long or is not a message.</exception>
    /// <exception cref="IOException">The connection failed while this end was open.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Receiving over a socket");
        await _readerGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadLineAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (_closed && exception is IOException or ObjectDisposedException or SocketException)
        {
            // Closing this end breaks the socket under a waiting read. That is the end of the stream, not a failure.
            GameLog.Debug("A receive ended because this end closed");
            return null;
        }
        finally
        {
            _readerGate.Release();
        }
    }

    /// <summary>Closes the connection and the reader.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the socket. A receive running on another task is woken and ends with null before the reader is completed.</para>
    /// <para>When to use: When this end is finished, from either side, also while a receive waits.</para>
    /// <para>Expected outcome: The other side sees the connection end, and any later receive here returns null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        GameLog.Debug("Closing a socket connection");
        _closed = true;
        _connection.Break();
        _reader.CancelPendingRead();
        await _readerGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            await _reader.CompleteAsync().ConfigureAwait(false);
        }
        finally
        {
            _readerGate.Release();
        }

        await _connection.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Reads and decodes one line while the caller holds the reader gate.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the framing of <see cref="ReceiveAsync"/>, so the gate and the close are handled in one place.</para>
    /// <para>When to use: Only from <see cref="ReceiveAsync"/>.</para>
    /// <para>Expected outcome: The message, or null at the end of the stream or once this end is closed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The line is too long or is not a message.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private async Task<TIncoming?> ReadLineAsync(CancellationToken cancellationToken)
    {
        while (!_closed)
        {
            ReadResult result = await _reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            ReadOnlySequence<byte> buffer = result.Buffer;
            if (result.IsCanceled || _closed)
            {
                // Only the close cancels a pending read. Its buffer is left for the close to release.
                _reader.AdvanceTo(buffer.Start);
                return null;
            }

            SequencePosition? end = buffer.PositionOf((byte)'\n');
            ReadOnlySequence<byte> line = end is { } position ? buffer.Slice(0, position) : buffer;
            if (line.Length > Volatile.Read(ref _lineLimit))
            {
                throw new FormatException("A received line is too long.");
            }

            if (end is { } newline)
            {
                Volatile.Write(ref _lastReceivedBytes, (int)line.Length + 1);
                TIncoming message = MessageCodec.Decode<TIncoming>(line.ToArray());
                _reader.AdvanceTo(buffer.GetPosition(1, newline));
                return message;
            }

            _reader.AdvanceTo(buffer.Start, buffer.End);
            if (result.IsCompleted)
            {
                return null;
            }
        }

        return null;
    }
}
