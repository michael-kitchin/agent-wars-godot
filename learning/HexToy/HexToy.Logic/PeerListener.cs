using System.Net;
using System.Net.Sockets;

namespace HexToy.Logic;

/// <summary>Waits on the loopback address for one copy of the toy to connect.</summary>
/// <remarks>
/// <para>Purpose: The host side of the link. It listens on <see cref="IPAddress.Loopback"/> only, so no other machine can connect.</para>
/// <para>When to use: Create it, read <see cref="Port"/> if the port was zero, then accept once.</para>
/// <para>Expected outcome: Releases the port when disposed.</para>
/// </remarks>
public sealed class PeerListener : IDisposable
{
    /// <summary>The socket that waits for the peer.</summary>
    /// <remarks>
    /// <para>Purpose: Is kept so that it can accept once and then be stopped.</para>
    /// <para>When to use: From this type's members only.</para>
    /// <para>Expected outcome: Listening from construction until the listener is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TcpListener _listener;

    /// <summary>Starts listening on the loopback address.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the port straight away, so a connect that arrives before the accept call waits in the queue.</para>
    /// <para>When to use: Once per host copy. Port zero picks a free port.</para>
    /// <para>Expected outcome: A listening socket.</para>
    /// </remarks>
    /// <exception cref="SocketException">The port is in use or cannot be opened.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The port is outside 0 to 65535.</exception>
    public PeerListener(int port)
    {
        _listener = new TcpListener(IPAddress.Loopback, port);
        _listener.Start();
    }

    /// <summary>The port the listener actually uses.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the caller which port zero turned into.</para>
    /// <para>When to use: After construction.</para>
    /// <para>Expected outcome: A port from 1 to 65535.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>Waits for one peer to connect.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the host's side of the link.</para>
    /// <para>When to use: Once, from a background task.</para>
    /// <para>Expected outcome: A link that the caller owns and must dispose.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled while waiting.</exception>
    /// <exception cref="ObjectDisposedException">The listener was disposed while waiting.</exception>
    public async Task<PeerLink> AcceptAsync(CancellationToken cancellationToken)
    {
        TcpClient client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
        return new PeerLink(client);
    }

    /// <summary>Stops listening and releases the port.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the port for the next run.</para>
    /// <para>When to use: When the host is done accepting.</para>
    /// <para>Expected outcome: Links already accepted stay open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _listener.Stop();
}
