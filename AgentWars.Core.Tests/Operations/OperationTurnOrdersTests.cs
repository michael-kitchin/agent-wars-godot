using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the orders that air operations give for the turn.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationTurnOrders.test.ts</c>: a carrier in transit on the launch airport drops and on another airport ferries, a muster orders nothing but holds its carrier, the merge removes the carrier's strike and appends the drop, and a two-infantry operation drops only when both are aboard.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationTurnOrdersTests
{
    private static (OrderFixture Fixture, MatchUnit[] Cargo, HexCell City, HexCell Other) Scene(int cargoCount, params bool[] aboard)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        List<MatchUnit> cargo = [];
        for (int index = 0; index < cargoCount; index++)
        {
            (fixture, MatchUnit unit) = fixture.WithOwn(fixture.Base, UnitType.Infantry, 80 + index);
            MatchUnit placed = aboard[index] ? unit with { Carrier = fixture.Air.Id } : unit;
            fixture = fixture with { State = fixture.State with { Units = [.. fixture.State.Units.Select(candidate => candidate.Id == unit.Id ? placed : candidate)] } };
            cargo.Add(placed);
        }

        HexCell city = fixture.Land(false);
        HexCell other = fixture.Land(true);
        return (fixture, [.. cargo], city, other);
    }

    private static Operation Air(OrderFixture fixture, MatchUnit[] cargo, HexCell city, OperationPhase phase, HexCell? landing) => new()
    {
        Id = "seat1-op1",
        Method = OperationMethod.Air,
        Objective = city,
        Muster = fixture.Base,
        Landing = landing,
        Units = [.. cargo.Select(unit => unit.Id)],
        Carriers = [fixture.Air.Id],
        Phase = phase,
        Source = OperationSource.Engine,
        LaunchedTurn = 1,
        PhaseTurn = 1,
    };

    private static MatchState With(OrderFixture fixture, Operation operation, HexCell? airAt = null)
    {
        MatchState state = fixture.State.WithSeat(OrderFixture.One, own => own with { Memory = own.Memory with { Operations = [operation] } });
        return airAt is { } cell ? state with { Units = [.. state.Units.Select(unit => unit.Id == fixture.Air.Id ? unit with { Cell = cell } : unit)] } : state;
    }

    [Fact]
    public void TransitOnTheLaunchAirportDropsAndAnotherAirportFerries()
    {
        (OrderFixture fixture, MatchUnit[] cargo, HexCell city, HexCell other) = Scene(1, true);
        OperationOrderSet drop = OperationTurnOrders.For(With(fixture, Air(fixture, cargo, city, OperationPhase.Transit, fixture.Base)), OrderFixture.One);
        Assert.Equal(new AirDropOrder(fixture.Air.Id, city), Assert.Single(drop.Drops));
        Assert.Empty(drop.Ferries);
        OperationOrderSet ferry = OperationTurnOrders.For(With(fixture, Air(fixture, cargo, city, OperationPhase.Transit, fixture.Base), other), OrderFixture.One);
        Assert.Equal(new FerryOrder(fixture.Air.Id, fixture.Base), Assert.Single(ferry.Ferries));
        Assert.Empty(ferry.Drops);
    }

    [Fact]
    public void MusterListsTheCarrierAndOrdersNothing()
    {
        (OrderFixture fixture, MatchUnit[] cargo, HexCell city, _) = Scene(1, false);
        OperationOrderSet muster = OperationTurnOrders.For(With(fixture, Air(fixture, cargo, city, OperationPhase.Muster, fixture.Base)), OrderFixture.One);
        Assert.Empty(muster.Ferries);
        Assert.Empty(muster.Drops);
        Assert.Contains(fixture.Air.Id, muster.Carriers);
    }

    [Fact]
    public void ATransitWithoutALandingOrOfASeaOperationOrdersNothing()
    {
        (OrderFixture fixture, MatchUnit[] cargo, HexCell city, _) = Scene(1, true);
        OperationOrderSet noLanding = OperationTurnOrders.For(With(fixture, Air(fixture, cargo, city, OperationPhase.Transit, null)), OrderFixture.One);
        Assert.Empty(noLanding.Ferries);
        Assert.Empty(noLanding.Drops);
        Assert.Contains(fixture.Air.Id, noLanding.Carriers);
        OperationOrderSet sea = OperationTurnOrders.For(With(fixture, Air(fixture, cargo, city, OperationPhase.Transit, fixture.Base) with { Method = OperationMethod.Sea }), OrderFixture.One);
        Assert.Empty(sea.Carriers);
    }

    [Fact]
    public void TheMergeRemovesTheCarriersStrikeKeepsAnotherAndAppendsTheDrop()
    {
        (OrderFixture fixture, _, HexCell city, HexCell other) = Scene(0);
        UnitId carrier = fixture.Air.Id;
        UnitId second = fixture.State.Units.First(unit => unit.Id != carrier).Id;
        var orders = new OrderSet
        {
            AirStrikes = [new AirStrike(carrier, city, StrikeTarget.Units), new AirStrike(second, city, StrikeTarget.Units)],
            Ferries = [new FerryOrder(carrier, other)],
        };
        OrderSet merged = OperationTurnOrders.Merge(orders, new OperationOrderSet([], [new AirDropOrder(carrier, city)], new HashSet<UnitId> { carrier }));
        Assert.Equal([second], merged.AirStrikes.Select(row => row.Unit));
        Assert.Empty(merged.Ferries);
        Assert.Equal(carrier, Assert.Single(merged.AirDrops).Unit);
    }

    [Fact]
    public void ATwoInfantryOperationDropsOnlyWhenBothAreAboard()
    {
        (OrderFixture partial, MatchUnit[] cargo, HexCell city, _) = Scene(2, true, false);
        OperationOrderSet one = OperationTurnOrders.For(With(partial, Air(partial, cargo, city, OperationPhase.Transit, partial.Base)), OrderFixture.One);
        Assert.Empty(one.Drops);
        Assert.Empty(one.Ferries);
        (OrderFixture full, MatchUnit[] both, HexCell target, _) = Scene(2, true, true);
        OperationOrderSet all = OperationTurnOrders.For(With(full, Air(full, both, target, OperationPhase.Transit, full.Base)), OrderFixture.One);
        Assert.Equal(target, Assert.Single(all.Drops).Target);
    }
}
