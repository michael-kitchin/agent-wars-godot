using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Checks air strikes and air drops.</summary>
/// <remarks>
/// <para>Purpose: Gives the reference's refusals without telling a seat what it cannot know. A seat is told that a target has no enemy units only when it can see the hex, and judges a target's city, airport or seaport by what it knows.</para>
/// <para>When to use: When a seat gives an order, and again when the host carries a strike or drop out.</para>
/// <para>Expected outcome: Null when the order may stand, or the refusal text.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
/// </remarks>
public static class AirRules
{
    /// <summary>Checks the air strike of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's form.</para>
    /// <para>When to use: When a seat gives the order.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, AirStrike order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return Check(map, state, SeatPerspective.For(map, state, seat), seat, order);
    }

    /// <summary>Checks the air strike of a seat against a perspective that the caller built once.</summary>
    /// <remarks>
    /// <para>Purpose: A whole set builds the perspective once.</para>
    /// <para>When to use: By the check of whole order sets.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="view">The seat's perspective.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    internal static string? Check(GameMap map, MatchState state, SeatPerspective view, SeatId seat, AirStrike order)
    {
        GameLog.Trace("Checking the air strike of {0} for {1}", order.Unit, seat);
        MatchUnit? unit = OrderTargets.Own(state, seat, order.Unit, out string? missing);
        return unit is null ? missing : Strike(map, state, unit, order, view);
    }

    /// <summary>Checks an air strike for its owner against the true state.</summary>
    /// <remarks>
    /// <para>Purpose: The host checks a strike again when it carries it out.</para>
    /// <para>When to use: When the host resolves the strikes of a turn.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="order">The order.</param>
    internal static string? CheckForOwner(GameMap map, MatchState state, AirStrike order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        MatchUnit? unit = OrderTargets.Any(state, order.Unit, out string? missing);
        return unit is null ? missing : Strike(map, state, unit, order, null);
    }

    /// <summary>Checks the air drop of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's form.</para>
    /// <para>When to use: When a seat gives the order.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, AirDropOrder order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking the air drop of {0} for {1}", order.Unit, seat);
        MatchUnit? unit = OrderTargets.Own(state, seat, order.Unit, out string? missing);
        return unit is null ? missing : Drop(map, state, unit, order.Target);
    }

    /// <summary>Checks an air drop for its owner against the true state.</summary>
    /// <remarks>
    /// <para>Purpose: The host checks a drop again when it carries it out.</para>
    /// <para>When to use: When the host resolves the drops of a turn.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="order">The order.</param>
    internal static string? CheckForOwner(GameMap map, MatchState state, AirDropOrder order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        MatchUnit? unit = OrderTargets.Any(state, order.Unit, out string? missing);
        return unit is null ? missing : Drop(map, state, unit, order.Target);
    }

    /// <summary>Checks the ferry order of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A destination airport that the seat does not control is judged by what the seat knows, so the two texts cannot tell it whether an airport out of sight was bombed.</para>
    /// <para>When to use: When a seat gives the order. A ferry is not checked again when it is carried out, but its route is found again.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, FerryOrder order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return Check(map, state, SeatPerspective.For(map, state, seat), seat, order);
    }

    /// <summary>Checks the ferry order of a seat against a perspective that the caller built once.</summary>
    /// <remarks>
    /// <para>Purpose: A whole set builds the perspective once.</para>
    /// <para>When to use: By the check of whole order sets.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="view">The seat's perspective.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    internal static string? Check(GameMap map, MatchState state, SeatPerspective view, SeatId seat, FerryOrder order)
    {
        GameLog.Trace("Checking the ferry of {0} for {1}", order.Unit, seat);
        MatchUnit? unit = OrderTargets.Own(state, seat, order.Unit, out string? missing);
        if (unit is null)
        {
            return missing;
        }

        if (unit.Type != UnitType.Air)
        {
            return OrderMessages.OnlyAirFerries;
        }

        if (order.Destination == unit.Cell)
        {
            return FerryRoutes.AlreadyBased;
        }

        if (!map.Hexes.ContainsKey(order.Destination))
        {
            return OrderMessages.DestinationOffMap;
        }

        if (state.Infrastructure.GetValueOrDefault(unit.Cell).Airports <= 0)
        {
            return OrderMessages.OriginNotIntact;
        }

        return FerryRoutes.Find(map, state, unit, order.Destination, view).Reason;
    }

    /// <summary>Judges a strike by a unit that is known to be the asker's.</summary>
    /// <remarks>
    /// <para>Purpose: The shared body of the strike forms.</para>
    /// <para>When to use: By the checks above.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="order">The order.</param>
    /// <param name="view">The seat's perspective, or null for the true state.</param>
    private static string? Strike(GameMap map, MatchState state, MatchUnit unit, AirStrike order, SeatPerspective? view)
    {
        if (unit.Type != UnitType.Air)
        {
            return OrderMessages.OnlyAirStrikes;
        }

        if (!map.Hexes.ContainsKey(order.Target))
        {
            return OrderMessages.TargetOffMap;
        }

        if (!HexRange.IsWithin(unit.Cell, order.Target, CombatValues.AirStrikeRange))
        {
            return OrderMessages.OutOfRange(unit.Type, CombatValues.AirStrikeRange);
        }

        if (!OrderTargets.IntactBase(map, state, unit))
        {
            return OrderMessages.StrikeBase;
        }

        if (order.TargetType == StrikeTarget.Units)
        {
            return OrderTargets.EnemyUnitsOrUnseen(state, view, unit.Owner, order.Target) ? null : OrderMessages.NoEnemyUnits;
        }

        HexInfrastructure counts = OrderTargets.Counts(map, state, view, order.Target);
        return OrderMessages.InfrastructureGap(order.TargetType, counts.UrbanCells, counts.Airports, counts.Seaports);
    }

    /// <summary>Judges a drop by a unit that is known to be the asker's.</summary>
    /// <remarks>
    /// <para>Purpose: A drop reads only the unit's own hex, its cargo and the map, so it has no secret to keep.</para>
    /// <para>When to use: By the checks above.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="target">The hex to drop onto.</param>
    private static string? Drop(GameMap map, MatchState state, MatchUnit unit, HexCell target)
    {
        if (unit.Type != UnitType.Air)
        {
            return OrderMessages.OnlyAirDrops;
        }

        if (!OrderTargets.IntactBase(map, state, unit))
        {
            return OrderMessages.DropBase;
        }

        var cargo = Cargo.Passengers(state, unit.Id);
        if (cargo.Length == 0 || cargo.Any(passenger => passenger.Type != UnitType.Infantry))
        {
            return OrderMessages.DropNeedsInfantry;
        }

        if (!map.Hexes.ContainsKey(target))
        {
            return OrderMessages.TargetOffMap;
        }

        if (target == unit.Cell)
        {
            return OrderMessages.DropOwnHex;
        }

        if (!LandMovement.CanOccupy(new MovementGround(map, state.Infrastructure), target))
        {
            return MoveRules.LandDestination;
        }

        return HexRange.IsWithin(unit.Cell, target, CombatValues.AirStrikeRange) ? null : OrderMessages.OutOfRange(unit.Type, CombatValues.AirStrikeRange);
    }
}
