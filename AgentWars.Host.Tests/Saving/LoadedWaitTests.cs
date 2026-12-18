using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>A loaded match with two human seats waits for both of them.</summary>
/// <remarks>
/// <para>Purpose: Proves that a loaded match does not resolve its turn while a human seat is unclaimed, and does once that seat has claimed and readied.</para>
/// <para>When to use: Run it after a change to the loaded session or to the seat claims.</para>
/// <para>Expected outcome: The turn stays at 1 after the first human is ready, and moves to 2 after the second.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class LoadedWaitTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The first human readies and the turn waits for the seat nobody has claimed.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the wait with no fixed time: the view that shows the first seat as Ready is sent after the loop handled the Ready, so a resolved turn would show in it.</para>
    /// <para>When to use: Run it after a change to the loaded session.</para>
    /// <para>Expected outcome: Turn 1 while seat 2 is unclaimed, and turn 2 after seat 2 claims and readies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadedMatchWaitsForAHumanSeatThatNobodyHasClaimed()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, isLoaded: true);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(view => SessionTestHarness.PhaseOf(view, 1) == SeatPhase.Ready);

        Assert.Equal(1, harness.Match.State.TurnNumber);

        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
    }
}
