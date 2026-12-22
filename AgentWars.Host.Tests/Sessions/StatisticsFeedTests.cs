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
    /// <summary>Makes a row of side statistics whose hexes equal its turn.</summary>
    /// <remarks>
    /// <para>Purpose: Fills a history with many distinct records for the case of the parts of at most 200 records.</para>
    /// <para>When to use: By that case.</para>
    /// <para>Expected outcome: A row with one infantry and every other number zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn, also used as the hexes held.</param>
    /// <param name="seat">The seat number.</param>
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

    /// <summary>Waits until the host has answered everything the client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: Claims seat 3, which is an AI seat and is refused, so the refusal proves that every earlier update has arrived.</para>
    /// <para>When to use: Before a case reads what a client received.</para>
    /// <para>Expected outcome: Returns once the refusal arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Lists the statistics updates a client has received.</summary>
    /// <remarks>
    /// <para>Purpose: The cases count and inspect only these messages.</para>
    /// <para>When to use: After <see cref="BarrierAsync"/>.</para>
    /// <para>Expected outcome: The updates in the order they arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static StatisticsUpdate[] Updates(TestClient client) => [.. client.Received.OfType<StatisticsUpdate>()];

    /// <summary>Rebuilds the history a client holds from its updates.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the updates as the client does: a restart empties the store, and each part is merged.</para>
    /// <para>When to use: When a case checks the client's whole history.</para>
    /// <para>Expected outcome: The merged history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static StatisticsHistory Store(TestClient client) =>
        Updates(client).Aggregate(StatisticsHistory.Empty, (store, update) => (update.IsRestart ? StatisticsHistory.Empty : store).Merge(update.Records()));

    /// <summary>Lists the seats that have side rows in a history.</summary>
    /// <remarks>
    /// <para>Purpose: The visibility checks compare seat numbers, not whole rows.</para>
    /// <para>When to use: After a client's updates are read.</para>
    /// <para>Expected outcome: The distinct seat numbers in order of first appearance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="history">The history.</param>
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
        TestClient bystander = await harness.ConnectSeatedClientAsync(2);
        await BarrierAsync(early);
        StatisticsHistory had = Store(early);
        await early.DisposeAsync();
        // The claim is refused while the host still holds the seat for the old connection, so wait until another seat sees it vacant.
        await bystander.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);
        TestClient again = await harness.ConnectSeatedClientAsync(1);
        await again.WaitForViewAsync(_ => true);
        await BarrierAsync(again);

        Assert.True(Updates(again)[0].IsRestart);
        Assert.Equal(had.Sides, Store(again).Sides);
    }

    /// <summary>A client that starts observing.</summary>
    /// <remarks>
    /// <para>Purpose: A client with no role gets nothing, and the whole history, every side included, once it observes.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No update before, then a restart with every seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientThatStartsObservingGetsTheWholeHistoryAgain()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true);
        TestClient watcher = await harness.ConnectClientAsync();
        await BarrierAsync(watcher);
        Assert.Empty(Updates(watcher));

        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await BarrierAsync(watcher);

        Assert.True(Updates(watcher)[0].IsRestart);
        Assert.Equal([1, 2, 3], Seats(Store(watcher)).Order());
    }
}
