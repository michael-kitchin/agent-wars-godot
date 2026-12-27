using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that parties play a battle's beats and leave it over the protocol.</summary>
/// <remarks>
/// <para>Purpose: A human commits, takes back and exits, a vacant seat misses its beats, and the local observer of an all-AI battle readies each beat.</para>
/// <para>When to use: Run by the test runner, with the in-process and the socket topology.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleBeatRequestTests(MapFixture maps) : IClassFixture<MapFixture>
{
    public static TheoryData<string> Topologies => TestTopologies.Names;

    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private SessionTestHarness Harness(string topology, string seats, BattleSettings settings) =>
        new(maps.Map, seats, turnLimit: 3, topology: TestTopologies.Of(topology), prepare: opening => BattleScenes.Contested(maps.Map, opening, settings, 1, 2));

    private static async Task<BattleView> FightAsync(TestClient asked, params TestClient[] others)
    {
        foreach (TestClient client in others)
        {
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }

        await asked.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await asked.WaitForAsync<BattleOfferUpdate>(_ => true);
        await asked.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        return (await asked.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!;
    }

    /// <summary>A human plays two beats against a scripted party, then the battle goes on.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AHumanCommitsTwoBeatsAndAMoveIsPlayed(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleView first = await FightAsync(client);
        BattleUnitView own = first.Units.First(unit => unit.Owner.Seat == new AgentWars.Core.Seats.SeatId(1));
        BattleCellView target = first.Cells.First(cell => cell.Terrain != TerrainKind.Water && HexGrid.Disk(own.Cell, 1).Contains(cell.Cell) && cell.Cell != own.Cell);
        BeatMove move = new(SubUnitId.TryParse(own.Id)!.Value, target.Cell);

        await client.SendAsync(new BeatReadyRequest(1, BeatOrders.None with { Moves = [move] }));
        BattleUpdate second = await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2);
        await client.SendAsync(new BeatReadyRequest(2, BeatOrders.None));
        BattleUpdate third = await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 3 || update.Notice?.Ended == true);

        Assert.NotNull(second.Playback);
        Assert.NotNull(third.Playback);
    }

    /// <summary>A bad row refuses the whole commit, and a stale beat is refused as stale.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ABadRowRefusesTheWholeCommit(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleView view = await FightAsync(client);
        BattleUnitView foe = view.Units.First(unit => unit.Owner.Seat == new AgentWars.Core.Seats.SeatId(2));
        BeatMove stolen = new(SubUnitId.TryParse(foe.Id)!.Value, view.Cells[0].Cell);

        await client.SendAsync(new BeatReadyRequest(1, BeatOrders.None with { Moves = [stolen] }));
        RequestRejected bad = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.InvalidOrders);
        await client.SendAsync(new BeatReadyRequest(9, BeatOrders.None));
        RequestRejected stale = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.StaleTurn);

        Assert.NotEmpty(bad.Detail);
        Assert.NotNull(stale);
        Assert.False(harness.Match.Battles.HasPlan(new AgentWars.Core.Seats.SeatId(1)));
    }

    /// <summary>The second human party's bad row refuses its commit with a reason, as the lead's does.</summary>
    /// <remarks>
    /// <para>Purpose: A human's orders are checked, never cleaned as an AI's draft is, whichever party it is.</para>
    /// <para>Expected outcome: The opposing human's march of a unit it does not own is refused with a reason, and it has no plan.</para>
    /// </remarks>
    /// <param name="topology">The topology.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task TheSecondHumanPartysBadRowIsRefusedWithAReason(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HH", Every);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await FightAsync(first, second);
        BattleView view = (await second.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!;
        Assert.Equal(2, view.Opposing.Seat?.Number);
        BattleUnitView foe = view.Units.First(unit => unit.Owner.Seat == new AgentWars.Core.Seats.SeatId(1));
        BeatMove stolen = new(SubUnitId.TryParse(foe.Id)!.Value, view.Cells[0].Cell);

        await second.SendAsync(new BeatReadyRequest(1, BeatOrders.None with { Moves = [stolen] }));
        RequestRejected bad = await second.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.InvalidOrders);

        Assert.NotEmpty(bad.Detail);
        Assert.False(harness.Match.Battles.HasPlan(new AgentWars.Core.Seats.SeatId(2)));
    }

    /// <summary>Taking Ready back keeps the beat from resolving, and a slot edit outside the area is refused.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task UnreadyKeepsTheBeatOpen(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HH", Every);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        BattleView view = await FightAsync(first, second);
        await second.WaitForAsync<BattleUpdate>(update => update.View is not null);

        await first.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await first.SendAsync(new BeatUnreadyRequest(1));
        await first.SendAsync(new BeatUnreadyRequest(9));
        await first.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.StaleTurn);
        Assert.False(harness.Match.Battles.HasPlan(new AgentWars.Core.Seats.SeatId(1)));
        await second.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await first.SendAsync(new BattleCargoSlotRequest(maps.Map.Hexes.Keys.Order().First(cell => view.Cells.All(row => row.Cell != cell)), SubUnitId.TryParse(view.Units[0].Id)!.Value, 0, null));
        await first.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.InvalidEdit);

        Assert.Equal(1, harness.Match.State.Battle!.Beat);
        await first.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await first.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2 || update.Notice?.Ended == true);
    }

    /// <summary>Either party of a battle between two humans may exit, and one exit is enough.</summary>
    [Theory]
    [InlineData("inProcess", 1)]
    [InlineData("inProcess", 2)]
    [InlineData("socket", 2)]
    public async Task EitherHumanPartyMayExit(string topology, int leaver)
    {
        await using SessionTestHarness harness = Harness(topology, "HH", Every);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await FightAsync(first, second);
        TestClient exiting = leaver == 1 ? first : second;

        await exiting.SendAsync(new ExitBattleRequest());

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        BattleUpdate ended = await first.WaitForAsync<BattleUpdate>(update => update.Notice?.Ended == true);
        Assert.NotNull(ended);
    }

    /// <summary>A party that drops misses its beats, and reclaims its seat in the battle.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ADroppedPartyMissesItsBeatAndReclaims(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HH", Every);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await FightAsync(first, second);
        await second.DisposeAsync();
        await first.WaitForViewAsync(update => update.Seats[1].Phase == SeatPhase.Vacant);

        await first.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await first.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2);
        await using TestClient back = await harness.ConnectSeatedClientAsync(2);
        await back.SendAsync(new BeatReadyRequest(2, BeatOrders.None));

        await harness.WaitUntilAsync(() => harness.Match.Battles.HasPlan(new AgentWars.Core.Seats.SeatId(2)));
        Assert.NotNull(harness.Match.State.Battle);
    }

    /// <summary>The local observer readies two AI-only beats and then exits.</summary>
    [Fact]
    public async Task AnObserverReadiesTwoBeatsAndExits()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, waitsForObserver: true, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off), 1, 2));
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await observer.WaitForAsync<BattleOfferUpdate>(_ => true);
        await observer.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);

        await observer.SendAsync(new BeatReadyRequest(1, BeatOrders.None));
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2);
        await observer.SendAsync(new BeatReadyRequest(2, BeatOrders.None));
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 3 || update.Notice?.Ended == true);
        await observer.SendAsync(new ExitBattleRequest());

        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
    }

    /// <summary>A beat that names one sub-unit twice in a list is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A changed client could otherwise fire or move one sub-unit many times in a beat.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: A rejection that names the double order, and no plan is kept.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    /// <param name="topology">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AUnitNamedTwiceRefusesTheWholeCommit(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleView view = await FightAsync(client);
        BattleUnitView own = view.Units.First(unit => unit.Owner.Seat == new AgentWars.Core.Seats.SeatId(1));
        BeatMove move = new(SubUnitId.TryParse(own.Id)!.Value, own.Cell);

        await client.SendAsync(new BeatReadyRequest(1, BeatOrders.None with { Moves = [move, move] }));
        RequestRejected refused = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.InvalidOrders);

        Assert.StartsWith("Duplicate beat order for", refused.Detail, StringComparison.Ordinal);
        Assert.False(harness.Match.Battles.HasPlan(new AgentWars.Core.Seats.SeatId(1)));
    }

    /// <summary>A player who comes back while a battle is offered gets the offer again.</summary>
    /// <remarks>
    /// <para>Purpose: The offer was sent once, so a lost connection would otherwise leave the player with no list and the turn with nobody to answer it.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The second connection receives the same offer.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AnOfferIsSentAgainToAPlayerWhoComesBack()
    {
        await using SessionTestHarness harness = Harness("inProcess", "HA", Every);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate first = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.DisposeAsync();
        // The claim is refused while the host still holds the seat for the old connection, and no other human sees it, so wait until the host says a seat is open again.
        await harness.WaitUntilAsync(() => harness.Session.AnySeatOpen);

        TestClient back = await harness.ConnectSeatedClientAsync(1);
        BattleOfferUpdate again = await back.WaitForAsync<BattleOfferUpdate>(_ => true);

        Assert.Equal(first.Offered.Select(row => row.Hex), again.Offered.Select(row => row.Hex));
    }
}
