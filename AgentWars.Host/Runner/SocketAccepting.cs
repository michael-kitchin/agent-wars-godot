using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Accepts sockets, runs each handshake in its own task and attaches the finished connections to a session.</summary>
/// <remarks>
/// <para>Purpose: Keeps a client that is slow to finish its handshake from holding up the others, and keeps connections that have not finished from using up the host: no more than <see cref="SecureChannelSettings.MaxHandshakes"/> run at once, no more than <see cref="SecureChannelSettings.MaxHandshakesPerAddress"/> from one address, and each ends after <see cref="SecureChannelSettings.HandshakeTimeout"/>.</para>
/// <para>When to use: By the host mode, for the length of a match.</para>
/// <para>Expected outcome: A failed handshake or a connection that goes wrong closes only its own socket and logs one line with no address and no text of the peer. A broken listener ends only the accepting, and the match goes on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SocketAccepting
{
    /// <summary>Accepts clients and attaches each one until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps accepting for the whole match, so a seat can be reclaimed. If the listener itself breaks, the error is logged by type and the loop ends, and the match goes on with the players that are already connected.</para>
    /// <para>When to use: Started by the host mode, which ignores the cancellation that ends it.</para>
    /// <para>Expected outcome: It runs until the match ends or is cancelled, or the listener breaks. The handshakes still running end with it, and <paramref name="stop"/> is never cancelled by this loop.</para>
    /// </remarks>
    /// <param name="listener">The listener.</param>
    /// <param name="certificate">The certificate of this run.</param>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="stop">Tells this loop when the match is over.</param>
    /// <exception cref="OperationCanceledException">The match ended or was cancelled.</exception>
    public static async Task AcceptAllAsync(SocketListener listener, HostCertificate certificate, HostSession session, CancellationTokenSource stop)
    {
        var running = new HashSet<Task>();
        var limiter = new HandshakeLimiter();
        using var handshakeStop = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        try
        {
            while (true)
            {
                TcpClient client = await listener.AcceptAsync(stop.Token).ConfigureAwait(false);
                string? address = AddressKeyOf(client);
                if (address is null || !limiter.TryEnter(address))
                {
                    GameLog.Info("A client was refused (too many connections without a handshake)");
                    client.Dispose();
                    continue;
                }

                Task task = HandshakeAsync(client, certificate, session, () => limiter.Leave(address), handshakeStop.Token);
                lock (running)
                {
                    running.RemoveWhere(done => done.IsCompleted);
                    running.Add(task);
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The players who are connected keep playing, so this does not end the match. Only the type is logged.
            GameLog.Error("The listener failed, so nobody new can join ({0})", exception.GetType().Name);
        }
        finally
        {
            await handshakeStop.CancelAsync().ConfigureAwait(false);
            Task[] pending;
            lock (running)
            {
                pending = [.. running];
            }

            await Task.WhenAll(pending).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Runs one handshake and attaches the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each connection its own task, so the accept loop never waits for a handshake.</para>
    /// <para>When to use: By <see cref="AcceptAllAsync"/> for each accepted socket.</para>
    /// <para>Expected outcome: The connection is attached, or its socket is closed and one line is logged. Never throws.</para>
    /// </remarks>
    /// <param name="client">The accepted socket, which this method owns.</param>
    /// <param name="certificate">The certificate of this run.</param>
    /// <param name="session">The session to attach the connection to.</param>
    /// <param name="leave">Counts this handshake out of the limits when it ends.</param>
    /// <param name="cancellationToken">Ends the handshake when the match ends.</param>
    private static async Task HandshakeAsync(TcpClient client, HostCertificate certificate, HostSession session, Action leave, CancellationToken cancellationToken)
    {
        SecureConnection connection;
        try
        {
            connection = await SecureChannel.AcceptAsync(client, certificate, TimeProvider.System, cancellationToken).ConfigureAwait(false);
        }
        catch (SecureChannelException)
        {
            GameLog.Info("A client was refused (not a secure connection)");
            return;
        }
        catch (OperationCanceledException)
        {
            // The match ended while the handshake ran.
            return;
        }
        catch (Exception exception)
        {
            // Nothing that one connection does may end the accepting.
            GameLog.Info("A client was refused ({0})", exception.GetType().Name);
            return;
        }
        finally
        {
            leave();
        }

        var transport = new SocketTransport<HostMessage, ClientMessage>(connection);
        try
        {
            await session.AttachAsync(transport, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Only the type is logged, because the text of a connection's exception can quote its address.
            GameLog.Info("A client could not be attached ({0})", exception.GetType().Name);
            await transport.DisposeAsync().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            await transport.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Reads the key of a connection's address.</summary>
    /// <remarks>
    /// <para>Purpose: Names the peer for the limits of one address. The key is never logged.</para>
    /// <para>When to use: Once for each accepted socket.</para>
    /// <para>Expected outcome: The key, or null when the socket is already gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The accepted socket.</param>
    private static string? AddressKeyOf(TcpClient client)
    {
        try
        {
            return client.Client.RemoteEndPoint is IPEndPoint endpoint ? AddressGroup.KeyOf(endpoint.Address) : null;
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            return null;
        }
    }
}
