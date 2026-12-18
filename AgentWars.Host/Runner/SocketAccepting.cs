using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Accepts sockets, runs each handshake in its own task and attaches the finished connections to a session.</summary>
/// <remarks>
/// <para>Purpose: Keeps a client that is slow to finish its handshake from holding up the others, and keeps connections that have not finished from using up the host: no more than <see cref="SecureChannelSettings.MaxHandshakes"/> run at once, and each ends after <see cref="SecureChannelSettings.HandshakeTimeout"/>.</para>
/// <para>When to use: By the host mode, for the length of a match.</para>
/// <para>Expected outcome: A failed handshake closes only its own socket and logs one line with no address and no text of the peer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SocketAccepting
{
    /// <summary>Accepts clients and attaches each one until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps accepting for the whole match, so a seat can be reclaimed. If accepting itself fails, the error is logged by type and the match is cancelled, because nobody could join any more.</para>
    /// <para>When to use: Started by the host mode, which ignores the cancellation that ends it.</para>
    /// <para>Expected outcome: It runs until the match ends or is cancelled, or accepting fails. The handshakes still running end with it.</para>
    /// </remarks>
    /// <param name="listener">The listener.</param>
    /// <param name="certificate">The certificate of this run.</param>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="stop">Ends the match if the listener fails, and tells this loop when the match is over.</param>
    /// <exception cref="OperationCanceledException">The match ended or was cancelled.</exception>
    public static async Task AcceptAllAsync(SocketListener listener, HostCertificate certificate, HostSession session, CancellationTokenSource stop)
    {
        var running = new HashSet<Task>();
        using var handshakes = new SemaphoreSlim(SecureChannelSettings.MaxHandshakes, SecureChannelSettings.MaxHandshakes);
        try
        {
            while (true)
            {
                TcpClient client = await listener.AcceptAsync(stop.Token).ConfigureAwait(false);
                if (!handshakes.Wait(0))
                {
                    GameLog.Info("A client was refused (too many connections without a handshake)");
                    client.Dispose();
                    continue;
                }

                Task task = HandshakeAsync(client, certificate, session, handshakes, stop.Token);
                lock (running)
                {
                    running.RemoveWhere(done => done.IsCompleted);
                    running.Add(task);
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            GameLog.Info("The listener failed, so the match is cancelled ({0})", exception.GetType().Name);
            await stop.CancelAsync().ConfigureAwait(false);
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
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
    /// <param name="handshakes">The count of handshakes that run, released when this one ends.</param>
    /// <param name="cancellationToken">Ends the handshake when the match ends.</param>
    private static async Task HandshakeAsync(TcpClient client, HostCertificate certificate, HostSession session, SemaphoreSlim handshakes, CancellationToken cancellationToken)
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
        finally
        {
            handshakes.Release();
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
}
