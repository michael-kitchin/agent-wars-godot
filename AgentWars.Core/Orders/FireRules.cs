using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Checks ranged attacks and missile launches.</summary>
/// <remarks>
/// <para>Purpose: Gives the reference's refusals without telling a seat what it cannot know. A seat is told that a target has no enemy units only when it can see the hex.</para>
/// <para>When to use: When a seat gives an order, and for launches when the host carries them out.</para>
/// <para>Expected outcome: Null when the order may stand, or the refusal text.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
/// </remarks>
public static class FireRules
{
    /// <summary>Checks the ranged attack of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged attack is not checked again when it is carried out.</para>
    /// <para>When to use: When a seat gives the order.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, RangedAttack order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return Check(map, state, SeatPerspective.For(map, state, seat), seat, order);
    }

    /// <summary>Checks the ranged attack of a seat against a perspective that the caller built once.</summary>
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
    internal static string? Check(GameMap map, MatchState state, SeatPerspective view, SeatId seat, RangedAttack order)
    {
        GameLog.Trace("Checking the ranged attack of {0} for {1}", order.Unit, seat);
        MatchUnit? unit = OrderTargets.Own(state, seat, order.Unit, out string? missing);
        if (unit is null)
        {
            return missing;
        }

        if (unit.Type == UnitType.Air)
        {
            return OrderMessages.AirUsesStrike;
        }

        int range = CombatValues.WeaponRange(unit.Type);
        if (range < 1)
        {
            return OrderMessages.NoRangedAttack(unit.Type);
        }

        if (unit.Type is UnitType.Infantry or UnitType.Armor && Cargo.SitsOut(map, state, unit))
        {
            return OrderMessages.EmbarkedCannotAttack;
        }

        if (!map.Hexes.ContainsKey(order.Target))
        {
            return OrderMessages.TargetOffMap;
        }

        if (!HexRange.IsWithin(unit.Cell, order.Target, range))
        {
            return OrderMessages.OutOfRange(unit.Type, range);
        }

        bool seen = OrderTargets.EnemyUnitsOrUnseen(state, view, unit.Owner, order.Target)
            || OrderTargets.EnemyFortified(state, view, unit.Owner, order.Target);
        return seen ? null : OrderMessages.NoEnemyUnits;
    }

    /// <summary>Checks the missile launch of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's form, which judges the target by what the seat has explored.</para>
    /// <para>When to use: When a seat gives the order.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="order">The order.</param>
    public static string? Check(GameMap map, MatchState state, SeatId seat, MissileLaunch order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return Check(map, state, SeatPerspective.For(map, state, seat), seat, order);
    }

    /// <summary>Checks the missile launch of a seat against a perspective that the caller built once.</summary>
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
    internal static string? Check(GameMap map, MatchState state, SeatPerspective view, SeatId seat, MissileLaunch order)
    {
        GameLog.Trace("Checking the missile launch of {0} for {1}", order.Unit, seat);
        MatchUnit? unit = OrderTargets.Own(state, seat, order.Unit, out string? missing);
        return unit is null ? missing : Launch(map, unit, order.Target, view);
    }

    /// <summary>Checks a missile launch for its owner against the true state.</summary>
    /// <remarks>
    /// <para>Purpose: The host checks a launch again when it carries it out.</para>
    /// <para>When to use: When the host resolves the launches of a turn.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="order">The order.</param>
    internal static string? CheckForOwner(GameMap map, MatchState state, MissileLaunch order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        MatchUnit? unit = OrderTargets.Any(state, order.Unit, out string? missing);
        if (unit is null || unit.Owner.Seat is not { } seat)
        {
            return missing ?? OrderMessages.UnitNotFound(order.Unit);
        }

        return Launch(map, unit, order.Target, SeatPerspective.For(map, state, seat));
    }

    /// <summary>Judges the launch of a missile that is known to belong to the asking seat.</summary>
    /// <remarks>
    /// <para>Purpose: The shared body of the two forms.</para>
    /// <para>When to use: By the checks above.</para>
    /// <para>Expected outcome: Null or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="unit">The missile.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="view">The perspective of the unit's seat.</param>
    private static string? Launch(GameMap map, MatchUnit unit, HexCell target, SeatPerspective view)
    {
        if (unit.Type != UnitType.Missile)
        {
            return OrderMessages.OnlyMissilesLaunch;
        }

        if (!map.Hexes.ContainsKey(target))
        {
            return OrderMessages.LaunchOffMap;
        }

        if (!HexGrid.Disk(unit.Cell, map.Profile.Rules.MissileRangeHexes).Contains(target))
        {
            return OrderMessages.LaunchOutOfRange(map.Profile.Rules.MissileRangeHexes);
        }

        return view.Explored.Contains(target) ? null : OrderMessages.LaunchUnexplored;
    }
}
