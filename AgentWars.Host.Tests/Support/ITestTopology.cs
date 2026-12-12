using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>How test clients reach a host session, in process or over a socket.</summary>
/// <remarks>
/// <para>Purpose: Lets the same session tests run over every transport by changing only the topology.</para>
/// <para>When to use: Built by <see cref="SessionTestHarness"/>.</para>
/// <para>Expected outcome: Each connect call gives a client end that the session has attached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface ITestTopology : IAsyncDisposable
{
    /// <summary>Starts accepting clients for a session.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a topology that listens begin before the first client connects.</para>
    /// <para>When to use: Called once by the harness.</para>
    /// <para>Expected outcome: Returns at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="cancellationToken">Ends the accepting.</param>
    void Start(HostSession session, CancellationToken cancellationToken);

    /// <summary>Connects a new client.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test the client end of a transport that the session has attached or will attach.</para>
    /// <para>When to use: Called once for each client.</para>
    /// <para>Expected outcome: The client's transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the connect.</param>
    Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(CancellationToken cancellationToken);
}
