using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks whole order sets: repeated units, pairs of actions and dropped rows.</summary>
/// <remarks>
/// <para>Purpose: Guards the texts and the order of the problems that <see cref="OrderRules"/> finds, and which rows it keeps.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's texts, and the one new text for a ferry and a drop.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderRulesTests
{
    /// <summary>A repeated move names the unit.</summary>
    /// <remarks>
    /// <para>Purpose: The case that used to test the move rules directly.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for two units and the text for a repeated one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADuplicateMoveNamesTheUnit()
    {
        var side = new SideCode(SeatKind.Human, 1);
        HexCell cell = HexCell.Parse("83391afffffffff");
        UnitId a = new(side, UnitType.Infantry, 2);
        UnitId b = new(side, UnitType.Infantry, 3);

        Assert.Null(OrderRules.DuplicateMoveProblem([new UnitMove(a, cell), new UnitMove(b, cell)]));
        Assert.Equal("Duplicate order for 2nd Infantry", OrderRules.DuplicateMoveProblem([new UnitMove(a, cell), new UnitMove(b, cell), new UnitMove(a, cell)]));
    }

    /// <summary>A unit repeated in any list is named in that list's text.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the six duplicate texts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One text for each list, and only the missile text ends with a period.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedUnitIsNamedInEachList()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        UnitId id = fixture.Air.Id;
        HexCell cell = fixture.Base;
        string label = UnitLabels.Of(id);
        Assert.Equal($"Duplicate ranged order for {label}", Problem(fixture, new OrderSet { RangedAttacks = [new RangedAttack(id, cell), new RangedAttack(id, cell)] }));
        Assert.Equal($"Duplicate strike order for {label}", Problem(fixture, new OrderSet { AirStrikes = [new AirStrike(id, cell, StrikeTarget.Units), new AirStrike(id, cell, StrikeTarget.Urban)] }));
        Assert.Equal($"Duplicate ferry order for {label}", Problem(fixture, new OrderSet { Ferries = [new FerryOrder(id, cell), new FerryOrder(id, cell)] }));
        Assert.Equal($"Duplicate air drop order for {label}", Problem(fixture, new OrderSet { AirDrops = [new AirDropOrder(id, cell), new AirDropOrder(id, cell)] }));
        Assert.Equal($"Duplicate missile launch for {label}.", Problem(fixture, new OrderSet { MissileLaunches = [new MissileLaunch(id, cell), new MissileLaunch(id, cell)] }));
    }

    /// <summary>Strike, ferry and drop cannot be paired for one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the three pair texts, which come before the check of any row.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ActionsOfOneAirUnitDoNotPair()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        UnitId id = fixture.Air.Id;
        HexCell cell = fixture.Land(true);
        string label = UnitLabels.Of(id);
        var strike = new AirStrike(id, cell, StrikeTarget.Units);
        var ferry = new FerryOrder(id, cell);
        var drop = new AirDropOrder(id, cell);
        Assert.Equal($"Air unit {label} cannot strike and ferry in the same turn", Problem(fixture, new OrderSet { AirStrikes = [strike], Ferries = [ferry] }));
        Assert.Equal($"Air unit {label} cannot strike and drop in the same turn", Problem(fixture, new OrderSet { AirStrikes = [strike], AirDrops = [drop] }));
        Assert.Equal($"Air unit {label} cannot ferry and drop in the same turn", Problem(fixture, new OrderSet { Ferries = [ferry], AirDrops = [drop] }));
    }

    /// <summary>A move and a ranged attack of one unit are both legal, and the empty set has no problem.</summary>
    /// <remarks>
    /// <para>Purpose: A unit may move and fire in one turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMoveAndAFireOfOneUnitStandTogether()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = fixture.Map.Hexes.Keys.First(cell => cell != fixture.Base && HexRange.IsWithin(fixture.Base, cell, 1));
        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);
        OrderFixture enemy = withArmor.WithEnemy(near);
        Assert.Null(Problem(enemy, OrderSet.Empty));
        Assert.Null(Problem(enemy, new OrderSet { RangedAttacks = [new RangedAttack(armor.Id, near)] }));
    }

    /// <summary>A row that fails its own check is dropped first, so an illegal strike keeps the legal ferry.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the order of the dropping in <see cref="OrderRules.KeepLegal"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ferry stays, the strike goes with its own problem, and a legal strike beats a drop and a ferry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DroppedRowsFollowTheirOwnCheckFirst()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        UnitId id = fixture.Air.Id;
        HexCell near = fixture.Land(true);
        HexCell far = fixture.Land(false);
        HexCell airport = fixture.Map.Hexes.Keys.First(cell => cell != fixture.Base && HexLines.Distance(fixture.Base, cell) is 2);
        MatchState withAirport = fixture.State with
        {
            Control = fixture.State.Control.SetItem(airport, Owner.Of(OrderFixture.One)),
            Infrastructure = fixture.State.Infrastructure.SetItem(airport, new HexInfrastructure(0, 1, 0)),
        };
        var illegal = new AirStrike(id, far, StrikeTarget.Units);
        var ferry = new FerryOrder(id, airport);
        KeptOrders kept = OrderRules.KeepLegal(fixture.Map, withAirport, OrderFixture.One, new OrderSet { AirStrikes = [illegal], Ferries = [ferry] });
        Assert.Equal([ferry], kept.Orders.Ferries);
        Assert.Empty(kept.Orders.AirStrikes);
        Assert.Equal(["Target out of range (air range 3)"], kept.Problems);

        OrderFixture enemy = fixture.WithEnemy(near);
        MatchState both = enemy.State with { Control = withAirport.Control, Infrastructure = withAirport.Infrastructure };
        var strike = new AirStrike(id, near, StrikeTarget.Units);
        KeptOrders legal = OrderRules.KeepLegal(fixture.Map, both, OrderFixture.One, new OrderSet { AirStrikes = [strike, strike], Ferries = [ferry] });
        Assert.Equal([strike], legal.Orders.AirStrikes);
        Assert.Empty(legal.Orders.Ferries);
        Assert.Equal([$"Duplicate strike order for {UnitLabels.Of(id)}", $"Air unit {UnitLabels.Of(id)} cannot strike and ferry in the same turn"], legal.Problems);
    }

    /// <summary>A unit that does not exist and a unit of another seat get the same text in every kind of order.</summary>
    /// <remarks>
    /// <para>Purpose: A seat learns nothing about foreign units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The not-found text for each kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForeignUnitsAreNotFoundInEveryKindOfOrder()
    {
        OrderFixture fixture = OrderFixture.Start(false).WithEnemy(OrderFixture.Start(false).Land(true), UnitType.Air);
        UnitId foreign = fixture.State.Units[^1].Id;
        string expected = $"Unit not found: {UnitLabels.Of(foreign)}";
        HexCell cell = fixture.Base;
        Assert.Equal(expected, Problem(fixture, new OrderSet { Moves = [new UnitMove(foreign, cell)] }));
        Assert.Equal(expected, Problem(fixture, new OrderSet { RangedAttacks = [new RangedAttack(foreign, cell)] }));
        Assert.Equal(expected, Problem(fixture, new OrderSet { AirStrikes = [new AirStrike(foreign, cell, StrikeTarget.Units)] }));
        Assert.Equal(expected, Problem(fixture, new OrderSet { Ferries = [new FerryOrder(foreign, cell)] }));
        Assert.Equal(expected, Problem(fixture, new OrderSet { AirDrops = [new AirDropOrder(foreign, cell)] }));
        Assert.Equal(expected, Problem(fixture, new OrderSet { MissileLaunches = [new MissileLaunch(foreign, cell)] }));
    }

    /// <summary>A set that came from outside with default arrays reads as empty.</summary>
    /// <remarks>
    /// <para>Purpose: Guards <see cref="OrderSet.Normalized"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Six empty lists that can be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefaultArrayIsNormalizedToEmpty()
    {
        OrderSet raw = new() { Boardings = default, Moves = default, RangedAttacks = default, AirStrikes = default, Ferries = default, AirDrops = default, MissileLaunches = default };
        OrderSet set = raw.Normalized();
        Assert.False(set.Boardings.IsDefault || set.Moves.IsDefault || set.RangedAttacks.IsDefault || set.AirStrikes.IsDefault || set.Ferries.IsDefault || set.AirDrops.IsDefault || set.MissileLaunches.IsDefault);
    }

    /// <summary>Finds the problem of a set for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The first problem or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The match.</param>
    /// <param name="set">The set.</param>
    /// <summary>A human set with a bad boarding is refused with its reason, and a repeated unit is named.</summary>
    /// <remarks>
    /// <para>Purpose: A human's Ready is refused as a whole, and rows are checked in order, each on the state after the rows before it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reason of the first bad row, the duplicate text, and no problem for a set whose second row is legal only because the first made room.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHumanSetWithABadBoardingIsRefusedWithItsReason()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Naval, 2, CargoBoard.Coast), (1, UnitType.Armor, 1, CargoBoard.Coast), .. Enumerable.Range(1, 4).Select(number => (1, UnitType.Infantry, number, CargoBoard.Coast)), (1, UnitType.Infantry, 5, CargoBoard.Inland)]);
        UnitId ship = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId other = CargoBoard.Id(state, 1, UnitType.Naval, 2);
        UnitId armor = CargoBoard.Id(state, 1, UnitType.Armor, 1);
        UnitId[] infantry = [.. Enumerable.Range(1, 5).Select(number => CargoBoard.Id(state, 1, UnitType.Infantry, number))];
        MatchState full = state with { Units = [.. state.Units.Select(unit => unit.Type == UnitType.Infantry && unit.Id != infantry[4] && unit.Id != infantry[3] ? unit with { Carrier = ship } : unit)] };
        full = full with { Units = [.. full.Units.Select(unit => unit.Id == infantry[3] ? unit with { Carrier = ship } : unit)] };
        var human = new SeatId(1);

        Assert.Equal(BoardingRules.OtherHex, OrderRules.FindProblem(map, state, human, new OrderSet { Boardings = [new BoardingOrder(infantry[4], ship)] }));
        Assert.Equal($"Duplicate boarding order for {UnitLabels.Of(infantry[0])}", OrderRules.FindProblem(map, state, human, new OrderSet { Boardings = [new BoardingOrder(infantry[0], ship), new BoardingOrder(infantry[0], other)] }));
        Assert.Null(OrderRules.FindProblem(map, full, human, new OrderSet { Boardings = [new BoardingOrder(infantry[0], other), new BoardingOrder(infantry[1], other), new BoardingOrder(armor, ship)] }));
        Assert.Equal(CargoSlots.FullReason(UnitType.Naval), OrderRules.FindProblem(map, full, human, new OrderSet { Boardings = [new BoardingOrder(armor, ship)] }));
    }

    /// <summary>An AI plan loses only its bad boarding rows, and a dropped duplicate leaves no trace.</summary>
    /// <remarks>
    /// <para>Purpose: The host drops bad rows of an AI plan one by one, each row on the state after the kept rows before it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The legal rows stay in the order sent, and a duplicate that is dropped does not move its unit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAiPlanLosesOnlyItsBadBoardingRows()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Naval, 2, CargoBoard.Coast), (2, UnitType.Armor, 1, CargoBoard.Coast), .. Enumerable.Range(1, 3).Select(number => (2, UnitType.Infantry, number, CargoBoard.Coast)), (2, UnitType.Infantry, 4, CargoBoard.Inland)]);
        UnitId ship = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId other = CargoBoard.Id(state, 2, UnitType.Naval, 2);
        UnitId armor = CargoBoard.Id(state, 2, UnitType.Armor, 1);
        UnitId[] infantry = [.. Enumerable.Range(1, 4).Select(number => CargoBoard.Id(state, 2, UnitType.Infantry, number))];
        var ai = new SeatId(2);

        KeptOrders kept = OrderRules.KeepLegal(map, state, ai, new OrderSet { Boardings = [new BoardingOrder(infantry[3], ship), new BoardingOrder(infantry[0], ship), new BoardingOrder(infantry[0], other), new BoardingOrder(armor, ship)] });
        Assert.Equal([new BoardingOrder(infantry[0], ship), new BoardingOrder(armor, ship)], kept.Orders.Boardings);
        Assert.Equal([BoardingRules.OtherHex, $"Duplicate boarding order for {UnitLabels.Of(infantry[0])}"], kept.Problems);

        KeptOrders room = OrderRules.KeepLegal(map, state, ai, new OrderSet { Boardings = [new BoardingOrder(infantry[0], ship), new BoardingOrder(infantry[1], ship), new BoardingOrder(infantry[2], ship), new BoardingOrder(infantry[0], other), new BoardingOrder(armor, ship)] });
        Assert.Equal(3, room.Orders.Boardings.Length);
        Assert.Equal([$"Duplicate boarding order for {UnitLabels.Of(infantry[0])}", CargoSlots.FullReason(UnitType.Naval)], room.Problems);
    }

    private static string? Problem(OrderFixture fixture, OrderSet set) => OrderRules.FindProblem(fixture.Map, fixture.State, OrderFixture.One, set);

    /// <summary>A boarding and a move for one unit contradict each other for a human seat and not for an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A human's unit that boards stays aboard, while an AI's unit boards and then leaves with its move, as in the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The human's set is refused with the embarked text, also for a move to its own hex, and its plan keeps only the boarding. A bad boarding leaves the move. The AI's plan keeps both.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ABoardingAndAMoveForOneUnitAreHandledByKindOfSeat()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast), (1, UnitType.Infantry, 2, CargoBoard.Inland), (2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast)]);
        UnitId humanShip = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId humanInfantry = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        UnitId farInfantry = CargoBoard.Id(state, 1, UnitType.Infantry, 2);
        UnitId aiShip = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId aiInfantry = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        var human = new OrderSet { Boardings = [new BoardingOrder(humanInfantry, humanShip)], Moves = [new UnitMove(humanInfantry, CargoBoard.Inland)] };
        var inPlace = new OrderSet { Boardings = [new BoardingOrder(humanInfantry, humanShip)], Moves = [new UnitMove(humanInfantry, CargoBoard.Coast)] };
        var badBoarding = new OrderSet { Boardings = [new BoardingOrder(farInfantry, humanShip)], Moves = [new UnitMove(farInfantry, CargoBoard.Coast)] };
        var ai = new OrderSet { Boardings = [new BoardingOrder(aiInfantry, aiShip)], Moves = [new UnitMove(aiInfantry, CargoBoard.Inland)] };

        Assert.Equal(MoveRules.Embarked, OrderRules.FindProblem(map, state, new SeatId(1), human));
        Assert.Equal(MoveRules.Embarked, OrderRules.FindProblem(map, state, new SeatId(1), inPlace));
        Assert.Null(OrderRules.FindProblem(map, state, new SeatId(2), ai));
        KeptOrders keptHuman = OrderRules.KeepLegal(map, state, new SeatId(1), human);
        Assert.Equal([new BoardingOrder(humanInfantry, humanShip)], keptHuman.Orders.Boardings);
        Assert.Empty(keptHuman.Orders.Moves);
        Assert.Equal([MoveRules.Embarked], keptHuman.Problems);
        KeptOrders keptBad = OrderRules.KeepLegal(map, state, new SeatId(1), badBoarding);
        Assert.Empty(keptBad.Orders.Boardings);
        Assert.Equal([new UnitMove(farInfantry, CargoBoard.Coast)], keptBad.Orders.Moves);
        KeptOrders keptAi = OrderRules.KeepLegal(map, state, new SeatId(2), ai);
        Assert.Equal((1, 1, 0), (keptAi.Orders.Boardings.Length, keptAi.Orders.Moves.Length, keptAi.Problems.Length));
    }
}
