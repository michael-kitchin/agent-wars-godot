using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Plays orders of every kind, and a slot edit, in a battle that holds aircraft, armor and a ship.</summary>
/// <remarks>
/// <para>Purpose: The other battle tests fight with infantry only. This one puts a seaport and an airport in the battle area, so that the boarding, strike, drop and ferry orders and a slot edit on a ship reach the core over the protocol.</para>
/// <para>When to use: Run by the test runner, with the in-process and the socket topology.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleEveryOrderTests(MapFixture maps) : IClassFixture<MapFixture>
{
    public static TheoryData<string> Topologies => ["inProcess", "socket"];

    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private static readonly SeatId Me = new(1);

    private static ITestTopology TopologyOf(string name) => name == "socket" ? new SocketTopology() : new InProcessTopology();

    /// <summary>Makes a match where seat 1 has infantry, armor, aircraft and a ship on a port hex, and seat 2 has infantry and armor.</summary>
    private SessionTestHarness Harness(string topology)
    {
        MatchState start = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell port = BattleScenes.PortHex(maps.Map, start);
        return new(maps.Map, "HA", turnLimit: 3, topology: TopologyOf(topology), prepare: opening =>
        {
            MatchState state = BattleScenes.ContestedOn(opening with { Settings = opening.Settings with { Battles = Every } }, port, 1, 2);
            state = BattleScenes.With(state, port, 1, UnitType.Air, UnitType.Naval, UnitType.Armor, UnitType.Infantry);
            return BattleScenes.With(state, port, 2, UnitType.Armor);
        });
    }

    private static async Task<BattleView> FightAsync(TestClient client)
    {
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        return (await client.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!;
    }

    private static SubUnitId Id(BattleUnitView unit) => SubUnitId.TryParse(unit.Id)!.Value;

    /// <summary>Picks the first row that the host accepts, so that the test does not hard-code a placement.</summary>
    private static T Legal<T>(SessionTestHarness harness, string what, IEnumerable<T> rows, Func<T, BeatOrders> wrap)
    {
        foreach (T row in rows)
        {
            if (BattleBeat.Resolve(harness.Match.Map, harness.Match.State, [(Me, wrap(row))], new SeededRandomSources()).Failure is null)
            {
                return row;
            }
        }

        throw new InvalidOperationException($"The scene has no legal {what} row.");
    }

    /// <summary>A ship takes infantry aboard at its port with a slot edit, and the same ship cannot unload in a battle.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ASlotEditLoadsAShipAtItsPortButNeverUnloadsIt(string topology)
    {
        await using SessionTestHarness harness = Harness(topology);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleView view = await FightAsync(client);
        BattleUnitView ship = view.Units.First(unit => unit.Owner.Seat == Me && unit.Type == UnitType.Naval);
        BattleUnitView passenger = view.Units.First(unit => unit.Owner.Seat == Me && unit.Type == UnitType.Infantry && unit.Cell == ship.Cell && unit.EmbarkedOn is null);

        await client.SendAsync(new BattleCargoSlotRequest(ship.Cell, Id(ship), 1, Id(passenger)));
        BattleUpdate loaded = await client.WaitForAsync<BattleUpdate>(update => update.View?.Units.Any(unit => unit.Id == passenger.Id && unit.EmbarkedOn == ship.Id) == true);
        await client.SendAsync(new BattleCargoSlotRequest(ship.Cell, Id(ship), 1, null));
        RequestRejected refused = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.InvalidEdit);

        Assert.Equal(ship.Id, harness.Match.State.Battle!.SubUnits.First(unit => unit.Id.ToString() == passenger.Id).EmbarkedOn?.ToString());
        Assert.Equal(SlotEdits.DebarkNotAvailable, refused.Detail);
        Assert.NotNull(loaded);
    }

    /// <summary>A human commits a move, ranged fire, a strike and a boarding in one beat, then a drop and a ferry in the next.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AHumanPlaysEveryKindOfOrderInTwoBeats(string topology)
    {
        await using SessionTestHarness harness = Harness(topology);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleView view = await FightAsync(client);
        BattleUnitView[] own = [.. view.Units.Where(unit => unit.Owner.Seat == Me && unit.EmbarkedOn is null)];
        HexCell[] enemyCells = [.. view.Units.Where(unit => unit.Owner.Seat != Me).Select(unit => unit.Cell).Distinct()];
        BattleUnitView ship = own.First(unit => unit.Type == UnitType.Naval);
        BattleUnitView[] aircraft = [.. own.Where(unit => unit.Type == UnitType.Air)];

        BeatEmbark embark = Legal(harness, "embark", own.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor).Select(unit => new BeatEmbark(Id(unit), Id(ship))), row => BeatOrders.None with { Embarks = [row] });
        BeatMove move = Legal(harness, "move", own.Where(unit => unit.Type == UnitType.Infantry && Id(unit) != embark.Unit).SelectMany(unit => enemyCells.Select(cell => new BeatMove(Id(unit), cell))), row => BeatOrders.None with { Moves = [row] });
        BeatOrders first = BeatOrders.None with { Moves = [move], Embarks = [embark] };
        Assert.Null(harness.Match.Battles.CheckBeat(Me, first));

        await client.SendAsync(new BeatReadyRequest(1, first));
        BattleUpdate second = await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 2);
        Assert.NotNull(second.Playback);
        Assert.Contains(second.View!.Units, unit => unit.Id == embark.Unit.ToString() && unit.EmbarkedOn == ship.Id);

        // Fire, a strike, a drop and a ferry come in the second beat, each from its own unit, so that none of them takes another's place.
        BattleUnitView[] flying = [.. second.View.Units.Where(unit => unit.Owner.Seat == Me && unit.Type == UnitType.Air)];
        HexCell[] targets = [.. second.View.Units.Where(unit => unit.Owner.Seat != Me).Select(unit => unit.Cell).Distinct()];
        BeatFire fire = Legal(harness, "ranged", targets.Select(cell => new BeatFire(Id(second.View.Units.First(unit => unit.Owner.Seat == Me && unit.Type == UnitType.Armor)), cell)), row => BeatOrders.None with { Ranged = [row] });
        BeatStrike strike = Legal(harness, "strike", targets.Select(cell => new BeatStrike(Id(flying[0]), cell, StrikeTarget.Units)), row => BeatOrders.None with { Strikes = [row] });
        BeatDrop drop = Legal(harness, "drop", targets.Select(cell => new BeatDrop(Id(flying[1]), cell)), row => BeatOrders.None with { Drops = [row] });
        BeatFerry ferry = Legal(harness, "ferry", second.View.Cells.Select(cell => new BeatFerry(Id(flying[2]), cell.Cell)), row => BeatOrders.None with { Ferries = [row] });
        BeatOrders next = BeatOrders.None with { Ranged = [fire], Strikes = [strike], Drops = [drop], Ferries = [ferry] };
        Assert.Null(harness.Match.Battles.CheckBeat(Me, next));

        await client.SendAsync(new BeatReadyRequest(2, next));
        BattleUpdate third = await client.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 3 || update.Notice?.Ended == true);

        Assert.NotNull(third.Playback);
    }

    /// <summary>A commit whose boarding is refused after the beat's fire changes nothing in the match.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ACommitRefusedAfterItsFireChangesNothing(string topology)
    {
        await using SessionTestHarness harness = Harness(topology);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleView view = await FightAsync(client);
        MatchState before = harness.Match.State;
        BattleUnitView[] own = [.. view.Units.Where(unit => unit.Owner.Seat == Me && unit.EmbarkedOn is null)];
        BattleUnitView flying = own.First(unit => unit.Type == UnitType.Air);
        BeatAttempt Dry(BeatOrders orders) => BattleBeat.Resolve(harness.Match.Map, before, [(Me, orders)], new SeededRandomSources());

        // A land unit boarding a unit that carries nothing is refused only after the fire.
        BeatEmbark boarding = own.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor)
            .SelectMany(unit => own.Where(carrier => carrier.Type == UnitType.Air).Select(carrier => new BeatEmbark(Id(unit), Id(carrier))))
            .First(row => Dry(BeatOrders.None with { Embarks = [row] }).Failure is not null);
        BeatOrders orders = BeatOrders.None with { Strikes = [new BeatStrike(Id(flying), view.Cells[0].Cell, StrikeTarget.Units)], Embarks = [boarding] };
        BeatAttempt dry = Dry(orders);

        await client.SendAsync(new BeatReadyRequest(1, orders));
        RequestRejected refused = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.InvalidOrders);

        Assert.Equal(dry.Failure, refused.Detail);
        MatchState after = harness.Match.State;
        Assert.True(before.Units.SequenceEqual(after.Units) && before.Rubble.SequenceEqual(after.Rubble) && before.Infrastructure.SequenceEqual(after.Infrastructure) && before.FortifiedCells.SequenceEqual(after.FortifiedCells), "A refused commit changed the match.");
        Assert.Same(before.Battle, after.Battle);
        Assert.False(harness.Match.Battles.HasPlan(Me));
    }
}
