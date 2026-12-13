using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Checks how the orders of the seats are merged and then resolved.</summary>
/// <remarks>
/// <para>Purpose: Covers the order of rows, the rows of units a seat does not own, and the precedence among strikes, drops and ferries.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The merge does not depend on the order in which rows or seats arrive.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderMergeTests
{
    /// <summary>The order of the rows and of the seats in the dictionary changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Explicit rows are put in text order of their units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal merged rows from both arrangements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheArrivalOrderOfRowsAndSeatsChangesNothing()
    {
        var scene = new CombatScene(2);
        MatchUnit first = scene.Place(1, UnitType.Infantry, scene.Land(3));
        MatchUnit second = scene.Place(1, UnitType.Infantry, scene.Land(3));
        MatchUnit other = scene.Place(2, UnitType.Infantry, scene.Land(4));
        SeatId one = scene.State.Seats[0].Id;
        SeatId two = scene.State.Seats[1].Id;
        var forward = new Dictionary<SeatId, OrderSet>
        {
            [one] = new OrderSet { RangedAttacks = [new RangedAttack(first.Id, scene.Land(4)), new RangedAttack(second.Id, scene.Land(4))] },
            [two] = new OrderSet { RangedAttacks = [new RangedAttack(other.Id, scene.Land(3))] },
        };
        var backward = new Dictionary<SeatId, OrderSet>
        {
            [two] = new OrderSet { RangedAttacks = [new RangedAttack(other.Id, scene.Land(3))] },
            [one] = new OrderSet { RangedAttacks = [new RangedAttack(second.Id, scene.Land(4)), new RangedAttack(first.Id, scene.Land(4))] },
        };
        var left = OrderMerge.Merge(scene.Map, scene.State, forward);
        var right = OrderMerge.Merge(scene.Map, scene.State, backward);
        Assert.Equal(left.Orders.Select(row => (row.Owner, Rows: row.Orders.RangedAttacks.ToArray())), right.Orders.Select(row => (row.Owner, Rows: row.Orders.RangedAttacks.ToArray())));
    }

    /// <summary>A row for a unit of another seat is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot order the units of another.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The set of the seat holds no row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowForAnotherSeatsUnitIsDropped()
    {
        var scene = new CombatScene(2);
        MatchUnit other = scene.Place(2, UnitType.Infantry, scene.Land(4));
        var orders = new Dictionary<SeatId, OrderSet> { [scene.State.Seats[0].Id] = new OrderSet { RangedAttacks = [new RangedAttack(other.Id, scene.Land(3))] } };
        var merged = OrderMerge.Merge(scene.Map, scene.State, orders);
        Assert.All(merged.Orders, row => Assert.Empty(row.Orders.RangedAttacks));
    }

    /// <summary>A strike beats a drop and a drop beats a ferry for the same unit.</summary>
    /// <remarks>
    /// <para>Purpose: A unit does one of these a turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the strongest row remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikeBeatsADropAndADropBeatsAFerry()
    {
        var scene = new CombatScene(2);
        MatchUnit striker = scene.Place(1, UnitType.Air, scene.Land(3));
        MatchUnit dropper = scene.Place(1, UnitType.Air, scene.Land(3));
        MatchUnit ferrier = scene.Place(1, UnitType.Air, scene.Land(3));
        var set = new OrderSet
        {
            AirStrikes = [new AirStrike(striker.Id, scene.Land(4), StrikeTarget.Units)],
            AirDrops = [new AirDropOrder(striker.Id, scene.Land(4)), new AirDropOrder(dropper.Id, scene.Land(4))],
            Ferries = [new FerryOrder(dropper.Id, scene.Land(5)), new FerryOrder(ferrier.Id, scene.Land(5))],
        };
        var merged = OrderMerge.Merge(scene.Map, scene.State, new Dictionary<SeatId, OrderSet> { [scene.State.Seats[0].Id] = set });
        OrderSet own = merged.Orders.First(row => row.Owner == scene.OwnerOf(1)).Orders;
        Assert.Equal([striker.Id], own.AirStrikes.Select(row => row.Unit));
        Assert.Equal([dropper.Id], own.AirDrops.Select(row => row.Unit));
        Assert.Equal([ferrier.Id], own.Ferries.Select(row => row.Unit));
    }

    /// <summary>Boarding rows keep the order sent, and another owner's unit is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: The last free slot goes to the first row, so the rows are not sorted. A repeated unit keeps its last row, and a row for another seat's unit is dropped.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The merged rows are in the order sent, with the last row of each unit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void BoardingRowsKeepTheOrderSentAndDropForeignUnits()
    {
        var scene = new CombatScene(2);
        MatchUnit ship = scene.Place(1, UnitType.Naval, scene.Land(3));
        MatchUnit other = scene.Place(1, UnitType.Naval, scene.Land(3));
        MatchUnit late = scene.Place(1, UnitType.Infantry, scene.Land(3));
        MatchUnit early = scene.Place(1, UnitType.Infantry, scene.Land(3));
        MatchUnit foreign = scene.Place(2, UnitType.Infantry, scene.Land(3));
        var set = new OrderSet
        {
            Boardings = [new BoardingOrder(late.Id, ship.Id), new BoardingOrder(foreign.Id, ship.Id), new BoardingOrder(early.Id, ship.Id), new BoardingOrder(late.Id, other.Id)],
        };

        var merged = OrderMerge.Merge(scene.Map, scene.State, new Dictionary<SeatId, OrderSet> { [scene.State.Seats[0].Id] = set });

        Assert.Equal([new BoardingOrder(early.Id, ship.Id), new BoardingOrder(late.Id, other.Id)], merged.Orders.First(row => row.Owner == scene.OwnerOf(1)).Orders.Boardings);
        Assert.All(merged.Orders.Where(row => row.Owner != scene.OwnerOf(1)), row => Assert.Empty(row.Orders.Boardings));
    }

    /// <summary>Four human seats fight a whole turn.</summary>
    /// <remarks>
    /// <para>Purpose: Melee between four sides in one hex goes through the public entry without a seat being special.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The turn resolves, a report for each seat comes back, and some unit is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FourSeatsFightAWholeTurn()
    {
        var scene = new CombatScene(4);
        for (int seat = 1; seat <= 4; seat++)
        {
            scene.Place(seat, UnitType.Infantry, scene.Land(3));
            scene.Place(seat, UnitType.Infantry, scene.Land(3));
        }

        int before = scene.State.Units.Length;
        TurnResult result = StrategicTurn.Resolve(scene.State, scene.Map, new Dictionary<SeatId, OrderSet>(), new SeededRandomSources());
        Assert.Equal(4, result.Reports.Length);
        Assert.True(result.State.Units.Count(unit => unit.FormedTurn <= scene.State.TurnNumber) < before);
    }
}
