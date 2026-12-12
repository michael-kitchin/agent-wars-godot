using System.Net;
using System.Net.Sockets;
using System.Text;

namespace HexToy.Logic;

/// <summary>A connection to the other copy, carrying one JSON message for each line.</summary>
/// <remarks>
/// <para>Purpose: Moves <see cref="PeerMessage"/> lines over a loopback socket, in UTF-8 without a byte order mark and with <c>\n</c> line endings.</para>
/// <para>When to use: Get one from <see cref="PeerListener.AcceptAsync"/> or <see cref="ConnectAsync"/>, then send and receive.</para>
/// <para>Expected outcome: Closes the socket when disposed. It does not limit line length, which is acceptable only for a loopback toy; a link that faced a network would have to.</para>
/// </remarks>
public sealed class PeerLink : IDisposable
{
    /// <summary>The text encoding of the link, without a byte order mark.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a stray mark from breaking the first line of JSON.</para>
    /// <para>When to use: For both sending and receiving.</para>
    /// <para>Expected outcome: Both sides read exactly what was written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Pause between two connection attempts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a waiting joiner from spinning.</para>
    /// <para>When to use: After a refused attempt.</para>
    /// <para>Expected outcome: Four attempts a second at most.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);

    /// <summary>The connection this link owns.</summary>
    /// <remarks>
    /// <para>Purpose: Is kept so that disposing the link closes the socket.</para>
    /// <para>When to use: Only from <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: Open until the link is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TcpClient _client;

    /// <summary>The connection's byte stream.</summary>
    /// <remarks>
    /// <para>Purpose: Carries outgoing lines.</para>
    /// <para>When to use: Only from <see cref="SendAsync"/>.</para>
    /// <para>Expected outcome: Closes with the link.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly NetworkStream _stream;

    /// <summary>Splits incoming bytes into lines.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps text that arrived early buffered between two receives.</para>
    /// <para>When to use: Only from <see cref="ReceiveAsync"/>.</para>
    /// <para>Expected outcome: Closes with the link.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly StreamReader _reader;

    /// <summary>Wraps an open connection.</summary>
    /// <remarks>
    /// <para>Purpose: Takes ownership of the client so it is closed with the link.</para>
    /// <para>When to use: Only from this assembly's listener and connect code.</para>
    /// <para>Expected outcome: A link ready to send and receive.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The client is not connected.</exception>
    internal PeerLink(TcpClient client)
    {
        _client = client;
        _stream = client.GetStream();
        _reader = new StreamReader(_stream, Utf8, detectEncodingFromByteOrderMarks: false);
    }

    /// <summary>Connects to a host on the loopback address, retrying while it is not listening yet.</summary>
    /// <remarks>
    /// <para>Purpose: Lets either copy start first. A refused connection is retried every 250 ms with a new client, and the whole attempt, including one in progress, ends at the timeout.</para>
    /// <para>When to use: From a background task on the joining copy.</para>
    /// <para>Expected outcome: A link that the caller owns and must dispose. Every failed client is disposed.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The port is outside 1 to 65535, or the timeout is negative or too long for a timer.</exception>
    /// <exception cref="TimeoutException">No connection was made before the timeout.</exception>
    /// <exception cref="OperationCanceledException">The caller's token was cancelled.</exception>
    public static async Task<PeerLink> ConnectAsync(int port, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            while (true)
            {
                var client = new TcpClient();
                bool kept = false;
                try
                {
                    await client.ConnectAsync(IPAddress.Loopback, port, limit.Token).ConfigureAwait(false);
                    var link = new PeerLink(client);
                    kept = true;
                    return link;
                }
                catch (SocketException)
                {
                    // Refused because the host is not listening yet; wait and try with a new client.
                }
                finally
                {
                    if (!kept)
                    {
                        client.Dispose();
                    }
                }

                await Task.Delay(RetryDelay, limit.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"No peer accepted a connection on port {port} within {timeout}.");
        }
    }

    /// <summary>Sends one message as one line.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the encoded message followed by <c>\n</c>.</para>
    /// <para>When to use: After connecting.</para>
    /// <para>Expected outcome: The line is flushed to the socket.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The message is null.</exception>
    /// <exception cref="IOException">The other side has closed the connection.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task SendAsync(PeerMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        byte[] bytes = Utf8.GetBytes(PeerMessageCodec.Encode(message) + "\n");
        await _stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Waits for the next message.</summary>
    /// <remarks>
    /// <para>Purpose: Reads one line and decodes it.</para>
    /// <para>When to use: In a loop, until it returns null.</para>
    /// <para>Expected outcome: The message, or null when the other side has closed the connection.</para>
    /// </remarks>
    /// <exception cref="FormatException">The line is not a valid message.</exception>
    /// <exception cref="IOException">The connection was reset.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<PeerMessage?> ReceiveAsync(CancellationToken cancellationToken)
    {
        string? line = await _reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        return line is null ? null : PeerMessageCodec.Decode(line);
    }

    /// <summary>Closes the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the socket and tells the other side that nothing more will come.</para>
    /// <para>When to use: When the exchange is over, or the copy exits.</para>
    /// <para>Expected outcome: The other side's receive returns null once it has read what was sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _reader.Dispose();
        _client.Dispose();
    }
}
