using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the boarding order checks, ported from the reference's embark order and airlift tests.</summary>
/// <remarks>
/// <para>Purpose: Proves capacity, reassignment between carriers, the hex rules, every refusal text and that rows are applied in the order sent.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BoardingRulesTests
{
    /// <summary>The seat that boards.</summary>
    /// <remarks>
    /// <para>Purpose: Names seat 2, an AI seat of the test board.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Seat = new(2);

    /// <summary>Applies the rows as the turn does.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The state after <see cref="BoardingRules.Apply"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="rows">The unit and carrier of each row, by ordinal and type letter.</param>
    private static MatchState Board(MatchState state, params (UnitType Unit, int UnitNumber, UnitType Carrier, int CarrierNumber)[] rows) =>
        BoardingRules.Apply(CargoBoard.Map(), state, Seat, [.. rows.Select(row => new BoardingOrder(CargoBoard.Id(state, 2, row.Unit, row.UnitNumber), CargoBoard.Id(state, 2, row.Carrier, row.CarrierNumber)))]);

    /// <summary>Checks one row.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the refusal cases short.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The result of <see cref="BoardingRules.Check"/> for seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="unit">The unit that boards.</param>
    /// <param name="carrier">The carrier.</param>
    private static string? Check(MatchState state, UnitId unit, UnitId carrier) => BoardingRules.Check(CargoBoard.Map(), state, Seat, new BoardingOrder(unit, carrier));

    /// <summary>Lists what rides on a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Compares cargo as text.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The passengers' IDs in text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="type">The carrier's type.</param>
    /// <param name="number">The carrier's number.</param>
    private static string[] Aboard(MatchState state, UnitType type, int number) =>
        [.. state.Units.Where(unit => unit.Carrier == CargoBoard.Id(state, 2, type, number)).Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal)];

    /// <summary>Capacity and reassignment follow the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Five infantry offered to one ship leave four aboard, armor is refused without two free slots, and a unit moves to another ship and takes armor along.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The cargo lists of the reference's case.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CapacityAndReassignmentFollowTheReference()
    {
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Naval, 2, CargoBoard.Coast), (2, UnitType.Armor, 1, CargoBoard.Coast), .. Enumerable.Range(1, 5).Select(number => (2, UnitType.Infantry, number, CargoBoard.Coast))]);
        (UnitType Unit, int UnitNumber, UnitType Carrier, int CarrierNumber)[] five = [.. Enumerable.Range(1, 5).Select(number => (UnitType.Infantry, number, UnitType.Naval, 1))];

        MatchState loaded = Board(state, five);
        Assert.Equal(["a1-i1", "a1-i2", "a1-i3", "a1-i4"], Aboard(loaded, UnitType.Naval, 1));
        Assert.DoesNotContain("a1-t1", Aboard(Board(loaded, (UnitType.Armor, 1, UnitType.Naval, 1)), UnitType.Naval, 1));
        MatchState moved = Board(Board(loaded, (UnitType.Infantry, 1, UnitType.Naval, 2)), (UnitType.Armor, 1, UnitType.Naval, 2));
        Assert.Equal(["a1-i2", "a1-i3", "a1-i4"], Aboard(moved, UnitType.Naval, 1));
        Assert.Equal(["a1-i1", "a1-t1"], Aboard(moved, UnitType.Naval, 2));
    }

    /// <summary>Two infantry board an air unit and a third infantry or armor does not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the order case of the airlift test, where no port is needed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first two infantry ride.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TwoInfantryBoardAnAirUnitByOrder()
    {
        MatchState state = CargoBoard.State((2, UnitType.Air, 1, CargoBoard.Inland), (2, UnitType.Infantry, 1, CargoBoard.Inland), (2, UnitType.Infantry, 2, CargoBoard.Inland), (2, UnitType.Infantry, 3, CargoBoard.Inland), (2, UnitType.Armor, 1, CargoBoard.Inland));

        MatchState loaded = Board(state, (UnitType.Infantry, 1, UnitType.Air, 1), (UnitType.Infantry, 2, UnitType.Air, 1), (UnitType.Infantry, 3, UnitType.Air, 1), (UnitType.Armor, 1, UnitType.Air, 1));

        Assert.Equal(["a1-i1", "a1-i2"], Aboard(loaded, UnitType.Air, 1));
    }

    /// <summary>The hex decides where a ship loads.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the at-sea, no-port, land seaport and sea access cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts, and a land seaport with sea access loads whoever controls it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheHexDecidesWhereAShipLoads()
    {
        string? On(Hex cell)
        {
            MatchState state = CargoBoard.State((2, UnitType.Naval, 1, cell.Cell), (2, UnitType.Infantry, 1, cell.Cell));
            return Check(state, CargoBoard.Id(state, 2, UnitType.Infantry, 1), CargoBoard.Id(state, 2, UnitType.Naval, 1));
        }

        Assert.Null(On(new Hex(CargoBoard.Coast)));
        Assert.Null(On(new Hex(CargoBoard.LandPort)));
        Assert.Equal(BoardingRules.NeedsPort, On(new Hex(CargoBoard.DryPort)));
        Assert.Equal(BoardingRules.NeedsPort, On(new Hex(CargoBoard.Inland)));
        Assert.Equal(BoardingRules.AtSea, On(new Hex(CargoBoard.OpenWater)));
        Assert.Equal(BoardingRules.AtSea, On(new Hex(CargoBoard.WaterPort)));
    }

    /// <summary>A named hex for the case above.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a local function take a hex without a long signature.</para>
    /// <para>When to use: By <see cref="TheHexDecidesWhereAShipLoads"/>.</para>
    /// <para>Expected outcome: The hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Cell">The hex.</param>
    private readonly record struct Hex(AgentWars.Core.Geometry.HexCell Cell);

    /// <summary>Every refusal has the reference's text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the texts for a unit that cannot board, a carrier that cannot carry, another hex and a full carrier.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The texts word for word.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryRefusalHasItsText()
    {
        MatchState state = CargoBoard.State(
            (2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Naval, 2, CargoBoard.Coast), (2, UnitType.Air, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast),
            (2, UnitType.Infantry, 2, CargoBoard.Inland), (2, UnitType.Armor, 1, CargoBoard.Coast), (2, UnitType.Infantry, 3, CargoBoard.Coast), (2, UnitType.Infantry, 4, CargoBoard.Coast), (2, UnitType.Infantry, 5, CargoBoard.Coast));
        UnitId ship = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId air = CargoBoard.Id(state, 2, UnitType.Air, 1);
        UnitId infantry = CargoBoard.Id(state, 2, UnitType.Infantry, 1);

        Assert.Equal(BoardingRules.OnlyLandUnits, Check(state, ship, CargoBoard.Id(state, 2, UnitType.Naval, 2)));
        Assert.Equal(CargoSlots.CannotCarry, Check(state, infantry, CargoBoard.Id(state, 2, UnitType.Infantry, 3)));
        Assert.Equal(BoardingRules.AirTakesInfantry, Check(state, CargoBoard.Id(state, 2, UnitType.Armor, 1), air));
        Assert.Equal(BoardingRules.OtherHex, Check(state, CargoBoard.Id(state, 2, UnitType.Infantry, 2), ship));
        MatchState full = Board(state, (UnitType.Infantry, 1, UnitType.Naval, 1), (UnitType.Infantry, 3, UnitType.Naval, 1), (UnitType.Infantry, 4, UnitType.Naval, 1), (UnitType.Armor, 1, UnitType.Naval, 2));
        full = Board(full, (UnitType.Infantry, 5, UnitType.Air, 1), (UnitType.Armor, 1, UnitType.Naval, 1));
        Assert.Equal(CargoSlots.FullReason(UnitType.Naval), Check(full, CargoBoard.Id(full, 2, UnitType.Armor, 1), ship));
        Assert.Null(Check(full, infantry, ship));
    }

    /// <summary>A missing unit and an enemy's unit get one text, also for the carrier.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal must not tell a seat whether a hidden unit exists.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal texts.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMissingAndAnEnemyUnitGetOneText()
    {
        MatchState state = CargoBoard.State((2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast), (1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast));
        UnitId ship = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId infantry = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        UnitId enemyInfantry = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        UnitId enemyShip = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        MatchState without = state with { Units = [.. state.Units.Where(unit => unit.Id != enemyInfantry && unit.Id != enemyShip)] };

        string? unit = Check(state, enemyInfantry, ship);
        Assert.NotNull(unit);
        Assert.Equal(unit, Check(without, enemyInfantry, ship));
        string? carrier = Check(state, infantry, enemyShip);
        Assert.NotNull(carrier);
        Assert.Equal(carrier, Check(without, infantry, enemyShip));
    }

    /// <summary>A row for the carrier that the unit is already on is legal and changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the idempotent row, also on a full carrier.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No refusal and the same cargo.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARowForThePresentCarrierChangesNothing()
    {
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), .. Enumerable.Range(1, 4).Select(number => (2, UnitType.Infantry, number, CargoBoard.Coast))]);
        MatchState full = Board(state, [.. Enumerable.Range(1, 4).Select(number => (UnitType.Infantry, number, UnitType.Naval, 1))]);

        Assert.Null(Check(full, CargoBoard.Id(full, 2, UnitType.Infantry, 2), CargoBoard.Id(full, 2, UnitType.Naval, 1)));
        Assert.Equal(Aboard(full, UnitType.Naval, 1), Aboard(Board(full, (UnitType.Infantry, 2, UnitType.Naval, 1)), UnitType.Naval, 1));
    }

    /// <summary>The last free slot goes to the first row sent.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that rows are applied in the order given, and that a row may free a slot for a later one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first row wins the slot, and a row that moves a unit away makes room for the next.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheLastFreeSlotGoesToTheFirstRowSent()
    {
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Naval, 2, CargoBoard.Coast), (2, UnitType.Armor, 1, CargoBoard.Coast), .. Enumerable.Range(1, 3).Select(number => (2, UnitType.Infantry, number, CargoBoard.Coast))]);
        MatchState three = Board(state, (UnitType.Infantry, 1, UnitType.Naval, 1), (UnitType.Infantry, 2, UnitType.Naval, 1), (UnitType.Infantry, 3, UnitType.Naval, 1));

        MatchState first = Board(three, (UnitType.Armor, 1, UnitType.Naval, 2), (UnitType.Armor, 1, UnitType.Naval, 1));
        Assert.Equal(["a1-t1"], Aboard(first, UnitType.Naval, 2));
        MatchState room = Board(three, (UnitType.Infantry, 1, UnitType.Naval, 2), (UnitType.Infantry, 2, UnitType.Naval, 2), (UnitType.Armor, 1, UnitType.Naval, 1));
        Assert.Equal(["a1-i3", "a1-t1"], Aboard(room, UnitType.Naval, 1));
    }
}
