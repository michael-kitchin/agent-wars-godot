using AgentWars.Core.Orders;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that a client that floods the host over a socket does not hold up another client.</summary>
/// <remarks>
/// <para>Purpose: Proves the rate limit and the cap on unhandled requests slow a flood without cutting it off, and without a second client waiting for it.</para>
/// <para>When to use: Runs with the host tests. The session runs on a manual clock, so the test moves time by hand while it waits for the flood to be read.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class HostSessionFloodTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>One client sends 700 requests at once, and the other still gets its seat and its turn, and the first still plays on.</summary>
    [Fact]
    public async Task AFloodingClientIsSlowedAndAnotherIsStillServed()
    {
        var clock = new ManualTimeProvider();
        await using var harness = new SessionTestHarness(maps.Map, "HH", topology: new SocketTopology(), time: clock);
        TestClient flooding = await harness.ConnectSeatedClientAsync(1);
        for (int index = 0; index < 700; index++)
        {
            await flooding.SendAsync(index % 2 == 0 ? new UnreadyRequest(1) : new ReadyRequest(99, OrderSet.Empty));
        }

        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await other.WaitForViewAsync(update => update.View.TurnNumber == 1);
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await flooding.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        // The flood is read only as the clock moves, so the test moves it until the flooding client's turn has been resolved.
        Task flooded = flooding.WaitForViewAsync(update => update.View.TurnNumber == 2);
        while (!flooded.IsCompleted)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(flooded, Task.Delay(TimeSpan.FromMilliseconds(20), TestContext.Current.CancellationToken));
        }

        await flooded;
        await other.WaitForViewAsync(update => update.View.TurnNumber == 2);
    }
}
