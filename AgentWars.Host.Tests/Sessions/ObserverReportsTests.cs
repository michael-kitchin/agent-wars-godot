using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks what an observer is told about the last turn of every seat.</summary>
/// <remarks>
/// <para>Purpose: An observer of every side has no seat of its own, so the host sends each seat last report with the view.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Only an observer of every side gets the reports. A player and an observer who views as one seat get none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ObserverReportsTests(MapFixture maps) : IClassFixture<MapFixture>
{

    /// <summary>The second view of an observer of every side holds one report for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: The turn summary of an all-AI match names what every side did.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Three reports, one for each seat, in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverOfEverySideGetsEverySeatsLastReport()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate first = await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        ObserverViewUpdate second = await client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);

        Assert.Empty(first.Reports);
        Assert.Equal([1, 2, 3], second.Reports.Select(report => report.Seat.Number));
    }

    /// <summary>Viewing as one seat sends no reports.</summary>
    /// <remarks>
    /// <para>Purpose: The seat view already holds its own last report, and no other seat report may arrive.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverWhoViewsAsOneSeatGetsNoOtherReport()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(new SeatId(2)));
        await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        ObserverViewUpdate second = await client.WaitForAsync<ObserverViewUpdate>(update => update.View.TurnNumber == 2);

        Assert.Empty(second.Reports);
        Assert.NotNull(second.View.Own.LastTurn);
    }

    /// <summary>The view update of a seated player cannot carry the reports of other seats.</summary>
    /// <remarks>
    /// <para>Purpose: Only the observer of every side may learn them.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The type has no such member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayersUpdateHasNoReportsMember()
    {
        Assert.Null(typeof(SeatViewUpdate).GetProperty("Reports"));
        await Task.CompletedTask;
    }

    /// <summary>The last turn of a match is summed up for an observer too.</summary>
    /// <remarks>
    /// <para>Purpose: The final toast needs the reports of the last turn.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Three reports in the end message of an observer of every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheEndOfTheMatchCarriesTheReportsToAnObserverOfEverySide()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 1, waitsForObserver: true);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(null));
        await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MatchEnded ended = await client.WaitForAsync<MatchEnded>(_ => true);

        Assert.True(ended.IsObserver);
        Assert.Equal(3, ended.Reports.Length);
    }
}
