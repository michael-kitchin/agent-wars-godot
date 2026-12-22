using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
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
    /// <para>Purpose: This is the one place where the kinds of seat differ in what they may do. The difference is deliberate: it is the reference's, the user chose to keep it, and doc/multiplayer-v1.md records it. A human seat must unload on a landing hex first, while an AI seat's legal move takes the unit off its carrier.</para>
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

    /// <summary>Takes the units of an AI plan that have a legal move off their carriers.</summary>
    /// <remarks>
    /// <para>Purpose: A unit leaves its carrier only when its move is allowed. A move to another hex takes the unit off when the move check accepts it, judged on the state with the unit already ashore, which is the state that the plan check then reads. A move to the unit's own hex takes it off only where unloading is legal. The reference unloaded the unit when it read the move, so a refused move left the unit in the water beside its ship. Moves to the unit's own hex are taken out of the orders. With several moves for one unit, the first legal one counts.</para>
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
        MatchState unloaded = state;
        HashSet<UnitId> ashore = [];
        foreach (UnitMove move in orders.Moves)
        {
            if (!own.TryGetValue(move.Unit, out MatchUnit? unit) || unit.Carrier is null || ashore.Contains(unit.Id))
            {
                continue;
            }

            MatchState without = WithoutCarrier(unloaded, unit.Id);
            if (move.To == unit.Cell ? UnloadsWhereItStands(map, state, unit) : SeatEdits.CheckMove(map, without, seat, move) is null)
            {
                ashore.Add(unit.Id);
                unloaded = without;
            }
        }

        return (unloaded, orders with { Moves = [.. orders.Moves.Where(move => !own.TryGetValue(move.Unit, out MatchUnit? unit) || unit.Cell != move.To)] });
    }

    /// <summary>Tells whether a unit aboard may go ashore where its carrier stands.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that stays on its hex leaves its carrier only when unloading is legal there: always from an air unit, and from a ship at a hex that <see cref="TransportHexes.CanUnload"/> allows.</para>
    /// <para>When to use: For an AI unit with a move to its own hex.</para>
    /// <para>Expected outcome: True when the unit may unload on its own hex. False for a unit that is not aboard.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match, with the unit still aboard.</param>
    /// <param name="unit">The unit.</param>
    public static bool UnloadsWhereItStands(GameMap map, MatchState state, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        MatchUnit? carrier = unit.Carrier is { } carrierId ? state.Units.FirstOrDefault(candidate => candidate.Id == carrierId) : null;
        if (carrier is null)
        {
            return false;
        }

        return carrier.Type == UnitType.Air || TransportHexes.CanUnload(map, state, unit.Owner, unit.Cell);
    }

    /// <summary>Gives the state with one unit taken off its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The move check judges a move on the state where the unit is already ashore.</para>
    /// <para>When to use: By <see cref="UnloadForMoves"/>.</para>
    /// <para>Expected outcome: The state with the unit's carrier cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit to take off.</param>
    private static MatchState WithoutCarrier(MatchState state, UnitId unit) =>
        state with { Units = [.. state.Units.Select(candidate => candidate.Id == unit ? candidate with { Carrier = null } : candidate)] };
}
