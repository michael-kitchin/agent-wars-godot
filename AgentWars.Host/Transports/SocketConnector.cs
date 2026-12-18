using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>Connects a client to a host on this machine.</summary>
/// <remarks>
/// <para>Purpose: Retries until a host is listening, so either process may start first, and then runs the handshake of an encrypted connection.</para>
/// <para>When to use: In the console program's join mode, and in tests.</para>
/// <para>Expected outcome: The client's end of an encrypted connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SocketConnector
{
    /// <summary>How long to wait between tries.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a joiner that started first from retrying without a pause.</para>
    /// <para>When to use: Between a failed try and the next one.</para>
    /// <para>Expected outcome: A quarter of a second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);

    /// <summary>Connects to the loopback port, retrying until the timeout.</summary>
    /// <remarks>
    /// <para>Purpose: Each failed try is logged and the next one starts after a short delay. The socket of a failed try is disposed. A handshake that fails is not retried, because a host that answers with something else will not change its mind.</para>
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

    /// <summary>Connects like <see cref="ConnectAsync"/> and keeps the type that holds the fingerprint.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the sign-in read the fingerprint of the certificate that the host showed.</para>
    /// <para>When to use: When the caller needs <see cref="SocketTransport{TOutgoing, TIncoming}.Fingerprint"/>.</para>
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
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        TcpClient connected = await ConnectSocketAsync(port, limit.Token, cancellationToken).ConfigureAwait(false);
        SecureConnection connection = await SecureChannel.ConnectAsync(connected, TimeProvider.System, cancellationToken).ConfigureAwait(false);
        return new SocketTransport<ClientMessage, HostMessage>(connection);
    }

    /// <summary>Opens the plain socket, retrying until the limit.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the retry loop apart from the handshake.</para>
    /// <para>When to use: By <see cref="ConnectSecureAsync"/> only.</para>
    /// <para>Expected outcome: A connected socket that the caller owns.</para>
    /// </remarks>
    /// <param name="port">The host's port.</param>
    /// <param name="limit">Ends the tries when the time is up.</param>
    /// <param name="cancellationToken">The caller's own token.</param>
    /// <exception cref="TimeoutException">No host answered in time.</exception>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    private static async Task<TcpClient> ConnectSocketAsync(int port, CancellationToken limit, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                var client = new TcpClient();
                bool kept = false;
                try
                {
                    await client.ConnectAsync(IPAddress.Loopback, port, limit).ConfigureAwait(false);
                    kept = true;
                    return client;
                }
                catch (SocketException exception)
                {
                    GameLog.Info("No host on port {0} yet ({1})", port, exception.SocketErrorCode);
                }
                finally
                {
                    if (!kept)
                    {
                        client.Dispose();
                    }
                }

                await Task.Delay(RetryDelay, limit).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Info("No host answered on port {0}", port);
            throw new TimeoutException($"No host answered on port {port}.", exception);
        }
    }
}
