using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Unloads, sends or deletes the loaded transports of Neutral before each turn.</summary>
/// <remarks>
/// <para>Purpose: A loaded Neutral ship on a landing hex unloads, any other loaded ship sails to a landing, and a ship with no route to one is deleted with its cargo. A loaded Neutral air unit unloads where it stands. Nobody orders Neutral, so this is its whole plan for them.</para>
/// <para>When to use: By <see cref="StrategicTurn.Resolve"/>, before the orders are merged, so that the new march moves the ship on the same turn.</para>
/// <para>Expected outcome: The state with the unloaded cargo, the new march and defend orders, and no stranded ship. Nothing here draws a random number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NeutralTransports
{
    /// <summary>Prepares Neutral's transports for one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the occupied hexes and the landings once, before the first ship, as the reference does.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The prepared state. A deleted ship is not a loss in any report, as in the reference.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match before the turn.</param>
    public static MatchState Prepare(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Preparing the transports of Neutral for turn {0}", state.TurnNumber);
        ImmutableArray<MatchUnit> ships = Loaded(state, UnitType.Naval);
        MatchState current = state;
        if (ships.Length > 0)
        {
            HashSet<HexCell> occupied = [.. state.Units.Where(unit => unit.Owner.Seat is not null).Select(unit => unit.Cell)];
            NeutralLanding[] landings = [.. map.Hexes.Keys.Order().Where(cell => TransportHexes.CanUnload(map, state, Owner.Neutral, cell)).Select(cell => new NeutralLanding(cell, occupied.Contains(cell)))];
            foreach (MatchUnit ship in ships)
            {
                current = TransportHexes.CanUnload(map, current, Owner.Neutral, ship.Cell) ? Unload(current, ship) : Sail(map, current, ship, landings);
            }
        }

        return Loaded(current, UnitType.Air).Aggregate(current, Unload);
    }

    /// <summary>Picks the landing for one loaded ship.</summary>
    /// <remarks>
    /// <para>Purpose: Empty landings win over every occupied one when any has a route. Within a pass, landings are tried in order of distance and then of hex, and the search stops once even a straight line takes more turns than the best route. A landing with no distance or no route is skipped. On equal turns the first stays.</para>
    /// <para>When to use: By <see cref="Sail"/>, and by the cases that port the reference's landing tests.</para>
    /// <para>Expected outcome: The landing, or null when none has a route.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list or function.</para>
    /// </remarks>
    /// <param name="landings">The landings, in hex order.</param>
    /// <param name="distance">The grid distance from the ship to a hex, or null when it can't be measured.</param>
    /// <param name="movesPerTurn">How many hexes a ship sails in one turn.</param>
    /// <param name="turns">The turns that a route to a landing takes, or null when there is none.</param>
    internal static NeutralLanding? ChooseLanding(IReadOnlyList<NeutralLanding> landings, Func<HexCell, int?> distance, int movesPerTurn, Func<NeutralLanding, int?> turns)
    {
        ArgumentNullException.ThrowIfNull(landings);
        ArgumentNullException.ThrowIfNull(distance);
        ArgumentNullException.ThrowIfNull(turns);
        return Pass(landings, false, distance, movesPerTurn, turns) ?? Pass(landings, true, distance, movesPerTurn, turns);
    }

    /// <summary>Lists the carriers of Neutral that hold cargo.</summary>
    /// <remarks>
    /// <para>Purpose: Only a loaded carrier needs preparing.</para>
    /// <para>When to use: By <see cref="Prepare"/>, once for ships and once for air units.</para>
    /// <para>Expected outcome: The carriers of one type, in the order of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="type">Naval or air.</param>
    private static ImmutableArray<MatchUnit> Loaded(MatchState state, UnitType type)
    {
        HashSet<UnitId> carriers = [.. state.Units.Select(unit => unit.Carrier).OfType<UnitId>()];
        return [.. state.Units.Where(unit => unit.Owner == Owner.Neutral && unit.Type == type && carriers.Contains(unit.Id))];
    }

    /// <summary>Unloads a carrier where it stands.</summary>
    /// <remarks>
    /// <para>Purpose: The cargo leaves the carrier, and the carrier and its cargo hold the hex from then on.</para>
    /// <para>When to use: For a ship on a landing hex, and for every loaded air unit.</para>
    /// <para>Expected outcome: The state with the cargo off the carrier and a defend order for each of them, in place of any earlier order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="carrier">The loaded carrier.</param>
    private static MatchState Unload(MatchState state, MatchUnit carrier)
    {
        UnitId[] holding = [carrier.Id, .. Cargo.Passengers(state, carrier.Id).Select(unit => unit.Id)];
        return state with
        {
            Units = [.. state.Units.Select(unit => unit.Carrier == carrier.Id ? unit with { Carrier = null } : unit)],
            StandingOrders = state.StandingOrders.SetItems(holding.Select(unit => KeyValuePair.Create(unit, NewUnitOrders.Defend(unit, Owner.Neutral, carrier.Cell, state.TurnNumber)))),
        };
    }

    /// <summary>Sends a loaded ship to a landing.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the ship a march to the landing that <see cref="ChooseLanding"/> picks. It avoids enemies on the way to an empty landing only.</para>
    /// <para>When to use: For a loaded ship that is not on a landing hex.</para>
    /// <para>Expected outcome: The state with the march, or without the ship and its cargo when no landing has a route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="ship">The loaded ship.</param>
    /// <param name="landings">The landings, in hex order.</param>
    private static MatchState Sail(GameMap map, MatchState state, MatchUnit ship, NeutralLanding[] landings)
    {
        var routes = new OrderRoutes(map, state, Owner.Neutral);
        int moves = Math.Max(1, OneTurnMoves.RangeOf(UnitType.Naval));
        // The distance comes from HexLines, which has no answer for a pair near a pentagon. The reference skips such a landing, and so does this. HexRange would measure it.
        NeutralLanding? choice = ChooseLanding(landings, cell => HexLines.Distance(ship.Cell, cell), moves, landing => routes.Plan(ship, landing.Cell, !landing.IsOccupied).Route is { Turns: > 0 } route ? route.Turns : null);
        if (choice is not { } landing)
        {
            return Delete(state, ship);
        }

        StateChange march = StandingOrderAssignment.Assign(map, state, Owner.Neutral, new StandingOrderRequest(ship.Id, StandingOrderType.March) { Target = landing.Cell, AvoidsEnemies = !landing.IsOccupied, EngagesEnRoute = true });
        if (march.State is null)
        {
            GameLog.Info("Neutral ship {0} could not be sent to {1}: {2}", ship.Id, landing.Cell, march.Refusal);
            return state;
        }

        return march.State;
    }

    /// <summary>Picks the best landing among the empty or the occupied ones.</summary>
    /// <remarks>
    /// <para>Purpose: One of the two searches of <see cref="ChooseLanding"/>, nearest landing first.</para>
    /// <para>When to use: By <see cref="ChooseLanding"/>.</para>
    /// <para>Expected outcome: The landing with the fewest turns, the nearer one on equal turns, or null when none has a route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="landings">The landings, in hex order.</param>
    /// <param name="isOccupied">Whether to search the occupied landings or the empty ones.</param>
    /// <param name="distance">The grid distance from the ship to a hex, or null when it can't be measured.</param>
    /// <param name="movesPerTurn">How many hexes a ship sails in one turn.</param>
    /// <param name="turns">The turns that a route to a landing takes, or null when there is none.</param>
    private static NeutralLanding? Pass(IReadOnlyList<NeutralLanding> landings, bool isOccupied, Func<HexCell, int?> distance, int movesPerTurn, Func<NeutralLanding, int?> turns)
    {
        NeutralLanding? best = null;
        int bestTurns = int.MaxValue;
        int moves = Math.Max(1, movesPerTurn);
        foreach ((NeutralLanding landing, int away) in landings
            .Where(candidate => candidate.IsOccupied == isOccupied)
            .Select(candidate => (Landing: candidate, Away: distance(candidate.Cell)))
            .Where(row => row.Away is not null)
            .Select(row => (row.Landing, row.Away ?? 0))
            .OrderBy(row => row.Item2))
        {
            if (best is not null && (away + moves - 1) / moves > bestTurns)
            {
                break;
            }

            if (turns(landing) is { } sailing && sailing < bestTurns)
            {
                best = landing;
                bestTurns = sailing;
            }
        }

        return best;
    }

    /// <summary>Deletes a ship that has no landing, with its cargo.</summary>
    /// <remarks>
    /// <para>Purpose: The reference removes such a ship, because nobody will ever order it again.</para>
    /// <para>When to use: By <see cref="Sail"/>.</para>
    /// <para>Expected outcome: The state without the ship, its cargo and their standing orders. No loss is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="ship">The loaded ship.</param>
    private static MatchState Delete(MatchState state, MatchUnit ship)
    {
        (MatchState rest, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> cargo) = Cargo.RemovePassengers(state, [ship.Id]);
        GameLog.Debug("Deleting the stranded Neutral ship {0} with {1} units aboard", ship.Id, cargo.Length);
        return rest with
        {
            Units = [.. rest.Units.Where(unit => unit.Id != ship.Id)],
            StandingOrders = rest.StandingOrders.RemoveRange(cargo.Select(row => row.Passenger.Id).Append(ship.Id)),
        };
    }
}
