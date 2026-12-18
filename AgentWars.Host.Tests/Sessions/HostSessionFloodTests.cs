using AgentWars.Core.Orders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that a client that floods the host over a socket does not hold up another client.</summary>
/// <remarks>
/// <para>Purpose: Proves the rate limit and the cap on unhandled requests slow a flood without cutting it off, and without a second client waiting for it.</para>
/// <para>When to use: Runs with the host tests. It takes a few seconds, because the flood runs on the real clock.</para>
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
        await using var harness = new SessionTestHarness(maps.Map, "HH", topology: new SocketTopology());
        TestClient flooding = await harness.ConnectSeatedClientAsync(1);
        for (int index = 0; index < 700; index++)
        {
            await flooding.SendAsync(index % 2 == 0 ? new UnreadyRequest(1) : new ReadyRequest(99, OrderSet.Empty));
        }

        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await other.WaitForViewAsync(update => update.View.TurnNumber == 1);
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await flooding.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await flooding.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await other.WaitForViewAsync(update => update.View.TurnNumber == 2);
    }
}
