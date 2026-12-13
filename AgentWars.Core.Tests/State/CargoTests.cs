using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.State;

/// <summary>Checks the cargo rules: who sits out, what is lost with a carrier, and how cargo follows.</summary>
/// <remarks>
/// <para>Purpose: Guards <see cref="Cargo"/>, and what carriers change in transfers, standing orders, payroll, hires and dismissals.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's cargo effects.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CargoTests
{
    /// <summary>The first seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that owns the units below.</para>
    /// <para>When to use: In every case.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Makes a state with a ship or air unit and two passengers.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded carrier on a given hex.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The map, the state, the carrier and its two passengers, all of seat 1 and all mercenaries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="carrierType">The carrier's type.</param>
    /// <param name="water">Whether the carrier and its passengers stand in a water hex.</param>
    private static (GameMap Map, MatchState State, MatchUnit Carrier, MatchUnit First, MatchUnit Second) Start(UnitType carrierType, bool water)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        HexCell cell = map.Hexes.Values.First(hex => water ? hex.Terrain == AgentWars.Core.Terrain.TerrainKind.Water : hex.Role == HexRole.MemberLand).Cell;
        SideCode side = opening.Seats[0].Code;
        MatchUnit carrier = MercenaryFixture.Unit(opening, Owner.Of(One), side, carrierType, cell, 90, true);
        MatchUnit first = MercenaryFixture.Unit(opening, Owner.Of(One), side, UnitType.Infantry, cell, 91, true) with { Carrier = carrier.Id };
        MatchUnit second = MercenaryFixture.Unit(opening, Owner.Of(One), side, UnitType.Infantry, cell, 92) with { Carrier = carrier.Id };
        return (map, opening with { Units = [.. opening.Units, carrier, first, second] }, carrier, first, second);
    }

    /// <summary>A passenger of a ship at sea sits out, and one on a coast fights.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rule for ships.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True in a water hex and false in a land hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipsPassengerSitsOutAtSeaAndFightsOnTheCoast()
    {
        (GameMap sea, MatchState atSea, _, MatchUnit swimmer, _) = Start(UnitType.Naval, true);
        Assert.True(Cargo.SitsOut(sea, atSea, swimmer));
        Assert.False(Cargo.RidesInAir(atSea, swimmer));
        (GameMap land, MatchState onLand, _, MatchUnit walker, _) = Start(UnitType.Naval, false);
        Assert.False(Cargo.SitsOut(land, onLand, walker));
    }

    /// <summary>A passenger of an air unit always sits out and rides in the air.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rule for air units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True on land and at sea.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitsPassengerAlwaysSitsOut()
    {
        (GameMap map, MatchState state, _, MatchUnit passenger, _) = Start(UnitType.Air, false);
        Assert.True(Cargo.SitsOut(map, state, passenger));
        Assert.True(Cargo.RidesInAir(state, passenger));
    }

    /// <summary>A passenger whose carrier is gone does not sit out.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a carrier that is no longer in the state does not count.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for both rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APassengerOfAGoneCarrierFights()
    {
        (GameMap map, MatchState state, MatchUnit carrier, MatchUnit passenger, _) = Start(UnitType.Air, true);
        MatchState without = state with { Units = [.. state.Units.Where(unit => unit.Id != carrier.Id)] };
        Assert.False(Cargo.SitsOut(map, without, passenger));
        Assert.False(Cargo.RidesInAir(without, passenger));
    }

    /// <summary>A lost carrier takes both passengers, once, and passengers follow a living carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the loss and the following of cargo.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both passengers are lost with the carrier's ID, a second call finds none, and a moved carrier takes its cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostCarrierTakesItsCargoAndALivingOneBringsItAlong()
    {
        (GameMap map, MatchState state, MatchUnit carrier, MatchUnit first, MatchUnit second) = Start(UnitType.Naval, true);
        (MatchState after, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> lost) = Cargo.RemovePassengers(state, [carrier.Id, carrier.Id]);
        Assert.Equal([first.Id, second.Id], lost.Select(item => item.Passenger.Id));
        Assert.All(lost, item => Assert.Equal(carrier.Id, item.Carrier));
        Assert.DoesNotContain(after.Units, unit => unit.Id == first.Id || unit.Id == second.Id);
        Assert.Contains(after.Units, unit => unit.Id == carrier.Id);
        Assert.Empty(Cargo.RemovePassengers(after, [carrier.Id]).Lost);
        HexCell other = map.Hexes.Keys.First(cell => cell != carrier.Cell);
        MatchState moved = state with { Units = [.. state.Units.Select(unit => unit.Id == carrier.Id ? unit with { Cell = other } : unit)] };
        Assert.All(Cargo.Follow(moved).Units.Where(unit => unit.Carrier == carrier.Id), unit => Assert.Equal(other, unit.Cell));
    }

    /// <summary>A unit turned Neutral keeps its carrier, and a unit with cargo cannot be hired.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the transfers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The carrier link survives <see cref="UnitTransfer.ToNeutral"/>, and <see cref="UnitTransfer.ToSeat"/> throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralUnitsKeepTheirCarrierAndAreNotHiredLoaded()
    {
        (_, MatchState state, MatchUnit carrier, MatchUnit first, _) = Start(UnitType.Naval, true);
        MatchState neutral = UnitTransfer.ToNeutral(state, [carrier.Id, first.Id]);
        Assert.Equal(carrier.Id, neutral.Units.Single(unit => unit.Id == first.Id).Carrier);
        Assert.Throws<InvalidOperationException>(() => UnitTransfer.ToSeat(neutral, carrier.Id, One));
        Assert.Throws<InvalidOperationException>(() => UnitTransfer.ToSeat(neutral, first.Id, One));
    }

    /// <summary>A passenger gets no move from its standing order and the order stays as it was.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the embarked march and defend cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No move, and the stored order is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APassengerGetsNoMoveFromItsOrder()
    {
        (GameMap map, MatchState state, _, MatchUnit passenger, _) = Start(UnitType.Naval, false);
        StandingOrder order = NewUnitOrders.Defend(passenger.Id, passenger.Owner, passenger.Cell, 1);
        MatchState withOrder = state with { StandingOrders = state.StandingOrders.SetItem(passenger.Id, order) };
        GeneratedOrders generated = StandingOrderActions.Generate(map, withOrder, passenger.Owner);
        Assert.DoesNotContain(generated.Orders.Moves, move => move.Unit == passenger.Id);
        Assert.Equal(order, generated.State.StandingOrders[passenger.Id]);
    }

    /// <summary>Dismissing a loaded ship turns all its cargo Neutral, and a passenger cannot be dismissed alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the dismissal cases for carriers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The carrier and then the cargo in text order, and a refusal for the passenger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedShipLeavesWithItsCargoAndAPassengerCannotLeaveAlone()
    {
        (GameMap map, MatchState state, MatchUnit carrier, MatchUnit first, MatchUnit second) = Start(UnitType.Naval, true);
        DismissResult passenger = Dismissal.Dismiss(map, state, One, first.Id);
        Assert.Equal(Dismissal.Aboard, passenger.Refusal);
        DismissResult ship = Dismissal.Dismiss(map, state, One, carrier.Id);
        Assert.Null(ship.Refusal);
        Assert.Equal([carrier.Id, first.Id, second.Id], ship.Units);
        Assert.All(ship.State.Units.Where(unit => ship.Units.Contains(unit.Id)), unit => Assert.Equal(Owner.Neutral, unit.Owner));
    }

    /// <summary>A Neutral unit that is aboard, or holds cargo, is not offered for a rehire when the full state is checked.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the embarked and loaded cases of the candidates test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the free unit is a candidate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LoadedNeutralUnitsAreNotRehireCandidates()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        HexCell hex = MercenaryFixture.OpenHex(map, opening);
        SideCode side = opening.Seats[0].Code;
        MatchUnit free = MercenaryFixture.Unit(opening, Owner.Neutral, side, UnitType.Infantry, hex, 70);
        MatchUnit ship = MercenaryFixture.Unit(opening, Owner.Neutral, side, UnitType.Naval, hex, 71);
        MatchUnit aboard = MercenaryFixture.Unit(opening, Owner.Neutral, side, UnitType.Infantry, hex, 72) with { Carrier = ship.Id };
        MatchState state = MercenaryFixture.WithCredits(opening, One, 1000) with { Units = [.. opening.Units, free, ship, aboard] };
        HexHire hire = HireRules.Evaluate(map, state, One, hex, null)!;
        Assert.Equal([free.Id], hire.Rehires.Select(candidate => candidate.Unit));
    }

    /// <summary>A rehire of a Neutral unit that is secretly aboard a ship is accepted, and refunded in full when the turn ends.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot see who is aboard, so a refusal would tell it more than its view does.</para>
    /// <para>When to use: After a change to how hires are placed or filled.</para>
    /// <para>Expected outcome: No refusal, the fee reserved, and then the fee back with the unit still Neutral and aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARehireOfAHiddenPassengerIsAcceptedAndRefunded()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        HexCell hex = MercenaryFixture.OpenHex(map, opening);
        MatchUnit ship = MercenaryFixture.Unit(opening, Owner.Neutral, opening.Seats[0].Code, UnitType.Naval, hex, 71);
        MatchUnit aboard = MercenaryFixture.Unit(opening, Owner.Neutral, opening.Seats[0].Code, UnitType.Infantry, hex, 72) with { Carrier = ship.Id };
        MatchState state = MercenaryFixture.WithCredits(opening, One, 1000) with { Units = [.. opening.Units, ship, aboard] };

        HireResult placed = HireOrders.Place(map, state, One, new HireRequest(HireKind.Rehire, hex, UnitType.Infantry, 1, aboard.Id));
        HireOutcome filled = HireFilling.Fill(map, placed.State, new SeededRandomSources());

        Assert.Null(placed.Refusal);
        Assert.True(placed.State.Seats[0].Credits < 1000);
        Assert.Equal(1000, filled.State.Seats[0].Credits);
        Assert.Equal((Owner.Neutral, ship.Id), (filled.State.Units.Single(unit => unit.Id == aboard.Id).Owner, filled.State.Units.Single(unit => unit.Id == aboard.Id).Carrier!.Value));
    }
}
