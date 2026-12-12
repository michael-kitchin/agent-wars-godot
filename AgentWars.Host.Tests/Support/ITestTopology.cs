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
    /// <para>Contract: A topology that listens is listening when this returns, so a client can connect at once.</para>
    /// <para>When to use: Once, by the harness, before any client connects.</para>
    /// <para>Expected outcome: New clients will be attached to the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="cancellationToken">Ends the accepting.</param>
    void Start(HostSession session, CancellationToken cancellationToken);

    /// <summary>Connects a new client.</summary>
    /// <remarks>
    /// <para>Contract: The session has attached the other end, or will do so without more help from the test.</para>
    /// <para>When to use: Once for each client.</para>
    /// <para>Expected outcome: The client's transport, with no seat claimed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the connect.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(CancellationToken cancellationToken);
}
