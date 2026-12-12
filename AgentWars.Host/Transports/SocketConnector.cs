using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>Connects a client to a host on this machine.</summary>
/// <remarks>
/// <para>Purpose: Retries until a host is listening, so either process may start first.</para>
/// <para>When to use: In the console program's join mode.</para>
/// <para>Expected outcome: The client's end of a connection.</para>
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
    /// <para>Purpose: Each failed try is logged and the next one starts after a short delay. The socket of a failed try is disposed.</para>
    /// <para>When to use: Once for each client.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="port">The host's port.</param>
    /// <param name="timeout">How long to keep trying.</param>
    /// <param name="cancellationToken">Ends the tries early.</param>
    /// <exception cref="TimeoutException">No host answered within the timeout.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(int port, TimeSpan timeout, CancellationToken cancellationToken)
    {
        GameLog.Debug("Connecting to port {0} for up to {1} ms", port, timeout.TotalMilliseconds);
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
                    var transport = new SocketTransport<ClientMessage, HostMessage>(client);
                    kept = true;
                    return transport;
                }
                catch (SocketException exception)
                {
                    GameLog.Error(exception, "No host on port {0} yet", port);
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
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Error(exception, "No host answered on port {0}", port);
            throw new TimeoutException($"No host answered on port {port}.", exception);
        }
    }
}
