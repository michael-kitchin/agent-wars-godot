using System.Net.Security;
using System.Net.Sockets;

namespace AgentWars.Host.Transports;

/// <summary>A connection whose handshake has finished.</summary>
/// <remarks>
/// <para>Purpose: Is the only thing that <see cref="SocketTransport{TOutgoing, TIncoming}"/> accepts, so a transport can exist only over an encrypted stream. It carries the fingerprint of the certificate that this side saw or used.</para>
/// <para>When to use: Made by <see cref="SecureChannel"/>. Handed to a transport, which then owns it.</para>
/// <para>Expected outcome: An authenticated stream. A client's connection counts as unchecked until the sign-in has compared the fingerprint.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SecureConnection : IAsyncDisposable
{
    /// <summary>The socket under the stream.</summary>
    /// <remarks>
    /// <para>Purpose: Closing it breaks a read that waits.</para>
    /// <para>When to use: By the transport that owns this connection.</para>
    /// <para>Expected outcome: Connected until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TcpClient _client;

    /// <summary>Wraps a finished handshake.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the socket, the stream and the fingerprint together.</para>
    /// <para>When to use: By <see cref="SecureChannel"/> only.</para>
    /// <para>Expected outcome: A connection that owns both parts.</para>
    /// </remarks>
    /// <param name="client">The connected socket.</param>
    /// <param name="stream">The authenticated stream over it.</param>
    /// <param name="fingerprint">The SHA-256 hash of the certificate, 32 bytes.</param>
    internal SecureConnection(TcpClient client, SslStream stream, byte[] fingerprint)
    {
        _client = client;
        Stream = stream;
        Fingerprint = fingerprint;
    }

    /// <summary>The authenticated stream.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the lines. It allows one write at a time.</para>
    /// <para>When to use: By the transport.</para>
    /// <para>Expected outcome: Open until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal SslStream Stream { get; }

    /// <summary>The SHA-256 hash of the certificate of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the proofs of the sign-in. The host uses its own certificate's and the client the one it received, so a certificate swapped on the way gives different values.</para>
    /// <para>When to use: When a proof is made or checked.</para>
    /// <para>Expected outcome: Thirty-two bytes. Do not change them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[] Fingerprint { get; }

    /// <summary>Breaks the connection under a waiting read, after the bytes already sent.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a close wake a read before the stream is disposed, and keeps the close from becoming a reset. A socket closed with a read pending, or with received bytes nobody read, is reset, and Windows then drops what the peer has received and not read yet, such as a goodbye sent just before the close. Ending the sending side first keeps .NET from aborting the socket, and discarding the unread bytes keeps the system from resetting it.</para>
    /// <para>When to use: First in the close of the transport. Pass true only while no read runs, because the bytes are taken from the socket itself.</para>
    /// <para>Expected outcome: The peer reads everything sent and then the end of the stream. Pending reads and writes here fail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="discardUnread">True to discard the bytes that arrived and were not read, such as the session tickets that a TLS 1.3 host sends after the handshake.</param>
    internal void Break(bool discardUnread)
    {
        try
        {
            if (_client.Client is { } socket)
            {
                socket.Shutdown(SocketShutdown.Send);
                if (discardUnread)
                {
                    Discard(socket);
                }
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The socket is already broken or closed, so there is nothing to end gracefully.
        }

        _client.Dispose();
    }

    /// <summary>Takes the bytes that wait on the socket, without blocking.</summary>
    /// <remarks>
    /// <para>Purpose: A socket closed with unread bytes is reset. The amount is bounded, so a peer that keeps sending cannot hold the close.</para>
    /// <para>When to use: By <see cref="Break"/>, while nothing reads.</para>
    /// <para>Expected outcome: Nothing waits on the socket, unless the peer sent more than the bound.</para>
    /// </remarks>
    /// <param name="socket">The socket, whose sending side has ended.</param>
    /// <exception cref="SocketException">The socket failed.</exception>
    private static void Discard(Socket socket)
    {
        byte[] scrap = new byte[16 * 1024];
        long left = SocketLimits.MaxLineBytes;
        while (left > 0 && socket.Available > 0)
        {
            int read = socket.Receive(scrap, (int)Math.Min(scrap.Length, Math.Min(left, socket.Available)), SocketFlags.None);
            if (read <= 0)
            {
                return;
            }

            left -= read;
        }
    }

    /// <summary>Closes the stream and the socket.</summary>
    /// <remarks>
    /// <para>Purpose: Releases both. A failure to say goodbye on a socket that is already gone is not an error.</para>
    /// <para>When to use: When the transport closes, once nothing reads from the stream.</para>
    /// <para>Expected outcome: Both parts are closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await Stream.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or SocketException)
        {
            // The peer or this end already broke the connection, so there is no one to say goodbye to.
        }

        _client.Dispose();
    }
}
