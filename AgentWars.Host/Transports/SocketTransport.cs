using System.Buffers;
using System.IO.Pipelines;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>One end of a TCP connection that carries one JSON message on each line.</summary>
/// <remarks>
/// <para>Purpose: Carries the protocol between processes. Each message is one line of UTF-8 JSON ending in a newline, at most <see cref="SocketLimits.MaxLineBytes"/> long.</para>
/// <para>When to use: Made by <see cref="SocketListener"/> and <see cref="SocketConnector"/>.</para>
/// <para>Expected outcome: Messages arrive whole whatever way the network splits or joins writes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TOutgoing">The base type of messages this end sends.</typeparam>
/// <typeparam name="TIncoming">The base type of messages this end receives.</typeparam>
public sealed class SocketTransport<TOutgoing, TIncoming> : ITransport<TOutgoing, TIncoming>
    where TOutgoing : class
    where TIncoming : class
{
    /// <summary>The connected client.</summary>
    /// <remarks>
    /// <para>Purpose: Owns the socket.</para>
    /// <para>When to use: Closed by <see cref="DisposeAsync"/>, which also closes the stream.</para>
    /// <para>Expected outcome: Connected when the transport is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TcpClient _client;

    /// <summary>The network stream.</summary>
    /// <remarks>
    /// <para>Purpose: Writes outgoing lines.</para>
    /// <para>When to use: Only <see cref="SendAsync"/> writes to it. Read through <see cref="_reader"/>, never from the stream, or buffered bytes are missed.</para>
    /// <para>Expected outcome: The stream of <see cref="_client"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly NetworkStream _stream;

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

    /// <summary>Wraps a connected client.</summary>
    /// <remarks>
    /// <para>Purpose: Turns off the delay that groups small writes, because each message is one write that should leave at once.</para>
    /// <para>When to use: By the listener and the connector, with a client that is already connected.</para>
    /// <para>Expected outcome: A transport ready to send and receive.</para>
    /// </remarks>
    /// <param name="client">The connected client, which this transport now owns.</param>
    /// <exception cref="System.Net.Sockets.SocketException">The connection was reset before this call.</exception>
    /// <exception cref="InvalidOperationException">The client is not connected.</exception>
    internal SocketTransport(TcpClient client)
    {
        _client = client;
        _client.NoDelay = true;
        _stream = client.GetStream();
        _reader = PipeReader.Create(_stream);
    }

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
        await _stream.WriteAsync(line, cancellationToken).ConfigureAwait(false);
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
        _client.Dispose();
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
            if (line.Length > SocketLimits.MaxLineBytes)
            {
                throw new FormatException("A received line is too long.");
            }

            if (end is { } newline)
            {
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
