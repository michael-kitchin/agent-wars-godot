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
}
