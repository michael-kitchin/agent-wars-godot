using AgentWars.Host.Protocol;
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
    /// <para>Purpose: Attaches each client that connects.</para>
    /// <para>When to use: Once, by the harness.</para>
    /// <para>Expected outcome: The loop runs until disposal or the end of the test limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="cancellationToken">Ends the loop with the test.</param>
    public void Start(HostSession session, CancellationToken cancellationToken) =>
        _accepting = Task.Run(() => AcceptAllAsync(session, cancellationToken), CancellationToken.None);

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
        _stop.Dispose();
    }

    /// <summary>Accepts clients until cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Attaches each one to the session.</para>
    /// <para>When to use: Run by <see cref="Start"/>.</para>
    /// <para>Expected outcome: Ends quietly on cancellation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session to attach clients to.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    private async Task AcceptAllAsync(HostSession session, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, cancellationToken);
        try
        {
            while (true)
            {
                await session.AttachAsync(await _listener.AcceptAsync(linked.Token), linked.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancellation is how a test ends the loop.
        }
    }
}
