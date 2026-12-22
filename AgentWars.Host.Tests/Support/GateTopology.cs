using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A socket topology whose gate, clock and register the test can reach.</summary>
/// <remarks>
/// <para>Purpose: Like <see cref="SocketTopology"/>, it runs the real accept loop over real encrypted connections, but its gate has a password, and a clock that the test moves by hand.</para>
/// <para>When to use: In tests of what the accept loop does with unsigned connections.</para>
/// <para>Expected outcome: Clients that sign in with <see cref="Attempt"/> are attached to the session.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class GateTopology : ITestTopology
{
    /// <summary>The listener.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the sockets of the test on a free port.</para>
    /// <para>When to use: By the accept loop.</para>
    /// <para>Expected outcome: Listens on this computer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SocketListener _listener = new(0);

    /// <summary>The certificate of the host.</summary>
    /// <remarks>
    /// <para>Purpose: The handshake needs one.</para>
    /// <para>When to use: By the accept loop.</para>
    /// <para>Expected outcome: Made for this topology.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HostCertificate _certificate = HostCertificate.Create(TimeProvider.System);

    /// <summary>Ends the accept loop.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the loop at the end of the test.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Never cancelled by the loop itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The accept loop's task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the disposal wait for the loop.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Completed until <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _accepting = Task.CompletedTask;

    /// <summary>A token that ends with the test or the loop.</summary>
    /// <remarks>
    /// <para>Purpose: The loop's own source of cancellation.</para>
    /// <para>When to use: By <see cref="Start"/>.</para>
    /// <para>Expected outcome: Linked to <see cref="_stop"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CancellationTokenSource? _linked;

    /// <summary>Makes a topology whose host asks for a password, or for none.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the gate that the loop uses.</para>
    /// <para>When to use: Before the session starts.</para>
    /// <para>Expected outcome: A gate on the manual clock.</para>
    /// </remarks>
    /// <param name="password">The host's password, or null.</param>
    public GateTopology(string? password = null)
    {
        Secrets = new SignInSecrets(password);
        Gate = new ConnectionGate(Secrets, Register, null, new RefusalLog(Clock), Clock);
        Attempt = new SignInAttempt("Player", password, [], null);
    }

    /// <summary>The manual clock of the gate and the loop's ten seconds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test end an unsigned connection's time by hand.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: Starts at a fixed time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ManualTimeProvider Clock { get; } = new();

    /// <summary>The players of the run.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read who signed in.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The register of the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerRegister Register { get; } = new();

    /// <summary>The run's secrets.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change the password.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The secrets of the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SignInSecrets Secrets { get; }

    /// <summary>The gate.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the gate's counts.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The gate of the loop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ConnectionGate Gate { get; }

    /// <summary>What <see cref="ConnectAsync"/> signs in with.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test choose the player's name and password.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: A plain attempt, or one with the host's password.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SignInAttempt Attempt { get; set; }

    /// <summary>The port of the listener.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test connect by hand.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: A free port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port => _listener.Port;

    /// <summary>Starts the accept loop.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ITestTopology.Start"/>.</para>
    /// <para>When to use: By the harness.</para>
    /// <para>Expected outcome: Clients can connect.</para>
    /// </remarks>
    /// <param name="session">The session to attach to.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    public void Start(HostSession session, CancellationToken cancellationToken)
    {
        _linked = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, cancellationToken);
        _accepting = Task.Run(() => SocketAccepting.AcceptAllAsync(_listener, _certificate, Gate, session, _linked), CancellationToken.None);
    }

    /// <summary>Connects and signs in with <see cref="Attempt"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ITestTopology.ConnectAsync"/>.</para>
    /// <para>When to use: By the harness.</para>
    /// <para>Expected outcome: A transport for game messages.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the connection.</param>
    public async Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(CancellationToken cancellationToken) =>
        await SocketConnector.ConnectAsync(Port, TimeSpan.FromSeconds(10), Attempt, cancellationToken);

    /// <summary>Stops the loop and releases the port.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="IAsyncDisposable"/>.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: Nothing is left running.</para>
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
