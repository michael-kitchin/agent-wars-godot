using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Checks the heartbeat, the goodbye and the leave of a client.</summary>
/// <remarks>
/// <para>Purpose: A client must answer the host's pings from its read loop, notice a host that went silent, tell the screen why the host ended the connection, and tell the host when its player leaves.</para>
/// <para>When to use: Runs with the host tests. The clock moves by hand and every wait is for a condition.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatClientHeartbeatTests
{
    /// <summary>A ping of the host is answered with a pong and never reaches the screen.</summary>
    [Fact]
    public async Task APingOfTheHostIsAnsweredAndNotShownToTheScreen()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());

        transport.Feed(new HostPing(9));

        await WaitUntilAsync(() => transport.Sent.OfType<ClientPong>().Any(pong => pong.Sequence == 9));
        Assert.False(client.TryRead(out _));
    }

    /// <summary>The client pings the host every 5 seconds and measures its round trip.</summary>
    [Fact]
    public async Task TheClientPingsEveryFiveSecondsAndMeasuresTheRoundTrip()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, clock);

        await WaitUntilAsync(() => clock.WaitingTimers >= 1);
        clock.Advance(Heartbeat.Interval);
        await WaitUntilAsync(() => transport.Sent.OfType<ClientPing>().Any());
        clock.Advance(TimeSpan.FromMilliseconds(25));
        transport.Feed(new HostPong(1));

        await WaitUntilAsync(() => client.RoundTrip is not null);
        Assert.Equal(TimeSpan.FromMilliseconds(25), client.RoundTrip);
    }

    /// <summary>A host that says nothing for 20 seconds counts as lost, and the screen is told that the connection closed.</summary>
    [Fact]
    public async Task ASilentHostEndsTheConnectionAfterTwentySeconds()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, clock);

        for (int step = 1; step <= 4; step++)
        {
            await WaitUntilAsync(() => clock.WaitingTimers >= 1);
            clock.Advance(Heartbeat.Interval);
        }

        ClientUpdate update = await NextAsync(client);
        Assert.IsType<ConnectionClosed>(update);
    }

    /// <summary>The goodbye of the host reaches the screen with its reason, just before the close.</summary>
    [Fact]
    public async Task AGoodbyeReachesTheScreenBeforeTheClose()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>(isRemote: false);
        await using var client = new SeatClient(transport);

        transport.Feed(new Goodbye(GoodbyeReason.Removed));
        transport.EndInput();

        Assert.Equal(new GoodbyeArrived(GoodbyeReason.Removed), await NextAsync(client));
        Assert.IsType<ConnectionClosed>(await NextAsync(client));
    }

    /// <summary>Leaving sends the notice that the host handles as a drop.</summary>
    [Fact]
    public async Task LeavingSendsTheNotice()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>(isRemote: false);
        await using var client = new SeatClient(transport);

        await client.LeaveAsync();

        Assert.IsType<LeaveRequest>(Assert.Single(transport.Sent));
    }

    /// <summary>A connection inside the process has no heartbeat.</summary>
    [Fact]
    public async Task AConnectionInsideTheProcessHasNoHeartbeat()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<ClientMessage, HostMessage>(isRemote: false);
        await using var client = new SeatClient(transport, clock);

        clock.Advance(TimeSpan.FromMinutes(5));
        await Task.Yield();

        Assert.Equal(0, clock.WaitingTimers);
        Assert.Null(client.RoundTrip);
        Assert.Empty(transport.Sent);
    }

    /// <summary>Waits for the next update of a client.</summary>
    /// <remarks>
    /// <para>Purpose: Updates arrive from a task of the client, and a test waits for one.</para>
    /// <para>When to use: After something that must produce an update.</para>
    /// <para>Expected outcome: The oldest update.</para>
    /// <para>Exceptions: An assertion failure after two minutes.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task<ClientUpdate> NextAsync(SeatClient client)
    {
        ClientUpdate? update = null;
        await WaitUntilAsync(() => client.TryRead(out update));
        return update!;
    }

    /// <summary>Waits for a condition, up to a limit that only catches a hang.</summary>
    /// <remarks>
    /// <para>Purpose: Tests wait for what they need and never for a time.</para>
    /// <para>When to use: Wherever a test needs another task to get somewhere.</para>
    /// <para>Expected outcome: Returns when the condition is true.</para>
    /// <para>Exceptions: An assertion failure after two minutes.</para>
    /// </remarks>
    /// <param name="condition">The condition.</param>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The condition did not come true.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
