using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Checks the explicit moves that a seat sends for one turn.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's move check, in its order: the owner, the destination on the map, the unit on the map, the distance, the range, the ship texts, whether a land unit can stand there, the land route along the straight grid path and the hexes where armor ends its move. A move to the unit's own hex means hold. Air units and missiles do not move by a move order, so they may only hold. Ferry, strike and embarked branches wait for the rules that need them.</para>
/// <para>When to use: Before a move reaches <see cref="Turns.StrategicTurn"/>, and when a client submits its moves.</para>
/// <para>Expected outcome: Null for a legal move, otherwise the refusal text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MoveRules
{
    /// <summary>The text for a destination that is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DestinationOffMap = "Destination not on map";

    /// <summary>The text for a unit that stands off the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnitOffMap = "Unit is on an invalid or outdated hex; start a new game.";

    /// <summary>The text for a pair of hexes that cannot be measured.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoDistance = "Invalid hex or distance; try starting a new game.";

    /// <summary>The text for a unit that is not the seat's own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference says only human units can receive orders. Every seat is a peer here, so the text names the seat's own units.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotYours = "Only your own units can receive orders";

    /// <summary>The text for a ship that cannot reach the destination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalDestination = "Naval units must move to water or coastal hexes";

    /// <summary>The text for a ship that starts on land.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalStart = "Naval units must start in water or coastal hexes";

    /// <summary>The text for a ship in a seaport that does not leave to the water.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalSeaportEgress = "Naval units on seaport land hexes must move to an adjacent water/coastal hex";

    /// <summary>The text for a land destination with no land mass.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LandDestination = "Land units must move to a hex that overlaps a continent or large island.";

    /// <summary>The text for a land step that crosses water or another land mass.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LandRouteBlocked = "Land units cannot traverse that route step (different land mass or destination is at least 85% water terrain).";

    /// <summary>The text for an armor move that passes a hex where armor stops.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ArmorMoveEnds = "Armor must end its move on entering a rugged, arctic, or city hex.";

    /// <summary>The text for an air unit or missile that is told to move.</summary>
    /// <remarks>
    /// <para>Purpose: Air and missile units change hex by ferry and launch orders, which the port does not have yet, so a move order may only hold them.</para>
    /// <para>When to use: In <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CannotMove = "Air units and missiles cannot change hex with a move order.";

    /// <summary>Checks one move of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the reference's checks in the reference's order.</para>
    /// <para>When to use: For each explicit move before the turn resolves.</para>
    /// <para>Expected outcome: Null when the move is legal, otherwise the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that sent the move.</param>
    /// <param name="move">The move.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, UnitMove move)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking the move of {0} for {1}", move.Unit, seat);
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == move.Unit);
        if (unit is null)
        {
            return $"Unit not found: {UnitLabels.Of(move.Unit)}";
        }

        if (unit.Owner != Owner.Of(seat))
        {
            return NotYours;
        }

        if (!map.Hexes.ContainsKey(move.To))
        {
            return DestinationOffMap;
        }

        if (!map.Hexes.ContainsKey(unit.Cell))
        {
            return UnitOffMap;
        }

        // HexLines has no answer for some pairs near a pentagon. The reference falls back to a search there, and so does HexRange.
        int? distance = HexRange.Distance(unit.Cell, move.To);
        if (distance is null)
        {
            return NoDistance;
        }

        int range = MovementPace.Of(map, state).RangeOf(unit);
        if (distance > range && unit.Type is not (UnitType.Air or UnitType.Missile))
        {
            return string.Create(CultureInfo.InvariantCulture, $"{unit.Type.ToString().ToLowerInvariant()} can move at most {range} hex(es)");
        }

        return unit.Type switch
        {
            UnitType.Naval => CheckShip(map, state, unit, move.To, distance.Value, range),
            UnitType.Infantry or UnitType.Armor => CheckLand(map, state, unit, move.To, distance.Value, range),
            _ => distance > 0 ? CannotMove : null,
        };
    }

    /// <summary>Finds a unit that has two moves in a list.</summary>
    /// <remarks>
    /// <para>Purpose: A repeated unit is a hard error, not a silent drop.</para>
    /// <para>When to use: Before the moves of one seat are checked one by one.</para>
    /// <para>Expected outcome: Null when every unit appears once, otherwise <c>Duplicate order for</c> and the label of the first repeated unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moves">The moves of one seat.</param>
    public static string? DuplicateProblem(IEnumerable<UnitMove> moves)
    {
        ArgumentNullException.ThrowIfNull(moves);
        GameLog.Trace("Looking for repeated units in the moves");
        HashSet<UnitId> seen = [];
        foreach (UnitMove move in moves)
        {
            if (!seen.Add(move.Unit))
            {
                return $"Duplicate order for {UnitLabels.Of(move.Unit)}";
            }
        }

        return null;
    }

    /// <summary>Checks a ship's move.</summary>
    /// <remarks>
    /// <para>Purpose: A ship may only go where its one-turn destinations reach, and the text says why when it cannot.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: Null or a ship text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The ship.</param>
    /// <param name="to">The destination.</param>
    /// <param name="distance">The distance to it.</param>
    /// <param name="range">The hexes the unit may move this turn.</param>
    private static string? CheckShip(GameMap map, MatchState state, MatchUnit unit, HexCell to, int distance, int range)
    {
        var ground = new MovementGround(map, state.Infrastructure);
        if (OneTurnMoves.Destinations(ground, UnitType.Naval, unit.Cell, range).Contains(to))
        {
            return null;
        }

        if (NavalMovement.IsLandSeaport(ground, unit.Cell))
        {
            return NavalSeaportEgress;
        }

        return distance == 0 ? NavalStart : NavalDestination;
    }

    /// <summary>Checks the move of infantry or armor.</summary>
    /// <remarks>
    /// <para>Purpose: The destination must be on a land mass, every step of the straight grid path must stay on one, and armor may not pass a hex that ends its move.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: Null or a land text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="to">The destination.</param>
    /// <param name="distance">The distance to it.</param>
    /// <param name="range">The hexes the unit may move this turn.</param>
    private static string? CheckLand(GameMap map, MatchState state, MatchUnit unit, HexCell to, int distance, int range)
    {
        var ground = new MovementGround(map, state.Infrastructure);
        if (!LandMovement.CanOccupy(ground, to))
        {
            return LandDestination;
        }

        // The reference refuses a human's armor move when the straight line crosses a blocked hex, even if the one-turn destinations hold the hex, while its commanders' check accepts any destination in that list. Every seat gets the commanders' rule, so a hex the list offers is never refused.
        bool listed = unit.Type == UnitType.Armor && distance > 0 && OneTurnMoves.Destinations(ground, UnitType.Armor, unit.Cell, range).Contains(to);
        if (distance > 0 && !listed)
        {
            if (HexRange.Path(unit.Cell, to) is not { } path)
            {
                return NoDistance;
            }

            HexCell previous = unit.Cell;
            foreach (HexCell step in path.Where(step => step != unit.Cell))
            {
                if (!LandMovement.CanStep(ground, previous, step))
                {
                    return LandRouteBlocked;
                }

                previous = step;
            }
        }

        return unit.Type == UnitType.Armor && distance > 0 && !listed ? ArmorMoveEnds : null;
    }
}
