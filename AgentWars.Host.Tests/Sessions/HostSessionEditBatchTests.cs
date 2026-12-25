using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the batch of build edits of a human seat.</summary>
/// <remarks>
/// <para>Purpose: Proves a batch is checked once, applies best-effort in order and is answered to its own seat with one view.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionEditBatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly ImmutableArray<QueueEntry> Infantry = [new QueueEntry(QueueItem.Infantry, 7)];

    private HexCell[] _hexes = [];

    /// <summary>A batch on three hexes answers with exactly one view and no rejection.</summary>
    [Fact]
    public async Task ABatchIsAnsweredWithOneView()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: Prepare);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        await first.BarrierAsync();
        int before = first.Received.Count;

        await first.SendAsync(new EditBatchRequest(1, [.. _hexes.Select(hex => (SeatEdit)new SetQueueEdit(hex, Infantry))]));
        SeatViewUpdate answer = await first.WaitForViewAsync(update => update.View.Own.Queues.Count(plan => _hexes.Contains(plan.Cell)) == 3);
        await first.BarrierAsync();

        // The one rejection is the barrier's own.
        Assert.Single(first.Received.Skip(before).OfType<SeatViewUpdate>());
        Assert.Single(first.Received.Skip(before).OfType<RequestRejected>());
        Assert.All(_hexes, hex => Assert.Equal(Infantry, answer.View.Own.Queues.Single(plan => plan.Cell == hex).Queue));
    }

    /// <summary>A batch of one Keep building edit, as the scripted players send it, sets it.</summary>
    [Fact]
    public async Task ABatchOfOneKeepBuildingIsAnswered()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: Prepare);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        await first.SendAsync(new EditRequest(1, new SetQueueEdit(_hexes[0], Infantry)));
        await first.WaitForViewAsync(update => update.View.Own.Queues.Any(plan => plan.Cell == _hexes[0]));

        await first.SendAsync(new EditBatchRequest(1, [new KeepBuildingEdit(_hexes[0], true)]));
        SeatViewUpdate answer = await first.WaitForViewAsync(update => update.View.Own.Queues.Any(plan => plan.Cell == _hexes[0] && plan.KeepBuilding is not null));

        Assert.Equal(QueueItem.Infantry, answer.View.Own.Queues.Single(plan => plan.Cell == _hexes[0]).KeepBuilding);
    }

    /// <summary>A batch that fails a check of the whole request is refused and changes nothing.</summary>
    [Theory]
    [InlineData("stale")]
    [InlineData("empty")]
    [InlineData("noList")]
    [InlineData("tooMany")]
    [InlineData("nullEdit")]
    [InlineData("otherKind")]
    [InlineData("longQueue")]
    public async Task ABadBatchIsRefusedWhole(string fault)
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: Prepare);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchView opening = (await first.WaitForViewAsync(_ => true)).View;
        SeatEdit good = new SetQueueEdit(_hexes[0], Infantry);
        EditBatchRequest request = fault switch
        {
            "stale" => new EditBatchRequest(7, [good]),
            "empty" => new EditBatchRequest(1, []),
            "noList" => new EditBatchRequest(1, default),
            "tooMany" => new EditBatchRequest(1, [.. Enumerable.Repeat(good, EditBatchRequest.MaxEdits + 1)]),
            "nullEdit" => new EditBatchRequest(1, [good, null!]),
            "otherKind" => new EditBatchRequest(1, [good, new CancelOrderEdit(opening.Own.Units[0].Id)]),
            _ => new EditBatchRequest(1, [good, new SetQueueEdit(_hexes[1], [.. Enumerable.Repeat(Infantry[0], 101)])]),
        };

        await first.SendAsync(request);
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(fault == "stale" ? RejectionReason.StaleTurn : RejectionReason.InvalidEdit, refused.Reason);
        Assert.False(harness.Match.State.Production.ContainsKey(_hexes[0]));
    }

    /// <summary>A Ready seat's batch is refused.</summary>
    [Fact]
    public async Task ABatchWhileReadyIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: Prepare);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        await first.SendAsync(new EditBatchRequest(1, [new SetQueueEdit(_hexes[0], Infantry)]));
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.SeatReady, refused.Reason);
        Assert.False(harness.Match.State.Production.ContainsKey(_hexes[0]));
    }

    /// <summary>An edit the rules refuse leaves the others applied, with one rejection and one view.</summary>
    [Fact]
    public async Task APartlyRefusedBatchAppliesTheRest()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: Prepare);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        HexCell foreign = harness.Match.State.Control.First(pair => pair.Value == Owner.Of(new SeatId(2))).Key;
        string? expected = AgentWars.Core.Edits.SeatEdits.Apply(maps.Map, harness.Match.State, new SeatId(1), new SetQueueEdit(foreign, Infantry)).Refusal;
        await first.BarrierAsync();
        int before = first.Received.Count;

        await first.SendAsync(new EditBatchRequest(1, [new SetQueueEdit(_hexes[0], Infantry), new SetQueueEdit(foreign, Infantry), new SetQueueEdit(_hexes[2], Infantry)]));
        SeatViewUpdate answer = await first.WaitForViewAsync(update => update.View.Own.Queues.Any(plan => plan.Cell == _hexes[2]));
        await first.BarrierAsync();

        // The batch's one rejection comes before the barrier's own.
        RequestRejected[] rejections = [.. first.Received.Skip(before).OfType<RequestRejected>()];
        Assert.Equal(2, rejections.Length);
        Assert.Equal(expected, rejections[0].Detail);
        Assert.Single(first.Received.Skip(before).OfType<SeatViewUpdate>());
        Assert.Contains(answer.View.Own.Queues, plan => plan.Cell == _hexes[0]);
    }

    /// <summary>An observer's batch is refused as an observer's.</summary>
    [Fact]
    public async Task AnObserversBatchIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", prepare: Prepare);
        TestClient watcher = await harness.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);

        await watcher.SendAsync(new EditBatchRequest(1, [new SetQueueEdit(_hexes[0], Infantry)]));
        RequestRejected refused = await watcher.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.ObserveRefused, refused.Reason);
    }

    /// <summary>A batch keeps the queued ships of a seaport without sea access and raises no toast, while a single edit still says why.</summary>
    [Fact]
    public async Task QueuedShipsAtASeaportWithoutSeaAccessRaiseNoRejectionFromABatch()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: state => Inland(state, [new QueueEntry(QueueItem.Naval, 3)]));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);
        await first.BarrierAsync();
        int before = first.Received.Count;
        ImmutableArray<QueueEntry> template = [new QueueEntry(QueueItem.Naval, 1), new QueueEntry(QueueItem.Infantry, 2)];

        await first.SendAsync(new EditBatchRequest(1, [new SetQueueEdit(_hexes[0], template)]));
        SeatViewUpdate answer = await first.WaitForViewAsync(update => update.View.Own.Queues.Any(plan => plan.Cell == _hexes[0] && plan.Queue.Length == 2));
        await first.BarrierAsync();

        // The one rejection is the barrier's own.
        Assert.Single(first.Received.Skip(before).OfType<RequestRejected>());
        Assert.Equal([new QueueEntry(QueueItem.Naval, 3), template[1]], answer.View.Own.Queues.Single(plan => plan.Cell == _hexes[0]).Queue);

        await first.SendAsync(new EditRequest(1, new SetQueueEdit(_hexes[0], template)));
        RequestRejected single = await first.WaitForAsync<RequestRejected>(rejected => rejected.Detail == BuildQueueMessages.NoSeaAccess);

        Assert.Equal(RejectionReason.InvalidEdit, single.Reason);
    }

    /// <summary>A naval row with no queued ship to keep is still refused from a batch.</summary>
    [Fact]
    public async Task ANavalRowWithNoShipToKeepIsStillRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH", prepare: state => Inland(state, []));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.WaitForViewAsync(_ => true);

        await first.SendAsync(new EditBatchRequest(1, [new SetQueueEdit(_hexes[0], [new QueueEntry(QueueItem.Naval, 1)])]));
        RequestRejected refused = await first.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(BuildQueueMessages.NoSeaAccess, refused.Detail);
    }

    // Puts a seaport on a hex of seat 1 that has no sea access, with a queue.
    private MatchState Inland(MatchState state, ImmutableArray<QueueEntry> queue)
    {
        HexCell hex = state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).Order()
            .First(cell => maps.Map.Hexes.TryGetValue(cell, out StrategicHex? row) && !row.HasSeaAccess && row.Role != HexRole.NeutralBorder);
        _hexes = [hex];
        state = state with { Infrastructure = state.Infrastructure.SetItem(hex, new HexInfrastructure(5, 0, 1)) };
        return state.WithProduction(hex, new HexProduction(queue, 0, null));
    }

    // Three hexes of seat 1 that can build infantry.
    private MatchState Prepare(MatchState state)
    {
        _hexes = [.. state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1)) && BuildRules.AvailableItems(maps.Map, state, pair.Key).Contains(QueueItem.Infantry)).Select(pair => pair.Key).Order().Take(3)];
        return state;
    }
}
