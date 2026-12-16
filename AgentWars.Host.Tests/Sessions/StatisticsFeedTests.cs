using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the feed that sends each client its side statistics.</summary>
/// <remarks>
/// <para>Purpose: Checks the whole history on the first flush, the new turn afterwards, silence when nothing changed, the restart at the end of the match, the parts of at most 200 records and the fresh start after a client drops.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class StatisticsFeedTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static SideStatistics Row(int turn, int seat) => new()
    {
        Seat = new SeatId(seat),
        TurnNumber = turn,
        BuiltUnits = new UnitTally(1, 0, 0, 0, 0),
        MercenaryUnits = new UnitTally(0, 0, 0, 0, 0),
        Hexes = turn,
        ProductionPerTurn = 0,
        StoredPoints = 0,
        Treasury = 0,
        UpkeepPerTurn = 0,
        CostUsd = 0,
        IsOut = false,
    };

    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    private static StatisticsUpdate[] Updates(TestClient client) => [.. client.Received.OfType<StatisticsUpdate>()];

    private static StatisticsHistory Store(TestClient client) =>
        Updates(client).Aggregate(StatisticsHistory.Empty, (store, update) => (update.IsRestart ? StatisticsHistory.Empty : store).Merge(update.Records()));

    private static int[] Seats(StatisticsHistory history) => [.. history.Sides.Select(row => row.Seat.Number).Distinct()];

    /// <summary>The first flush.</summary>
    /// <remarks>
    /// <para>Purpose: A client gets a whole history once, filtered for its seat.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One restart update with the sides the seat may see, and nothing for a client with no role.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheFirstFlushSendsAWholeFilteredHistory()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient bystander = await harness.ConnectClientAsync();
        await BarrierAsync(first);
        await BarrierAsync(bystander);

        StatisticsUpdate update = Assert.Single(Updates(first));

        Assert.True(update.IsRestart);
        Assert.Equal([1, 3, 4], Seats(update.Records()));
        Assert.Empty(Updates(bystander));
    }

    /// <summary>A new turn and a quiet flush.</summary>
    /// <remarks>
    /// <para>Purpose: Only what is new is sent, and nothing when nothing changed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One more update with the new turn only, and no update for a flush that changed nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OnlyTheNewTurnIsSentAndNothingWhenNothingChanged()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1);
        await BarrierAsync(first);
        await BarrierAsync(first);
        Assert.Single(Updates(first));

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await BarrierAsync(first);
        await BarrierAsync(first);

        StatisticsUpdate[] updates = Updates(first);
        Assert.Equal([true, false], updates.Select(update => update.IsRestart));
        Assert.Equal([(2, 1), (2, 3), (2, 4)], updates[1].Sides.Select(row => (row.TurnNumber, row.Seat.Number)));
    }

    /// <summary>The end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The hidden human's numbers are revealed when the match ends.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A restart with every side, before the end message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheEndOfTheMatchRestartsEachClientWithEverySide()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 1);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1);
        await BarrierAsync(first);
        Assert.Equal([1, 3], Seats(Store(first)));

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForAsync<MatchEnded>(_ => true);

        Assert.Equal([true, true], Updates(first).Where(update => update.IsRestart).Select(update => update.IsRestart));
        Assert.Equal([1, 2, 3], Seats(Store(first)));
    }

    /// <summary>A long history.</summary>
    /// <remarks>
    /// <para>Purpose: Each update stays small.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Parts of at most 200 records, with the restart on the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task PartsHoldAtMostTwoHundredRecords()
    {
        StatisticsHistory many = new() { Sides = [.. Enumerable.Range(2, 450).Select(turn => Row(turn, 3))] };
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, prepare: state => state with { Statistics = state.Statistics.Merge(many) });
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(client);

        StatisticsUpdate[] parts = Updates(client);

        Assert.True(parts.Length >= 3);
        Assert.All(parts, part => Assert.True(part.Records().Count <= StatisticsFeed.PartRecords));
        Assert.Equal([true], parts.Select(part => part.IsRestart).Distinct().Where(restart => restart));
        Assert.True(parts[0].IsRestart && parts.Skip(1).All(part => !part.IsRestart));
        Assert.Equal(450 + 3, Store(client).Count);
    }

    /// <summary>A client that comes back.</summary>
    /// <remarks>
    /// <para>Purpose: A dropped client has lost its store, so the next flush is whole.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The returning client starts with a restart and ends with the same store.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADroppedClientThatComesBackStartsWithAWholeHistory()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3);
        TestClient early = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(early);
        StatisticsHistory had = Store(early);
        await early.DisposeAsync();
        TestClient again = await harness.ConnectSeatedClientAsync(1);
        await again.WaitForViewAsync(_ => true);
        await BarrierAsync(again);

        Assert.True(Updates(again)[0].IsRestart);
        Assert.Equal(had.Sides, Store(again).Sides);
    }
}
