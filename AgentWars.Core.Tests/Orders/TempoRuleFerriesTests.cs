using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the sweep that sends idle air units toward the fight.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tempoRuleAirFerry.test.ts</c>: an idle squadron ferries to the friendly airport nearest to the enemy, a claimed or holding squadron or one that can already strike stays, a two-hop airport is found, and an airport with no chain is not ordered. It also covers the model's own ferries and their drop reasons.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TempoRuleFerriesTests
{
    private static HexCell At(OrderFixture fixture, HexCell from, int distance, params HexCell[] skip) =>
        HexGrid.Disk(from, distance).Where(cell => HexLines.Distance(from, cell) == distance && fixture.Map.Hexes.ContainsKey(cell) && !skip.Contains(cell)).Order().First();

    private static OrderFixture Alone()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        return fixture with { State = fixture.State with { Units = [fixture.Air] } };
    }

    private static MatchState Airports(OrderFixture fixture, params HexCell[] airports)
    {
        MatchState state = fixture.State with { Infrastructure = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty.Add(fixture.Base, new HexInfrastructure(0, 1, 0)) };
        foreach (HexCell cell in airports)
        {
            state = state with { Control = state.Control.SetItem(cell, Owner.Of(OrderFixture.One)), Infrastructure = state.Infrastructure.SetItem(cell, new HexInfrastructure(0, 1, 0)) };
        }

        return state;
    }

    private static (OrderFixture Fixture, HexCell Forward, MatchState State) Forward()
    {
        OrderFixture fixture = Alone();
        HexCell forward = At(fixture, fixture.Base, 4);
        HexCell enemy = HexGrid.Disk(forward, 1).Where(cell => fixture.Map.Hexes.ContainsKey(cell) && HexLines.Distance(fixture.Base, cell) == 5).Order().First();
        OrderFixture withEnemy = fixture.WithEnemy(enemy);
        return (withEnemy, forward, Airports(withEnemy, forward));
    }

    private static ImmutableArray<FerryOrder> Sweep(OrderFixture fixture, MatchState state, params UnitId[] unavailable) =>
        TempoRuleFerries.Collect(fixture.Map, state, OrderFixture.One, unavailable.ToHashSet());

    [Fact]
    public void AnIdleSquadronFerriesForwardToTheCloserAirport()
    {
        (OrderFixture fixture, HexCell forward, MatchState state) = Forward();
        Assert.Equal(new FerryOrder(fixture.Air.Id, forward), Assert.Single(Sweep(fixture, state)));
    }

    [Fact]
    public void ASquadronThatStrikesOrFerriesAlreadyGetsNoSecondOrder()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        Assert.Empty(Sweep(fixture, state, fixture.Air.Id));
    }

    [Fact]
    public void HoldFireStopsTheFerrySweep()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        state = state with { StandingOrders = state.StandingOrders.SetItem(fixture.Air.Id, NewUnitOrders.HoldFire(fixture.Air.Id, fixture.Air.Owner, fixture.Air.Cell, 1)) };
        Assert.Empty(Sweep(fixture, state));
    }

    [Fact]
    public void ASquadronWithAnEnemyInStrikeRangeStaysWhereItIs()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        HexCell near = At(fixture, fixture.Base, 1);
        OrderFixture closer = (fixture with { State = state }).WithEnemy(near);
        Assert.Empty(Sweep(closer, closer.State));
    }

    [Fact]
    public void ASeatWithoutAnEnemyOrWithoutAnAirportOrdersNothing()
    {
        (OrderFixture fixture, _, MatchState state) = Forward();
        Assert.Empty(Sweep(fixture, state with { Units = [.. state.Units.Where(unit => unit.Owner.Seat != new SeatId(2))] }));
        Assert.Empty(Sweep(fixture, state with { Control = state.Control.Clear() }));
    }

    [Fact]
    public void ATwoHopAirportIsOrderedAndAnAirportWithNoChainIsNot()
    {
        OrderFixture fixture = Alone();
        HexCell far = At(fixture, fixture.Base, 8);
        HexCell middle = HexLines.StraightPath(fixture.Base, far) is { } path ? path[4] : throw new InvalidOperationException("No straight path.");
        OrderFixture withEnemy = fixture.WithEnemy(HexGrid.Disk(far, 1).Where(cell => fixture.Map.Hexes.ContainsKey(cell) && HexLines.Distance(fixture.Base, cell) > 8).Order().First());
        MatchState state = Airports(withEnemy, middle, far);
        Assert.Contains(Sweep(withEnemy, state), order => order.Destination == far);
        MatchState broken = state with { Infrastructure = state.Infrastructure.SetItem(middle, default) };
        Assert.DoesNotContain(Sweep(withEnemy, broken), order => order.Destination == far);
    }

    [Fact]
    public void AModelsFerryThatCannotBeFlownOrWhoseUnitStrikesIsDroppedWithAReason()
    {
        (OrderFixture fixture, HexCell forward, MatchState state) = Forward();
        FerryOrder good = new(fixture.Air.Id, forward);
        FerryOrder broken = new(fixture.Air.Id, fixture.Base);
        (ImmutableArray<FerryOrder> ferries, ImmutableArray<string> reasons) = TempoRuleFerries.Build(fixture.Map, state, OrderFixture.One, [broken, good], new HashSet<UnitId>(), new HashSet<UnitId>(), unit => $"[{unit}]");
        Assert.Equal([good], ferries);
        Assert.Equal([$"Ferry [{fixture.Air.Id}]: {FerryRoutes.AlreadyBased}"], reasons);
        (ImmutableArray<FerryOrder> striking, ImmutableArray<string> struck) = TempoRuleFerries.Build(fixture.Map, state, OrderFixture.One, [good], new HashSet<UnitId> { fixture.Air.Id }, new HashSet<UnitId>(), unit => $"[{unit}]");
        Assert.Empty(striking);
        Assert.Equal([$"Air unit [{fixture.Air.Id}] cannot strike and ferry in the same turn"], struck);
    }

    [Fact]
    public void TheSweepAfterAModelsFerryLeavesTheSquadronAlone()
    {
        (OrderFixture fixture, HexCell forward, MatchState state) = Forward();
        (ImmutableArray<FerryOrder> ferries, _) = TempoRuleFerries.Build(fixture.Map, state, OrderFixture.One, [new FerryOrder(fixture.Air.Id, forward)], new HashSet<UnitId>(), new HashSet<UnitId>(), unit => unit.ToString());
        Assert.Single(ferries);
    }
}
