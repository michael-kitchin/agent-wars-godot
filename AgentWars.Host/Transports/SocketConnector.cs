using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>Connects a client to a host.</summary>
/// <remarks>
/// <para>Purpose: Makes one attempt to open a socket to a host name or address and runs the handshake of an encrypted connection. Retrying is the caller's choice, through <see cref="ConnectionRetry"/>.</para>
/// <para>When to use: By the console program's join mode, the join screen's connection and the tests.</para>
/// <para>Expected outcome: The client's end of an encrypted connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SocketConnector
{
    /// <summary>The name that stands for this computer.</summary>
    /// <remarks>
    /// <para>Purpose: The convenience calls below connect to this computer through the IPv4 loopback address.</para>
    /// <para>When to use: By <see cref="ConnectSecureAsync(int, TimeSpan, CancellationToken)"/>.</para>
    /// <para>Expected outcome: <c>127.0.0.1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ThisComputer = "127.0.0.1";

    /// <summary>Connects to a host on this computer, retrying until the timeout.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the call that tests and the console's join mode use when the host listens on this computer.</para>
    /// <para>When to use: Once for each client.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="port">The host's port.</param>
    /// <param name="timeout">How long to keep trying to connect.</param>
    /// <param name="cancellationToken">Ends the tries early.</param>
    /// <exception cref="TimeoutException">No host answered within the timeout.</exception>
    /// <exception cref="SecureChannelException">Something answered that is not an Agent Wars host.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(int port, TimeSpan timeout, CancellationToken cancellationToken) =>
        await ConnectSecureAsync(port, timeout, cancellationToken).ConfigureAwait(false);

    /// <summary>Connects to a host on this computer and keeps the type that holds the fingerprint.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the sign-in read the fingerprint of the certificate that the host showed. Only the socket is retried, and a failed handshake is not.</para>
    /// <para>When to use: When the caller needs <see cref="SocketTransport{TOutgoing, TIncoming}.Fingerprint"/> and the host is on this computer.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="port">The host's port.</param>
    /// <param name="timeout">How long to keep trying to connect.</param>
    /// <param name="cancellationToken">Ends the tries early.</param>
    /// <exception cref="TimeoutException">No host answered within the timeout.</exception>
    /// <exception cref="SecureChannelException">Something answered that is not an Agent Wars host.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<SocketTransport<ClientMessage, HostMessage>> ConnectSecureAsync(int port, TimeSpan timeout, CancellationToken cancellationToken)
    {
        GameLog.Debug("Connecting to port {0} for up to {1} ms", port, timeout.TotalMilliseconds);
        TcpClient connected = await ConnectionRetry.RunAsync(token => OpenAsync(new HostAddress(ThisComputer, port), token), timeout, cancellationToken).ConfigureAwait(false);
        return await ShakeHandsAsync(connected, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Makes one attempt to connect to a host and shake hands.</summary>
    /// <remarks>
    /// <para>Purpose: The single attempt for a caller that does its own retrying, such as the reconnecting connection of the client.</para>
    /// <para>When to use: Once for each attempt.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="address">The host's name or address and port.</param>
    /// <param name="cancellationToken">Ends the attempt.</param>
    /// <exception cref="SocketException">No host answered. The text of it can hold the address, so it must not be logged.</exception>
    /// <exception cref="SecureChannelException">Something answered that is not an Agent Wars host.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<SocketTransport<ClientMessage, HostMessage>> ConnectOnceAsync(HostAddress address, CancellationToken cancellationToken)
    {
        GameLog.Debug("Connecting to port {0}", address.Port);
        TcpClient connected = await OpenAsync(address, cancellationToken).ConfigureAwait(false);
        return await ShakeHandsAsync(connected, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Opens the plain socket once.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the one attempt apart from the handshake. The socket of a failed attempt is disposed.</para>
    /// <para>When to use: By the connect calls above.</para>
    /// <para>Expected outcome: A connected socket that the caller owns.</para>
    /// </remarks>
    /// <param name="address">The host's name or address and port.</param>
    /// <param name="cancellationToken">Ends the attempt.</param>
    /// <exception cref="SocketException">The connection failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private static async Task<TcpClient> OpenAsync(HostAddress address, CancellationToken cancellationToken)
    {
        var client = new TcpClient();
        try
        {
            await client.ConnectAsync(address.Host, address.Port, cancellationToken).ConfigureAwait(false);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>Runs the handshake on a connected socket.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a socket into an encrypted transport. The socket is disposed when the handshake fails.</para>
    /// <para>When to use: By the connect calls above.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="connected">The connected socket, which this method now owns.</param>
    /// <param name="cancellationToken">Ends the handshake.</param>
    /// <exception cref="SecureChannelException">The handshake failed.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private static async Task<SocketTransport<ClientMessage, HostMessage>> ShakeHandsAsync(TcpClient connected, CancellationToken cancellationToken)
    {
        SecureConnection connection = await SecureChannel.ConnectAsync(connected, TimeProvider.System, cancellationToken).ConfigureAwait(false);
        return new SocketTransport<ClientMessage, HostMessage>(connection);
    }
}
