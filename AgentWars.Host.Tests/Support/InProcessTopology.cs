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
    /// <para>Purpose: Receives each host end.</para>
    /// <para>When to use: Read by <see cref="ConnectAsync"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Start"/>.</para>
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
    /// <para>When to use: Called once for each client.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the attach.</param>
    public async Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(CancellationToken cancellationToken)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await _session!.AttachAsync(connection.HostEnd, cancellationToken);
        return connection.ClientEnd;
    }

    /// <summary>Nothing to release.</summary>
    /// <returns>A completed task.</returns>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
