using System.Buffers;
using System.IO.Pipelines;
using System.Net.Sockets;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Transports;

/// <summary>The lines of one encrypted connection, apart from what the lines mean.</summary>
/// <remarks>
/// <para>Purpose: Holds the framing, the limits and the close of a connection once, so that a connection can change the kind of messages it carries, from the sign-in messages to the game's, without a second stream or a lost buffer. Each line is UTF-8 and ends in a newline, and is at most <see cref="SocketLimits.MaxLineBytes"/> long.</para>
/// <para>When to use: Made only by <see cref="SocketTransport{TOutgoing, TIncoming}"/> over a <see cref="SecureConnection"/>, so no line exists over a plain stream.</para>
/// <para>Expected outcome: Lines arrive whole whatever way the network splits or joins writes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SocketLine : IAsyncDisposable
{
    /// <summary>The connection after its handshake.</summary>
    /// <remarks>
    /// <para>Purpose: Owns the socket and the encrypted stream.</para>
    /// <para>When to use: Closed by <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Authenticated when the line is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SecureConnection _connection;

    /// <summary>A reader over the stream.</summary>
    /// <remarks>
    /// <para>Purpose: Buffers incoming bytes, so a line can arrive in pieces and several lines can arrive at once.</para>
    /// <para>When to use: Only <see cref="ReceiveAsync"/> reads from it, never the stream itself, or buffered bytes are missed.</para>
    /// <para>Expected outcome: Keeps the bytes after each newline for the next call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly PipeReader _reader;

    /// <summary>The gate that lets one send write at a time.</summary>
    /// <remarks>
    /// <para>Purpose: An encrypted stream throws when a second write starts before the first has finished, and a client can send from two tasks at once.</para>
    /// <para>When to use: Held by <see cref="SendAsync"/> for the write and the flush.</para>
    /// <para>Expected outcome: Open, except while a send runs. Never disposed, so a late send fails on the closed stream and not on the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    /// <summary>The gate that lets one receive or the close use the reader at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the close from completing the reader while a receive holds its buffer.</para>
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
    /// <para>Purpose: A connection that has not signed in may send only a small line, and the limit is raised once when it has.</para>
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

    /// <summary>All bytes that the reader has taken from the stream.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Progress"/>, so a message that arrives slowly still shows that the peer is alive.</para>
    /// <para>When to use: Added to by <see cref="ReadLineAsync"/> and read through <see cref="Progress"/>, from any task.</para>
    /// <para>Expected outcome: Only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _received;

    /// <summary>The bytes that the reader holds and has not returned as a line.</summary>
    /// <remarks>
    /// <para>Purpose: Tells new bytes from bytes that were counted already, and whether a line has begun and not ended.</para>
    /// <para>When to use: Written by <see cref="ReadLineAsync"/> and read through <see cref="Progress"/>, from any task.</para>
    /// <para>Expected outcome: Zero between lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _retained;

    /// <summary>Wraps a connection whose handshake has finished.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to make a line, and it takes a result of <see cref="SecureChannel"/>.</para>
    /// <para>When to use: By <see cref="SocketTransport{TOutgoing, TIncoming}"/> only.</para>
    /// <para>Expected outcome: Lines ready to send and receive.</para>
    /// </remarks>
    /// <param name="connection">The connection, which this line now owns.</param>
    /// <param name="lineLimit">The longest line to accept at first, from 1 to <see cref="SocketLimits.MaxLineBytes"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The limit is not from 1 to the maximum.</exception>
    public SocketLine(SecureConnection connection, int lineLimit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lineLimit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lineLimit, SocketLimits.MaxLineBytes);
        _lineLimit = lineLimit;
        _connection = connection;
        _reader = PipeReader.Create(connection.Stream);
    }

    /// <summary>The fingerprint of the certificate of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the proofs of the sign-in. Each side reports the certificate that it sees or uses.</para>
    /// <para>When to use: When a proof is made or checked.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Fingerprint => _connection.Fingerprint;

    /// <summary>The size of the line that the last receive returned.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the cap on what a session has not handled yet.</para>
    /// <para>When to use: Right after a receive, from the task that received.</para>
    /// <para>Expected outcome: The bytes of the line including its newline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastReceivedBytes => Volatile.Read(ref _lastReceivedBytes);

    /// <summary>What has been received so far.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the heartbeat, which counts any received byte as a sign of life and bounds the time that one line may take.</para>
    /// <para>When to use: From any task.</para>
    /// <para>Expected outcome: The total of bytes and whether a line is half read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReceiveProgress Progress => new(Interlocked.Read(ref _received), Interlocked.Read(ref _retained) > 0);

    /// <summary>Raises the line limit to the maximum.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a connection that has signed in send the long lines of a match. It can only rise.</para>
    /// <para>When to use: Once, when the sign-in succeeded.</para>
    /// <para>Expected outcome: Later lines may be up to the maximum. A second call changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RaiseLineLimit() => Volatile.Write(ref _lineLimit, SocketLimits.MaxLineBytes);

    /// <summary>Writes the body and a newline.</summary>
    /// <remarks>
    /// <para>Purpose: Sends one line at a time, whatever the number of tasks that send.</para>
    /// <para>When to use: By the transport's send.</para>
    /// <para>Expected outcome: The line is written and flushed.</para>
    /// </remarks>
    /// <param name="body">The encoded message, without a newline.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <exception cref="InvalidOperationException">The body is longer than the line limit.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task SendAsync(byte[] body, CancellationToken cancellationToken)
    {
        if (body.Length > SocketLimits.MaxLineBytes)
        {
            throw new InvalidOperationException("The message is longer than the line limit.");
        }

        byte[] line = [.. body, (byte)'\n'];
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // A write or flush that is cancelled leaves the stream unusable, which ends the connection.
            await _connection.Stream.WriteAsync(line, cancellationToken).ConfigureAwait(false);
            await _connection.Stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    /// <summary>Reads the next line.</summary>
    /// <remarks>
    /// <para>Purpose: Two lines in one write are read as two, and one line in two writes as one. A line over the limit fails before it is buffered further.</para>
    /// <para>When to use: From the one receiving task. <see cref="DisposeAsync"/> may run on another task at the same time.</para>
    /// <para>Expected outcome: The line without its newline, or null when the other side has closed or this end is closing or closed. A last line with no newline is dropped.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The line is too long.</exception>
    /// <exception cref="IOException">The connection failed while this end was open.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<byte[]?> ReceiveAsync(CancellationToken cancellationToken)
    {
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
        _closed = true;

        // With no receive running, the close holds the reader gate already and may take unread bytes from the socket.
        bool idle = _readerGate.Wait(0);
        _connection.Break(discardUnread: idle);
        _reader.CancelPendingRead();
        if (!idle)
        {
            await _readerGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        }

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

    /// <summary>Reads one line while the caller holds the reader gate.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the framing of <see cref="ReceiveAsync"/>, so the gate and the close are handled in one place.</para>
    /// <para>When to use: Only from <see cref="ReceiveAsync"/>.</para>
    /// <para>Expected outcome: The line, or null at the end of the stream or once this end is closed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <exception cref="FormatException">The line is too long.</exception>
    /// <exception cref="IOException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private async Task<byte[]?> ReadLineAsync(CancellationToken cancellationToken)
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

            Interlocked.Add(ref _received, buffer.Length - Interlocked.Read(ref _retained));
            SequencePosition? end = buffer.PositionOf((byte)'\n');
            ReadOnlySequence<byte> line = end is { } position ? buffer.Slice(0, position) : buffer;
            if (line.Length > Volatile.Read(ref _lineLimit))
            {
                throw new FormatException("A received line is too long.");
            }

            if (end is { } newline)
            {
                Volatile.Write(ref _lastReceivedBytes, (int)line.Length + 1);
                Interlocked.Exchange(ref _retained, buffer.Length - line.Length - 1);
                byte[] bytes = line.ToArray();
                _reader.AdvanceTo(buffer.GetPosition(1, newline));
                return bytes;
            }

            Interlocked.Exchange(ref _retained, buffer.Length);
            _reader.AdvanceTo(buffer.Start, buffer.End);
            if (result.IsCompleted)
            {
                return null;
            }
        }

        return null;
    }
}
