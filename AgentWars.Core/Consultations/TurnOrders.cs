using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Consultations;

/// <summary>Builds the complete orders of a seat that a model leads.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>commanderReadyGather</c> for one seat. The orders are a stored plan, or what the standing orders and the sweep give when there is none, plus the transit orders of the seat's air operations, cut to the units the seat owns.</para>
/// <para>When to use: When every seat is ready and the turn is about to resolve.</para>
/// <para>Expected outcome: The state with the seat's standing orders after they were followed, and the seat's complete order set. The turn must then take that set as it is and generate nothing more for the seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TurnOrders
{
    /// <summary>Gathers the complete orders of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Clears the standing orders of units the seat does not own, takes the plan or builds the orders of a seat without one, adds the operations' orders and keeps the rows of owned units.</para>
    /// <para>When to use: Once for each seat that a model leads, before the turn resolves.</para>
    /// <para>Expected outcome: The changed state and the complete orders. The rows keep their order, because the dice are rolled in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match, planning.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="plan">The complete orders that the seat's consultation stored, or null for a seat with none.</param>
    public static (MatchState State, OrderSet Orders) Gather(GameMap map, MatchState state, SeatId seat, OrderSet? plan)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Gathering the orders of {0} on turn {1}", seat, state.TurnNumber);
        Owner owner = Owner.Of(seat);
        HashSet<UnitId> owned = [.. state.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Id)];
        MatchState current = state with
        {
            StandingOrders = state.StandingOrders.RemoveRange(state.StandingOrders.Values.Where(order => order.Owner == owner && !owned.Contains(order.Unit)).Select(order => order.Unit)),
        };
        OrderSet orders;
        if (plan is null)
        {
            (current, orders) = Unconsulted(map, current, seat);
        }
        else
        {
            orders = plan.Normalized();
        }

        orders = OperationTurnOrders.Merge(orders, OperationTurnOrders.For(current, seat));
        return (current, KeepOwned(orders, owned));
    }

    /// <summary>Builds the orders of a seat that has no plan.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose consultation failed still follows its standing orders and fires the shots it has.</para>
    /// <para>When to use: By <see cref="Gather"/>.</para>
    /// <para>Expected outcome: The state after the standing orders and the orders they give, then the sweep's attacks added to the units that did not fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static (MatchState State, OrderSet Orders) Unconsulted(GameMap map, MatchState state, SeatId seat)
    {
        GeneratedOrders generated = StandingOrderActions.Generate(map, state, Owner.Of(seat));
        HashSet<UnitId> attacking = [.. generated.Orders.RangedAttacks.Select(row => row.Unit), .. generated.Orders.AirStrikes.Select(row => row.Unit)];
        TempoSweep sweep = TempoRuleAttacks.Collect(map, generated.State, seat, attacking);
        return (generated.State, new OrderSet
        {
            Moves = generated.Orders.Moves,
            RangedAttacks = [.. generated.Orders.RangedAttacks, .. sweep.Ranged],
            AirStrikes = [.. generated.Orders.AirStrikes, .. sweep.Strikes],
        });
    }

    /// <summary>Keeps the rows of the units a seat owns.</summary>
    /// <remarks>
    /// <para>Purpose: A reply or an operation may name a unit that changed hands, and an order for another seat's unit must never reach the turn.</para>
    /// <para>When to use: By <see cref="Gather"/>, last.</para>
    /// <para>Expected outcome: The rows of owned units in their order. A boarding also needs an owned ship.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The orders.</param>
    /// <param name="owned">The units the seat owns.</param>
    private static OrderSet KeepOwned(OrderSet orders, HashSet<UnitId> owned) => orders with
    {
        Boardings = [.. orders.Boardings.Where(row => owned.Contains(row.Unit) && owned.Contains(row.Carrier))],
        Moves = [.. orders.Moves.Where(row => owned.Contains(row.Unit))],
        RangedAttacks = [.. orders.RangedAttacks.Where(row => owned.Contains(row.Unit))],
        AirStrikes = [.. orders.AirStrikes.Where(row => owned.Contains(row.Unit))],
        Ferries = [.. orders.Ferries.Where(row => owned.Contains(row.Unit))],
        AirDrops = [.. orders.AirDrops.Where(row => owned.Contains(row.Unit))],
        MissileLaunches = [.. orders.MissileLaunches.Where(row => owned.Contains(row.Unit))],
    };
}
