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
    /// <para>When to use: From the one receiving task.</para>
    /// <para>Expected outcome: The message, or null when the other side has closed. A last line with no newline is dropped.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The line is too long or is not a message.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Receiving over a socket");
        while (true)
        {
            ReadResult result = await _reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            ReadOnlySequence<byte> buffer = result.Buffer;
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
    }

    /// <summary>Closes the connection and the reader.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the socket.</para>
    /// <para>When to use: When this end is finished, from either side.</para>
    /// <para>Expected outcome: The other side sees the connection end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        GameLog.Debug("Closing a socket connection");
        _client.Dispose();
        await _reader.CompleteAsync().ConfigureAwait(false);
    }
}
