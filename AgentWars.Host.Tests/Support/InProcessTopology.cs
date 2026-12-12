using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>Connects test clients to the session through in-process pairs.</summary>
/// <remarks>
/// <para>Purpose: The fastest topology, with no sockets.</para>
/// <para>When to use: Chosen by the harness.</para>
/// <para>Expected outcome: Each client is attached before its connect call returns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class InProcessTopology : ITestTopology
{
    /// <summary>The session clients are attached to.</summary>
    /// <remarks>
    /// <para>Purpose: Receives the host end of each new pair.</para>
    /// <para>When to use: Read by <see cref="ConnectAsync"/>.</para>
    /// <para>Expected outcome: Null until <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HostSession? _session;

    /// <summary>Remembers the session.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing needs to listen.</para>
    /// <para>When to use: Called once by the harness.</para>
    /// <para>Expected outcome: The session is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="cancellationToken">Not used.</param>
    public void Start(HostSession session, CancellationToken cancellationToken) => _session = session;

    /// <summary>Makes a pair and attaches the host end.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the test the client end.</para>
    /// <para>When to use: Once for each client, after <see cref="Start"/>.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the attach.</param>
    /// <exception cref="InvalidOperationException">The topology was not started.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(CancellationToken cancellationToken)
    {
        HostSession session = _session ?? throw new InvalidOperationException("The topology was not started.");
        InProcessConnection connection = InProcessConnection.Create();
        await session.AttachAsync(connection.HostEnd, cancellationToken);
        return connection.ClientEnd;
    }

    /// <summary>Nothing to release.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the interface. The session owns the host ends, and each test client its own end.</para>
    /// <para>When to use: By the harness.</para>
    /// <para>Expected outcome: Nothing happens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
