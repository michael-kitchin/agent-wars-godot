using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>Accepts client connections on this computer, or on every network when it is told to.</summary>
/// <remarks>
/// <para>Purpose: Lets other processes join a match. Unless the caller names <see cref="ListenScope.EveryNetwork"/>, it listens on the loopback address only.</para>
/// <para>When to use: In the console program's host mode, and in tests, with port 0 to pick a free one.</para>
/// <para>Expected outcome: Each accepted client is a socket that still needs its handshake.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SocketListener : IDisposable
{
    /// <summary>The underlying listener.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the open port.</para>
    /// <para>When to use: Through <see cref="AcceptAsync"/> and <see cref="Port"/>.</para>
    /// <para>Expected outcome: Listening from construction until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TcpListener _listener;

    /// <summary>Starts listening.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the port at once, so a client that connects before the first accept waits instead of being refused. The bind address comes from <see cref="ListenAddresses"/>, and nothing else chooses it.</para>
    /// <para>When to use: Once for a match.</para>
    /// <para>Expected outcome: The listener is running and <see cref="Port"/> is set.</para>
    /// </remarks>
    /// <param name="port">The port, or 0 for any free port.</param>
    /// <param name="scope">How far to listen. This computer only, unless the caller asks for more.</param>
    /// <exception cref="ArgumentOutOfRangeException">The port is not from 0 to 65535, or the scope is unknown.</exception>
    /// <exception cref="SocketException">The port is in use or cannot be opened.</exception>
    public SocketListener(int port, ListenScope scope = ListenScope.ThisComputer)
    {
        GameLog.Debug("Listening on port {0} for {1}", port, scope);
        IPAddress address = ListenAddresses.For(scope);
        _listener = new TcpListener(address, port);
        if (ListenAddresses.NeedsDualMode(address))
        {
            _listener.Server.DualMode = true;
        }

        _listener.Start();
    }

    /// <summary>The port in use.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a joiner where to connect when port 0 was asked for.</para>
    /// <para>When to use: Read after construction.</para>
    /// <para>Expected outcome: The actual port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>The address the listener is bound to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test and a log line confirm that a scope bound what it promised.</para>
    /// <para>When to use: Read after construction.</para>
    /// <para>Expected outcome: The loopback address for this computer, or an any-address for every network.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IPAddress Address => ((IPEndPoint)_listener.LocalEndpoint).Address;

    /// <summary>Waits for the next client.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the accepted socket and does not run the handshake, so one silent client cannot hold up the others. The handshake runs in the connection's own task. A client that connects and resets before it is accepted is skipped and logged, so one bad client cannot end the match.</para>
    /// <para>When to use: In a loop, for the length of the match.</para>
    /// <para>Expected outcome: The accepted socket, which the caller owns and must hand to <see cref="SecureChannel.AcceptAsync"/>.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    /// <exception cref="SocketException">The listener itself failed.</exception>
    public async Task<TcpClient> AcceptAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Waiting for a client");
        while (true)
        {
            try
            {
                return await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException exception) when (exception.SocketErrorCode == SocketError.ConnectionReset)
            {
                // Only this client is gone, so keep listening for the others. The text of the exception can hold an address.
                GameLog.Info("A client left before it was accepted");
            }
            catch (SocketException exception) when (exception.SocketErrorCode is SocketError.ConnectionAborted or SocketError.NetworkReset or SocketError.TimedOut)
            {
                GameLog.Info("A client left before it was accepted");
            }
        }
    }

    /// <summary>Stops listening.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the port.</para>
    /// <para>When to use: When the match ends.</para>
    /// <para>Expected outcome: A pending accept ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        GameLog.Debug("Closing the listener");
        _listener.Dispose();
    }
}
