using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>How a move takes a unit off its carrier.</summary>
/// <remarks>
/// <para>Purpose: Holds the one rule that the two kinds of seat do not share, as the reference has it, so that every other rule asks this class.</para>
/// <para>When to use: When a rule must know whether a move for a unit aboard takes it ashore.</para>
/// <para>Expected outcome: Pure answers and states, with no random draw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AshoreRules
{
    /// <summary>Tells whether a move for a unit aboard takes it off its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: This is the one place where the kinds of seat differ in what they may do. The difference is deliberate: it is the reference's, the user chose to keep it, and doc/multiplayer-v1.md records it. A human seat must unload on a landing hex first, while an AI seat's move takes the unit off its carrier.</para>
    /// <para>When to use: By the move check, the plan check and the turn.</para>
    /// <para>Expected outcome: False for every human seat. True for an AI seat and for Neutral, which no one orders, so that a move generated for Neutral would unload its unit as an AI seat's does.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner of the unit.</param>
    public static bool MoveUnloads(MatchState state, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking whether a move of {0} unloads", owner);
        return !state.IsHuman(owner);
    }

    /// <summary>Takes the units of an AI plan that have a move off their carriers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference unloads the unit when it reads the move, before the move is checked, and drops every move to the unit's own hex. The unit stays off its carrier even when the move is later refused. That is a reference bug, kept on purpose.</para>
    /// <para>When to use: When an AI plan is accepted, before its rows are checked.</para>
    /// <para>Expected outcome: The state with those units unloaded, and the orders without the moves to the unit's own hex. A human seat gets its state and orders back unchanged.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, state or set.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the plan.</param>
    /// <param name="orders">The seat's normalized orders.</param>
    public static (MatchState State, OrderSet Orders) UnloadForMoves(GameMap map, MatchState state, SeatId seat, OrderSet orders)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(orders);
        GameLog.Debug("Unloading the units of {0} that have one of {1} moves", seat, orders.Moves.Length);
        var owner = Owner.Of(seat);
        if (!MoveUnloads(state, owner))
        {
            return (state, orders);
        }

        Dictionary<UnitId, MatchUnit> own = state.Units.Where(unit => unit.Owner == owner).ToDictionary(unit => unit.Id);
        HashSet<UnitId> leaving = [.. orders.Moves.Where(move => own.ContainsKey(move.Unit) && map.Hexes.ContainsKey(move.To)).Select(move => move.Unit)];
        MatchState unloaded = state with { Units = [.. state.Units.Select(unit => unit.Carrier is not null && leaving.Contains(unit.Id) ? unit with { Carrier = null } : unit)] };
        return (unloaded, orders with { Moves = [.. orders.Moves.Where(move => !own.TryGetValue(move.Unit, out MatchUnit? unit) || unit.Cell != move.To)] });
    }
}
