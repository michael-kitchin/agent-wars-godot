using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Accepts sockets, runs each handshake and sign-in in its own task and attaches the signed-in connections to a session.</summary>
/// <remarks>
/// <para>Purpose: Keeps a client that is slow to finish its handshake or its sign-in from holding up the others, and keeps connections that have not finished from using up the host: no more than <see cref="SecureChannelSettings.MaxHandshakes"/> run at once, no more than <see cref="SecureChannelSettings.MaxHandshakesPerAddress"/> from one address, and each ends after <see cref="SecureChannelSettings.HandshakeTimeout"/>, the handshake and the sign-in together. Nothing unsigned reaches the session.</para>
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
    /// <param name="gate">The gate that admits signed-in connections.</param>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="stop">Tells this loop when the match is over.</param>
    /// <exception cref="OperationCanceledException">The match ended or was cancelled.</exception>
    public static async Task AcceptAllAsync(SocketListener listener, HostCertificate certificate, ConnectionGate gate, IClientSink session, CancellationTokenSource stop)
    {
        var running = new HashSet<Task>();
        var limiter = new HandshakeLimiter();
        var context = new AcceptContext(certificate, gate, session);
        using var handshakeStop = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        try
        {
            while (true)
            {
                TcpClient client = await listener.AcceptAsync(stop.Token).ConfigureAwait(false);
                string? address = AddressKeyOf(client);
                if (address is null || !limiter.TryEnter(address))
                {
                    gate.Refusals.Record(RefusalReason.TooManyConnections);
                    client.Dispose();
                    continue;
                }

                Task task = HandshakeAsync(client, address, context, () => limiter.Leave(address), handshakeStop.Token);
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
            gate.Refusals.Flush();
        }
    }

    /// <summary>Runs one handshake and one sign-in, and attaches the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each connection its own task, so the accept loop never waits for a handshake or a sign-in. The ten seconds of an unsigned connection cover both.</para>
    /// <para>When to use: By <see cref="AcceptAllAsync"/> for each accepted socket.</para>
    /// <para>Expected outcome: The connection is attached, or its socket is closed and the refusal is counted. Never throws.</para>
    /// </remarks>
    /// <param name="client">The accepted socket, which this method owns.</param>
    /// <param name="address">The key of the peer's address, for the limits. Never logged.</param>
    /// <param name="context">The certificate, the gate and the session.</param>
    /// <param name="leave">Counts this connection out of the limits when its sign-in ends.</param>
    /// <param name="stopToken">Ends the connection when the match ends.</param>
    private static async Task HandshakeAsync(TcpClient client, string address, AcceptContext context, Action leave, CancellationToken stopToken)
    {
        GateAdmission? admission;
        try
        {
            // The handshake has its own ten seconds inside the secure channel, and the sign-in gets ten more from the moment the handshake is done, so a host that is busy for a moment during the handshake does not leave the player no time to sign in.
            SecureConnection connection = await SecureChannel.AcceptAsync(client, context.Certificate, TimeProvider.System, stopToken).ConfigureAwait(false);
            using var deadline = new CancellationTokenSource(SecureChannelSettings.HandshakeTimeout, context.Gate.Time);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stopToken, deadline.Token);
            var transport = new SocketTransport<SignInHostMessage, SignInClientMessage>(connection, SignInLimits.UnsignedLineBytes);
            admission = await context.Gate.AdmitAsync(transport, address, limit.Token).ConfigureAwait(false);
        }
        catch (SecureChannelException)
        {
            context.Gate.Refusals.Record(RefusalReason.NotAHost);
            return;
        }
        catch (OperationCanceledException)
        {
            // Either the match ended, which is not a refusal, or the ten seconds ran out. A slow sign-in is not a hostile one, so it has its own reason.
            if (!stopToken.IsCancellationRequested)
            {
                context.Gate.Refusals.Record(RefusalReason.NoSignIn);
            }

            return;
        }
        catch (Exception exception)
        {
            // Nothing that one connection does may end the accepting. Only the type is logged.
            GameLog.Info("A client was refused ({0})", exception.GetType().Name);
            return;
        }
        finally
        {
            leave();
        }

        if (admission is null)
        {
            return;
        }

        try
        {
            await context.Session.AttachAsync(admission.Transport, stopToken, false, admission.PlayerId).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Only the type is logged, because the text of a connection's exception can quote its address.
            GameLog.Info("A client could not be attached ({0})", exception.GetType().Name);
            await admission.Transport.DisposeAsync().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            await admission.Transport.DisposeAsync().ConfigureAwait(false);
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

    /// <summary>What every connection of one accept loop shares.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the helpers of the loop within the limit of arguments.</para>
    /// <para>When to use: Made once by <see cref="AcceptAllAsync"/>.</para>
    /// <para>Expected outcome: Never leaves this class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Certificate">The certificate of this run.</param>
    /// <param name="Gate">The gate that admits signed-in connections.</param>
    /// <param name="Session">The session to attach clients to.</param>
    private sealed record AcceptContext(HostCertificate Certificate, ConnectionGate Gate, IClientSink Session);
}
