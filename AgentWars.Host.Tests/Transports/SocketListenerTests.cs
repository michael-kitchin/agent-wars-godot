using System.Net;
using System.Net.Sockets;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests the listener and the connector.</summary>
/// <remarks>
/// <para>Purpose: Proves that connecting to a closed port times out, that cancelling an accept ends it, and that a client that resets cannot stop the listener.</para>
/// <para>When to use: Runs with the host tests, always on port 0.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SocketListenerTests
{
    /// <summary>Connecting to a port nobody listens on times out.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a joiner gives up after its limit.</para>
    /// <para>When to use: Run it after a change to the listener or the connector.</para>
    /// <para>Expected outcome: A TimeoutException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ConnectingToAClosedPortTimesOut()
    {
        int closedPort;
        using (var probe = new SocketListener(0))
        {
            closedPort = probe.Port;
        }

        await Assert.ThrowsAsync<TimeoutException>(() =>
            SocketConnector.ConnectAsync(closedPort, TimeSpan.FromMilliseconds(600), TestContext.Current.CancellationToken));
    }

    /// <summary>Cancelling a wait for a client ends it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the accept loop can be stopped.</para>
    /// <para>When to use: Run it after a change to the listener or the connector.</para>
    /// <para>Expected outcome: An OperationCanceledException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingAnAcceptEndsIt()
    {
        using var listener = new SocketListener(0);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        Task<ITransport<HostMessage, ClientMessage>> accepting = listener.AcceptAsync(cancellation.Token);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => accepting);
    }

    /// <summary>A client connects and resets at once, then another connects.</summary>
    /// <remarks>
    /// <para>Purpose: Proves one bad client cannot stop the listener.</para>
    /// <para>When to use: Run it after a change to the listener or the connector.</para>
    /// <para>Expected outcome: The next client is accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ResettingClientDoesNotStopTheListener()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var listener = new SocketListener(0);
        using (var resetting = new TcpClient { LingerState = new LingerOption(true, 0) })
        {
            await resetting.ConnectAsync(IPAddress.Loopback, listener.Port, token);
        }

        Task<ITransport<HostMessage, ClientMessage>> accepting = listener.AcceptAsync(token);
        using var good = new TcpClient();
        await good.ConnectAsync(IPAddress.Loopback, listener.Port, token);
        await using ITransport<HostMessage, ClientMessage> accepted = await accepting.WaitAsync(TimeSpan.FromSeconds(10), token);

        Assert.NotNull(accepted);
    }
}
