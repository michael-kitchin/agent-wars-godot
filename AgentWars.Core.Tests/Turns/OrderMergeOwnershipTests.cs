using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests that merged orders keep only the units that the seat still owns.</summary>
/// <remarks>
/// <para>Purpose: A battle can destroy a unit after its side planned. The reference keeps the rows of owned units at Ready, and a boarding row also needs its ship owned. Every kind of order must follow.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No merged row names a unit of another owner, and no boarding names a carrier of another owner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderMergeOwnershipTests
{
    /// <summary>Rows for a unit that the seat does not own are dropped in all seven kinds, and a boarding needs its carrier owned too.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the filter by ownership against the reference's keepOrdersForOwnedUnits.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The merged set of seat 1 holds no row of the other seat's unit and no boarding on the other seat's carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsOfAUnitThatTheSeatDoesNotOwnAreDroppedInEveryKind()
    {
        (GameMap map, MatchState state) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = state.Seats[0].Id;
        UnitId own = state.Units.First(unit => unit.Owner == Owner.Of(seat)).Id;
        UnitId foreign = state.Units.First(unit => unit.Owner == Owner.Of(state.Seats[1].Id)).Id;
        HexCell cell = state.Units.First(unit => unit.Id == own).Cell;
        var sent = new OrderSet
        {
            Boardings = [new BoardingOrder(own, foreign), new BoardingOrder(foreign, own)],
            Moves = [new UnitMove(foreign, cell)],
            RangedAttacks = [new RangedAttack(foreign, cell)],
            AirStrikes = [new AirStrike(foreign, cell, StrikeTarget.Units)],
            Ferries = [new FerryOrder(foreign, cell)],
            AirDrops = [new AirDropOrder(foreign, cell)],
            MissileLaunches = [new MissileLaunch(foreign, cell)],
        };

        (_, List<(Owner Owner, OrderSet Orders)> merged) = OrderMerge.Merge(map, state, new Dictionary<SeatId, OrderSet> { [seat] = sent });
        OrderSet kept = merged.Single(row => row.Owner == Owner.Of(seat)).Orders;

        Assert.DoesNotContain(kept.Boardings, row => row.Unit == foreign || row.Carrier == foreign);
        Assert.DoesNotContain(kept.Moves, row => row.Unit == foreign);
        Assert.DoesNotContain(kept.RangedAttacks, row => row.Unit == foreign);
        Assert.DoesNotContain(kept.AirStrikes, row => row.Unit == foreign);
        Assert.DoesNotContain(kept.Ferries, row => row.Unit == foreign);
        Assert.DoesNotContain(kept.AirDrops, row => row.Unit == foreign);
        Assert.DoesNotContain(kept.MissileLaunches, row => row.Unit == foreign);
    }
}
