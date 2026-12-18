using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>Connects test clients to the session over loopback sockets on a free port.</summary>
/// <remarks>
/// <para>Purpose: Runs the same session tests over the socket transport, with only the topology changed.</para>
/// <para>When to use: Pass it to <see cref="SessionTestHarness"/>.</para>
/// <para>Expected outcome: Each connected client is attached to the session by an accept loop.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SocketTopology : ITestTopology
{
    /// <summary>The listener on a free port.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the test clients.</para>
    /// <para>When to use: By the accept loop, and for its port.</para>
    /// <para>Expected outcome: Listening on a free port from construction until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SocketListener _listener = new(0);

    /// <summary>The certificate of this topology's host.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every accepted client finish a handshake.</para>
    /// <para>When to use: By the accept loop.</para>
    /// <para>Expected outcome: Made at construction and disposed with the topology.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HostCertificate _certificate = HostCertificate.Create(TimeProvider.System);

    /// <summary>Stops the accept loop.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the accept loop before the listener closes.</para>
    /// <para>When to use: By disposal.</para>
    /// <para>Expected outcome: Cancelled once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The accept loop.</summary>
    /// <remarks>
    /// <para>Purpose: Lets disposal wait for the loop.</para>
    /// <para>When to use: Awaited by disposal.</para>
    /// <para>Expected outcome: A completed task until <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _accepting = Task.CompletedTask;

    /// <summary>The token source that the accept loop owns.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the accept loop cancel itself when the listener fails, and ends with the test.</para>
    /// <para>When to use: Made by <see cref="Start"/>, disposed by disposal.</para>
    /// <para>Expected outcome: Null until <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CancellationTokenSource? _linked;

    /// <summary>The port the listener uses.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test connect a raw socket.</para>
    /// <para>When to use: When a test sends its own bytes instead of using a transport.</para>
    /// <para>Expected outcome: A free port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port => _listener.Port;

    /// <summary>Starts the accept loop.</summary>
    /// <remarks>
    /// <para>Purpose: Attaches each client that connects, after its handshake.</para>
    /// <para>When to use: Once, by the harness.</para>
    /// <para>Expected outcome: The loop runs until disposal or the end of the test limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="cancellationToken">Ends the loop with the test.</param>
    public void Start(HostSession session, CancellationToken cancellationToken)
    {
        _linked = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, cancellationToken);
        var gate = new ConnectionGate(new SignInSecrets(null), new PlayerRegister(), null, new RefusalLog(TimeProvider.System), TimeProvider.System);
        _accepting = Task.Run(() => SocketAccepting.AcceptAllAsync(_listener, _certificate, gate, session, _linked), CancellationToken.None);
    }

    /// <summary>Connects a new client socket.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the test the client end of a socket pair.</para>
    /// <para>When to use: Once for each client.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the connect.</param>
    /// <exception cref="TimeoutException">The listener did not answer within ten seconds.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(CancellationToken cancellationToken) =>
        SocketConnector.ConnectAsync(Port, TimeSpan.FromSeconds(10), cancellationToken);

    /// <summary>Stops the loop and closes the listener.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves no socket open after a test.</para>
    /// <para>When to use: By the harness, after the session has ended.</para>
    /// <para>Expected outcome: The listener is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _listener.Dispose();
        _certificate.Dispose();
        _linked?.Dispose();
        _stop.Dispose();
    }
}
