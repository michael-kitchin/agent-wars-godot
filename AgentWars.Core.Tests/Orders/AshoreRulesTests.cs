using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks the one rule that differs by kind of seat.</summary>
/// <remarks>
/// <para>Purpose: Guards <see cref="AshoreRules"/>, which says whether a move takes a unit off its carrier and unloads an AI plan's units.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every human seat keeps its units aboard, an AI seat's moves take them off, and Neutral follows the AI rule.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AshoreRulesTests
{
    /// <summary>No human seat's move unloads, whatever the number of human seats.</summary>
    /// <remarks>
    /// <para>Purpose: Two human seats and an AI seat in one match must all follow the rule of their own kind.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for both human seats, true for the AI seat and for Neutral, which no one orders.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoHumanSeatsMoveUnloads()
    {
        (_, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        Assert.False(AshoreRules.MoveUnloads(state, Owner.Of(state.Seats[0].Id)));
        Assert.False(AshoreRules.MoveUnloads(state, Owner.Of(state.Seats[1].Id)));
        Assert.True(AshoreRules.MoveUnloads(state, Owner.Of(state.Seats[2].Id)));
        Assert.True(AshoreRules.MoveUnloads(state, Owner.Neutral));
    }

    /// <summary>An AI plan takes off only its own units that have a move on the map, and drops its moves to the unit's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference unloads when it reads the order, and drops a move to the hex where the unit already is.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The AI seat's two passengers with a move leave the ship, the passenger with a move off the map and the human's passenger stay aboard, and the standing orders are untouched.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAiPlanUnloadsItsOwnMovingUnitsAndDropsMovesToTheOwnHex()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast), (2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast), (2, UnitType.Infantry, 2, CargoBoard.Coast), (2, UnitType.Infantry, 3, CargoBoard.Coast)]);
        UnitId humanShip = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId humanInfantry = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        UnitId aiShip = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId[] aboard = [.. Enumerable.Range(1, 3).Select(number => CargoBoard.Id(state, 2, UnitType.Infantry, number))];
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == humanInfantry ? unit with { Carrier = humanShip } : aboard.Contains(unit.Id) ? unit with { Carrier = aiShip } : unit)] };
        var ai = new SeatId(2);
        var orders = new OrderSet { Moves = [new UnitMove(aboard[0], CargoBoard.Inland), new UnitMove(aboard[1], CargoBoard.Coast), new UnitMove(aboard[2], default), new UnitMove(humanInfantry, CargoBoard.Inland)] };

        (MatchState unloaded, OrderSet kept) = AshoreRules.UnloadForMoves(map, state, ai, orders);

        Assert.Equal([aboard[0], aboard[1]], unloaded.Units.Where(unit => aboard.Contains(unit.Id) && unit.Carrier is null).Select(unit => unit.Id));
        Assert.Equal(humanShip, unloaded.Units.First(unit => unit.Id == humanInfantry).Carrier);
        Assert.Equal([new UnitMove(aboard[0], CargoBoard.Inland), new UnitMove(aboard[2], default), new UnitMove(humanInfantry, CargoBoard.Inland)], kept.Moves);
        Assert.Equal(state.StandingOrders, unloaded.StandingOrders);
    }

    /// <summary>A human seat gets its state and orders back as they were.</summary>
    /// <remarks>
    /// <para>Purpose: The move of a human's unit aboard is refused later, and a move to its own hex is a hold.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same state and the same moves.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHumanPlanIsNotChanged()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast)]);
        UnitId infantry = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == infantry ? unit with { Carrier = CargoBoard.Id(state, 1, UnitType.Naval, 1) } : unit)] };
        var orders = new OrderSet { Moves = [new UnitMove(infantry, CargoBoard.Coast), new UnitMove(infantry, CargoBoard.Inland)] };

        (MatchState unloaded, OrderSet kept) = AshoreRules.UnloadForMoves(map, state, new SeatId(1), orders);

        Assert.Same(state, unloaded);
        Assert.Same(orders, kept);
    }

    /// <summary>A move that the move check refuses leaves the unit aboard, and the plan check then agrees with the unloading.</summary>
    /// <remarks>
    /// <para>Purpose: A unit leaves its carrier only when its move is allowed. The reference took it off first, so a refused move left it in the water beside its ship.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The passenger with a move onto water stays aboard and its move stays in the orders, the passenger with a legal move leaves, and every unit that left has a move that the plan check keeps.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARefusedMoveLeavesTheUnitAboard()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast), (2, UnitType.Infantry, 2, CargoBoard.Coast)]);
        UnitId ship = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId[] aboard = [CargoBoard.Id(state, 2, UnitType.Infantry, 1), CargoBoard.Id(state, 2, UnitType.Infantry, 2)];
        state = state with { Units = [.. state.Units.Select(unit => aboard.Contains(unit.Id) ? unit with { Carrier = ship } : unit)] };
        var ai = new SeatId(2);
        var orders = new OrderSet { Moves = [new UnitMove(aboard[0], CargoBoard.OpenWater), new UnitMove(aboard[1], CargoBoard.Inland)] };

        (MatchState unloaded, OrderSet kept) = AshoreRules.UnloadForMoves(map, state, ai, orders);

        Assert.Equal(ship, unloaded.Units.First(unit => unit.Id == aboard[0]).Carrier);
        Assert.Null(unloaded.Units.First(unit => unit.Id == aboard[1]).Carrier);
        Assert.Equal(orders.Moves, kept.Moves);
        KeptOrders legal = OrderRules.KeepLegal(map, unloaded, ai, kept);
        Assert.Equal([new UnitMove(aboard[1], CargoBoard.Inland)], legal.Orders.Moves);
        Assert.Equal(aboard.Where(id => unloaded.Units.First(unit => unit.Id == id).Carrier is null), legal.Orders.Moves.Select(move => move.Unit));
    }

    /// <summary>A move to the unit's own hex unloads it only where unloading is legal.</summary>
    /// <remarks>
    /// <para>Purpose: In open water no unit may go ashore, and on a coast it may. The move to its own hex is taken out of the orders either way.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit on a coast leaves its ship, the unit in open water stays aboard, and neither move stays in the orders.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMoveToTheOwnHexUnloadsOnlyWhereUnloadingIsLegal()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast), (2, UnitType.Naval, 2, CargoBoard.OpenWater), (2, UnitType.Infantry, 2, CargoBoard.OpenWater)]);
        UnitId onCoast = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        UnitId atSea = CargoBoard.Id(state, 2, UnitType.Infantry, 2);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == onCoast ? unit with { Carrier = CargoBoard.Id(state, 2, UnitType.Naval, 1) } : unit.Id == atSea ? unit with { Carrier = CargoBoard.Id(state, 2, UnitType.Naval, 2) } : unit)] };
        var orders = new OrderSet { Moves = [new UnitMove(onCoast, CargoBoard.Coast), new UnitMove(atSea, CargoBoard.OpenWater)] };

        (MatchState unloaded, OrderSet kept) = AshoreRules.UnloadForMoves(map, state, new SeatId(2), orders);

        Assert.Null(unloaded.Units.First(unit => unit.Id == onCoast).Carrier);
        Assert.NotNull(unloaded.Units.First(unit => unit.Id == atSea).Carrier);
        Assert.Empty(kept.Moves);
    }

    /// <summary>With several moves for one unit, the first legal one counts.</summary>
    /// <remarks>
    /// <para>Purpose: The plan check keeps the first legal move of a unit and drops the repeats, so the unloading must follow the same order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A refused move before a legal one still unloads the unit, and the plan check keeps the legal one.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFirstLegalMoveOfAUnitCounts()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast)]);
        UnitId infantry = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == infantry ? unit with { Carrier = CargoBoard.Id(state, 2, UnitType.Naval, 1) } : unit)] };
        var orders = new OrderSet { Moves = [new UnitMove(infantry, CargoBoard.OpenWater), new UnitMove(infantry, CargoBoard.Inland)] };

        (MatchState unloaded, OrderSet kept) = AshoreRules.UnloadForMoves(map, state, new SeatId(2), orders);

        Assert.Null(unloaded.Units.First(unit => unit.Id == infantry).Carrier);
        Assert.Equal([new UnitMove(infantry, CargoBoard.Inland)], OrderRules.KeepLegal(map, unloaded, new SeatId(2), kept).Orders.Moves);
    }
}
