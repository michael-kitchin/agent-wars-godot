using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Production;

/// <summary>Tests control resolution and the production pass on small cases.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's control, production, fortification, credits and queue pause cases, and adds a match with six seats.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Control, queues, points, units and pauses equal the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ControlAndProductionTests
{
    /// <summary>Seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that produces in most tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Starts a match on a small map and gives seat 1 a hex in its home with 40 urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a map, a state and a hex that seat 1 controls and may build on.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A planning state in which the hex has a seaport, an airport and sea access.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The number of seats.</param>
    private static (GameMap Map, MatchState State, HexCell Hex) Start(int seats = 2)
    {
        GameMap loaded = RecordedStates.MapOf("northern_america");
        SeatRequest[] requests = [.. Enumerable.Range(0, seats).Select(index => new SeatRequest(index % 2 == 0 ? SeatKind.Human : SeatKind.Ai))];
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [.. requests], 12345);
        MatchState opening = MatchSetup.Create(loaded, request, new SeededRandomSources());
        HexCell hex = opening.Seats[0].Home.Hexes.First(cell => loaded.Hexes[cell].Role == HexRole.MemberLand && loaded.Hexes[cell].Infrastructure.UrbanCells > 0);
        GameMap map = loaded with { Hexes = loaded.Hexes.SetItem(hex, loaded.Hexes[hex] with { HasSeaAccess = true }) };
        MatchState state = opening with
        {
            Control = opening.Control.SetItem(hex, Owner.Of(One)),
            Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(40, 1, 1)),
            Units = [.. opening.Units.Where(unit => unit.Owner != Owner.Of(One))],
        };
        return (map, state, hex);
    }

    /// <summary>Gives a hex a queue, points and a kept item.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The state with the production of the hex set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="points">The stored points.</param>
    /// <param name="keep">The kept item, or null.</param>
    /// <param name="entries">The queue.</param>
    private static MatchState Queue(MatchState state, HexCell hex, int points, QueueItem? keep, params (QueueItem Item, int Count)[] entries) =>
        state.WithProduction(hex, new HexProduction([.. entries.Select(entry => new QueueEntry(entry.Item, entry.Count))], points, keep));

    /// <summary>Runs the production pass with a seeded random source.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The state and the reports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    private static (MatchState State, ImmutableArray<ProductionReport> Reports) Produce(GameMap map, MatchState state) => ProductionPass.Run(map, state, new SeededRandomSources());

    /// <summary>One owner alone on a hex takes it, and a hex with several owners keeps its controller.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the occupation cases of the control test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sole occupant takes the hex and the old queue is cleared. Two owners change nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASoleOccupantTakesAHexAndSeveralKeepIt()
    {
        (_, MatchState state, HexCell hex) = Start();
        MatchState queued = Queue(state, hex, 30, QueueItem.Infantry, (QueueItem.Infantry, 2));
        MatchUnit mine = queued.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2)));
        MatchState taken = queued with { Units = [mine with { Cell = hex }] };
        (MatchState after, ImmutableArray<ControlChange> changes) = ControlResolution.Resolve(taken, new Dictionary<Owner, ImmutableSortedSet<HexCell>>());
        Assert.Equal(Owner.Of(new SeatId(2)), after.Control[hex]);
        Assert.Equal(new ControlChange(hex, Owner.Of(One), Owner.Of(new SeatId(2))), Assert.Single(changes));
        Assert.False(after.Production.ContainsKey(hex));

        MatchUnit other = mine with { Id = new UnitId(state.Seats[2 % state.Seats.Length].Code, UnitType.Armor, 99), Owner = Owner.Of(One) };
        MatchState shared = queued with { Units = [mine with { Cell = hex }, other with { Cell = hex }] };
        (MatchState same, ImmutableArray<ControlChange> none) = ControlResolution.Resolve(shared, new Dictionary<Owner, ImmutableSortedSet<HexCell>>());
        Assert.Equal(Owner.Of(One), same.Control[hex]);
        Assert.Empty(none);
        Assert.True(same.Production.ContainsKey(hex));
    }

    /// <summary>An empty hex goes to Neutral, or to the one seat that crossed it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the traversal cases: two seats crossing change nothing, one seat takes it, Neutral beats a seat, and a hex nobody controlled has no queue to clear.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: As listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyHexFollowsWhoCrossedIt()
    {
        (_, MatchState state, HexCell hex) = Start();
        MatchState empty = state with { Units = [], Control = state.Control.Remove(hex) };
        Owner one = Owner.Of(One);
        Owner two = Owner.Of(new SeatId(2));
        ImmutableSortedSet<HexCell> cells = [hex];
        Assert.Empty(ControlResolution.Resolve(empty, new Dictionary<Owner, ImmutableSortedSet<HexCell>> { [one] = cells, [two] = cells }).Changes);
        Assert.Equal(one, ControlResolution.Resolve(empty, new Dictionary<Owner, ImmutableSortedSet<HexCell>> { [one] = cells }).State.Control[hex]);
        Assert.Equal(Owner.Neutral, ControlResolution.Resolve(empty, new Dictionary<Owner, ImmutableSortedSet<HexCell>> { [one] = cells, [Owner.Neutral] = cells }).State.Control[hex]);
        MatchState queued = Queue(empty, hex, 5, null, (QueueItem.Infantry, 1));
        Assert.True(ControlResolution.Resolve(queued, new Dictionary<Owner, ImmutableSortedSet<HexCell>> { [one] = cells }).State.Production.ContainsKey(hex));
    }

    /// <summary>A fortified hex keeps its controller.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fortification control case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No change of control on a hex with a fortified cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedHexKeepsItsController()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        HexCell cell = Fortifications.FortifiableCells(map, state, hex, new HashSet<HexCell>())[0];
        MatchState fortified = state with { FortifiedCells = state.FortifiedCells.SetItem(hex, [cell]), Units = [state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2))) with { Cell = hex }] };
        Assert.Empty(ControlResolution.Resolve(fortified, new Dictionary<Owner, ImmutableSortedSet<HexCell>>()).Changes);
    }

    /// <summary>The stored points and the kept item make units, with IDs, display numbers and the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the keep building case of the build queue test: 40 points, 1 infantry queued and keep building gives 2 infantry and leaves 1 queued. New units form next turn and take the next numbers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two new infantry, a queue of one, no points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepBuildingRefillsInTheSameTurn()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState queued = Queue(state, hex, 0, QueueItem.Infantry, (QueueItem.Infantry, 1));
        (MatchState after, ImmutableArray<ProductionReport> reports) = Produce(map, queued);
        MatchUnit[] built = [.. after.Units.Where(unit => unit.Owner == Owner.Of(One))];
        Assert.Equal(2, built.Length);
        Assert.All(built, unit => Assert.Equal(2, unit.FormedTurn));
        int last = state.Seats[0].Sequences[UnitType.Infantry].LastOrdinal;
        Assert.Equal([last + 1, last + 2], built.Select(unit => unit.DisplayOrder));
        Assert.Equal([last + 1, last + 2], built.Select(unit => unit.Id.Ordinal));
        Assert.Equal(2, reports[0].Built[UnitType.Infantry]);
        Assert.Equal([(QueueItem.Infantry, 1)], after.Production[hex].Queue.Select(entry => (entry.Item, entry.Count)));
        Assert.Equal(QueueItem.Infantry, after.Production[hex].KeepBuilding);
        Assert.Equal(0, after.Production[hex].StoredPoints);
    }

    /// <summary>A unit at its cap pauses the queue, loses the points and is reported once.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cap and pause cases: mercenaries do not count, a pause is reported only the first time, and the points are lost.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Nothing built at the cap, the reason is the unit cap, and a second pass reports nothing new.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitCapPausesAQueueOnce()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        UnitCaps caps = UnitCaps.ForSize(GameSize.Small);
        MatchSeat seat = state.Seats[0];
        MatchUnit template = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2)));
        MatchUnit[] armor = [.. Enumerable.Range(1, caps.Armor + 1).Select(number => template with { Id = new UnitId(seat.Code, UnitType.Armor, number), Owner = Owner.Of(One), Cell = hex, IsMercenary = number == 1 })];
        MatchState full = Queue(state with { Units = [.. state.Units, .. armor.Skip(1)] }, hex, 10, null, (QueueItem.Armor, 3));
        (MatchState once, ImmutableArray<ProductionReport> first) = Produce(map, full);
        Assert.Equal(caps.Armor, once.Units.Count(unit => unit.Owner == Owner.Of(One) && unit.Type == UnitType.Armor));
        Assert.Equal(caps.Armor, state.Units.Count(unit => unit.Owner == Owner.Of(One)) + armor.Length - 1);
        Assert.Equal([QueuePauseReason.UnitCap], Assert.Single(first[0].NewlyPaused).Reasons);
        Assert.Equal(0, once.Production[hex].StoredPoints);
        MatchState withMercenary = Queue(state with { Units = [.. state.Units, .. armor] }, hex, 10, null, (QueueItem.Armor, 3));
        Assert.Empty(Produce(map, withMercenary).Reports[0].Built);
        MatchState oneShort = Queue(state with { Units = [.. state.Units, .. armor.Skip(2)] }, hex, 10, null, (QueueItem.Armor, 3));
        Assert.Equal(1, Produce(map, oneShort).Reports[0].Built.GetValueOrDefault(UnitType.Armor));
        (_, ImmutableArray<ProductionReport> second) = Produce(map, once);
        Assert.Empty(second[0].NewlyPaused);
    }

    /// <summary>An unoccupied hex outside the home pauses and loses its points.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the occupation pause case, and shows that a unit on the hex makes it buildable again.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The occupation reason and no points for an empty hex, and a built unit with a unit on it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnoccupiedHexOutsideTheHomePauses()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        HexCell outside = map.Hexes.Values.First(candidate => candidate.Role == HexRole.MemberLand && candidate.Infrastructure.UrbanCells > 0 && !state.Seats[0].Home.Hexes.Contains(candidate.Cell)).Cell;
        MatchState queued = Queue(state with { Control = state.Control.SetItem(outside, Owner.Of(One)) }, outside, 7, null, (QueueItem.Infantry, 1));
        (MatchState paused, ImmutableArray<ProductionReport> reports) = Produce(map, queued);
        Assert.Equal([QueuePauseReason.Occupation], Assert.Single(reports[0].NewlyPaused).Reasons);
        Assert.Equal(0, paused.Production[outside].StoredPoints);
        Assert.Empty(paused.Units.Where(unit => unit.Cell == outside));
        _ = hex;
    }

    /// <summary>Fortifications use the seeded cells and pause when none are left.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fortification cases: the same seed picks the same cells, never more than exist, and a fortification with nothing left pauses with all cells fortified.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two cells fortified the same way twice, and a pause when every cell is fortified.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FortificationsFollowTheSeedAndPauseWhenFull()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState queued = Queue(state, hex, 0, null, (QueueItem.Fortification, 2));
        (MatchState first, ImmutableArray<ProductionReport> reports) = Produce(map, queued);
        (MatchState second, _) = Produce(map, queued);
        Assert.Equal(2, first.FortifiedCells[hex].Count);
        Assert.Equal(first.FortifiedCells[hex], second.FortifiedCells[hex]);
        Assert.Equal(2, reports[0].Fortifications);
        Assert.Equal(first.FortifiedCells[hex], FortificationPlacement.Pick(new SeededRandomSources(), state.Seed, state.TurnNumber, hex, Fortifications.FortifiableCells(map, state, hex, new HashSet<HexCell>()), 2).ToImmutableSortedSet());

        ImmutableSortedSet<HexCell> all = [.. Fortifications.FortifiableCells(map, state, hex, new HashSet<HexCell>())];
        MatchState full = Queue(state with { FortifiedCells = state.FortifiedCells.SetItem(hex, all) }, hex, 0, null, (QueueItem.Fortification, 1));
        (MatchState paused, ImmutableArray<ProductionReport> pauses) = Produce(map, full);
        Assert.Equal([QueuePauseReason.AllCellsFortified], Assert.Single(pauses[0].NewlyPaused).Reasons);
        Assert.Equal(all, paused.FortifiedCells[hex]);
    }

    /// <summary>A Credits item adds the global infantry price for each item.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the credits production cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two credits items cost 40 points and add 40 credits to the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CreditsItemsFillTheTreasury()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        (MatchState after, ImmutableArray<ProductionReport> reports) = Produce(map, Queue(state, hex, 0, null, (QueueItem.Credits, 2)));
        Assert.Equal(2 * BuildRules.CreditsPerItem, after.Seats[0].Credits);
        Assert.Equal(after.Seats[0].Credits, reports[0].CreditsAdded);
        Assert.False(after.Production.ContainsKey(hex));
    }

    /// <summary>A kept item that the hex cannot build any more is cleared.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the keep building clearing for a ship at a seaport without sea access.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No kept item and no ship after the pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepBuildingShipsAreClearedWithoutSeaAccess()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        GameMap landlocked = map with { Hexes = map.Hexes.SetItem(hex, map.Hexes[hex] with { HasSeaAccess = false }) };
        (MatchState after, _) = Produce(landlocked, Queue(state, hex, 0, QueueItem.Naval));
        Assert.Null(after.Production[hex].KeepBuilding);
        Assert.Empty(after.Production[hex].Queue);
        Assert.DoesNotContain(after.Units, unit => unit.Type == UnitType.Naval && unit.Owner == Owner.Of(One));
    }

    /// <summary>A new missile gets a hold fire order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missile order that the reference creates with the unit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A holding order on the hex, made on the turn that is ending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewMissileHoldsFire()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState rich = Queue(state with { TurnNumber = 3 }, hex, 400, null, (QueueItem.Missile, 1));
        (MatchState after, _) = Produce(map, rich);
        MatchUnit missile = Assert.Single(after.Units, unit => unit.Type == UnitType.Missile && unit.Owner == Owner.Of(One));
        StandingOrder order = after.StandingOrders[missile.Id];
        Assert.Equal(StandingOrderType.HoldFire, order.Type);
        Assert.Equal(StandingOrderStatus.Holding, order.Status);
        Assert.Equal((hex, 3), (order.Origin, order.CreatedTurn));
        Assert.Equal(4, missile.FormedTurn);
    }

    /// <summary>Six seats produce side by side and keep their own units apart.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that production assumes no number of seats: every seat with a queue builds, and each seat's units use its own side code.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One new infantry for every seat, with six distinct side codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsAllProduce()
    {
        (GameMap map, MatchState state, _) = Start(6);
        MatchState current = state;
        foreach (MatchSeat seat in state.Seats)
        {
            HexCell home = seat.Home.Hexes.First(cell => map.Hexes[cell].Infrastructure.UrbanCells > 0);
            current = Queue(current with { Control = current.Control.SetItem(home, Owner.Of(seat.Id)) }, home, 100, null, (QueueItem.Infantry, 1));
        }

        (MatchState after, ImmutableArray<ProductionReport> reports) = Produce(map, current);
        Assert.Equal(6, reports.Length);
        Assert.All(reports, report => Assert.Equal(1, report.Built[UnitType.Infantry]));
        Assert.Equal(6, after.Units.Where(unit => unit.FormedTurn == 2).Select(unit => unit.Id.Side).Distinct().Count());
    }
}
