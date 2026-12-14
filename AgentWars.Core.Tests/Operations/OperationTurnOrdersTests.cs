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
    /// <summary>Builds a fixture with infantry cargo for an air operation.</summary>
    /// <remarks>
    /// <para>Purpose: Places the infantry at the base, puts the chosen ones aboard the air unit, and finds a far city and a near hex.</para>
    /// <para>When to use: Called at the start of each case.</para>
    /// <para>Expected outcome: The fixture, the cargo units, a city out of strike range and a hex within range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cargoCount">How many infantry to add.</param>
    /// <param name="aboard">For each infantry, whether it is aboard the air unit.</param>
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

    /// <summary>Makes an air operation of the fixture's air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Cases vary the phase and the landing.</para>
    /// <para>When to use: Called to build the operation that goes into the seat's memory.</para>
    /// <para>Expected outcome: An engine air operation that musters at the base and carries the given cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture.</param>
    /// <param name="cargo">The infantry.</param>
    /// <param name="city">The objective.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="landing">The landing hex, or null.</param>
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

    /// <summary>Stores an operation in the seat's memory and may move the air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The orders depend on where the air unit stands.</para>
    /// <para>When to use: Called before asking for the orders.</para>
    /// <para>Expected outcome: The state with the operation, and the air unit on the hex when one is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture.</param>
    /// <param name="operation">The operation to store.</param>
    /// <param name="airAt">Where to move the air unit, or null to leave it.</param>
    private static MatchState With(OrderFixture fixture, Operation operation, HexCell? airAt = null)
    {
        MatchState state = fixture.State.WithSeat(OrderFixture.One, own => own with { Memory = own.Memory with { Operations = [operation] } });
        return airAt is { } cell ? state with { Units = [.. state.Units.Select(unit => unit.Id == fixture.Air.Id ? unit with { Cell = cell } : unit)] } : state;
    }

    /// <summary>A carrier in transit drops its cargo at the launch airport and flies back to it from another hex.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the two orders an air transit gives.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: On the landing airport, one drop on the objective and no ferry. On another hex, one ferry to the landing airport and no drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A muster lists its carrier as busy but gives no order.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the muster phase holds the carrier without flying it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No ferries and no drops, and the carrier is in the carrier set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MusterListsTheCarrierAndOrdersNothing()
    {
        (OrderFixture fixture, MatchUnit[] cargo, HexCell city, _) = Scene(1, false);
        OperationOrderSet muster = OperationTurnOrders.For(With(fixture, Air(fixture, cargo, city, OperationPhase.Muster, fixture.Base)), OrderFixture.One);
        Assert.Empty(muster.Ferries);
        Assert.Empty(muster.Drops);
        Assert.Contains(fixture.Air.Id, muster.Carriers);
    }

    /// <summary>A transit with no landing gives no order, and a sea operation does not hold an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the two cases where the air rules stay out.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With no landing, no ferries or drops but the carrier is still held. For a sea operation, the carrier set is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Merging the operation's orders into a seat's orders replaces the carrier's own orders.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the operation's air unit does not strike or ferry on its own the turn it drops.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The carrier's strike and ferry are gone, another unit's strike stays, and one drop for the carrier is added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>An air operation with two infantry drops only once both are aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a half-loaded carrier waits.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With one aboard, no drops and no ferries. With both aboard, one drop on the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
