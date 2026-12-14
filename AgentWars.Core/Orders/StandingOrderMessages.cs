using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>The texts that refuse a standing order.</summary>
/// <remarks>
/// <para>Purpose: Holds each refusal in one place, copied from the reference character for character, because an AI reads them.</para>
/// <para>When to use: By StandingOrderAssignment.</para>
/// <para>Expected outcome: Plain text with no culture-dependent parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StandingOrderMessages
{
    /// <summary>Says that a unit is not the seat's.</summary>
    /// <remarks>
    /// <para>Purpose: The same text covers a unit that does not exist and a unit that belongs to another owner.</para>
    /// <para>When to use: When the unit of an order is not found.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static string UnitNotFound(UnitId unit) => string.Create(CultureInfo.InvariantCulture, $"Unit not found: {unit}");

    /// <summary>Says that an air unit cannot take an order.</summary>
    /// <remarks>
    /// <para>Purpose: Aircraft do not move hex by hex.</para>
    /// <para>When to use: When an air unit is given a march, pursue or patrol order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The order type.</param>
    public static string AirCannot(StandingOrderType type) =>
        $"Air units cannot take a {Name(type)} standing order because they do not move hex by hex. Use an air strike to attack, a ferry order to reposition, or a defend order to keep striking targets in range.";

    /// <summary>Says that a missile cannot take an order.</summary>
    /// <remarks>
    /// <para>Purpose: A missile always holds.</para>
    /// <para>When to use: When a missile is given any order but hold fire.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The order type.</param>
    public static string MissileCannot(StandingOrderType type) =>
        $"Missiles cannot take a {Name(type)} standing order. A missile always holds; launch it with a missileLaunches entry.";

    /// <summary>Refuses when a missile's order is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for this refusal.</para>
    /// <para>When to use: By StandingOrderAssignment.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MissileCannotBeCancelled = "A missile always holds, so its order cannot be cancelled.";

    /// <summary>Refuses when a patrol has fewer than two waypoints.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for this refusal.</para>
    /// <para>When to use: By StandingOrderAssignment.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PatrolNeedsTwoWaypoints = "Patrol requires at least 2 waypoints";

    /// <summary>Refuses when a pursue order names no target.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for this refusal.</para>
    /// <para>When to use: By StandingOrderAssignment.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PursueNeedsTarget = "Pursue requires targetUnitId";

    /// <summary>Refuses when a march names no destination.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for this refusal.</para>
    /// <para>When to use: By StandingOrderAssignment.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MarchNeedsDestination = "March requires destination coordinates that resolve to an on-map cell.";

    /// <summary>Refuses when a march destination is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for this refusal.</para>
    /// <para>When to use: By StandingOrderAssignment.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MarchOffMap = "March destination is off-map or invalid";

    /// <summary>Refuses when a defend post is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for this refusal.</para>
    /// <para>When to use: By StandingOrderAssignment.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DefendOffMap = "Defend requires defendHex coordinates that resolve to an on-map cell.";

    /// <summary>Gives the refusal for a waypoint that names no hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's text for a waypoint that is not a briefing hex code.</para>
    /// <para>When to use: When a model's patrol names a waypoint the map does not have.</para>
    /// <para>Expected outcome: The reference's text with the place of the waypoint counted from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The place of the waypoint, counting from 1.</param>
    public static string WaypointNotAPlace(int number) => string.Create(CultureInfo.InvariantCulture, $"Patrol waypoint {number} is not a place on the operational map (expected a briefing hex code).");

    /// <summary>Says that a patrol waypoint is off the map.</summary>
    /// <remarks>
    /// <para>Purpose: Numbers the waypoint from 1.</para>
    /// <para>When to use: When a waypoint is not on the map.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The waypoint, counted from 1.</param>
    public static string WaypointOffMap(int number) => string.Create(CultureInfo.InvariantCulture, $"Patrol waypoint {number} is off the operational map (coordinates do not resolve to a briefing cell).");

    /// <summary>Says that a patrol waypoint cannot be entered.</summary>
    /// <remarks>
    /// <para>Purpose: The unit cannot stand there.</para>
    /// <para>When to use: When a waypoint is not on land for a land unit, or not on water for a ship.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The waypoint, counted from 1.</param>
    /// <param name="type">The unit type.</param>
    public static string WaypointImpassable(int number, UnitType type) =>
        string.Create(CultureInfo.InvariantCulture, $"Patrol waypoint {number} is impassable for {TypeName(type)} on the operational map.");

    /// <summary>Says that a target unit is not found.</summary>
    /// <remarks>
    /// <para>Purpose: The same text covers a unit that does not exist, one that is the seat's own, and one the seat cannot see, so the refusal reveals nothing.</para>
    /// <para>When to use: When a pursue target is not an enemy in the seat's view.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The target.</param>
    public static string TargetNotFound(UnitId unit) => string.Create(CultureInfo.InvariantCulture, $"Target unit not found: {unit}");

    /// <summary>Says that a defend post cannot be reached.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the route problem to the refusal.</para>
    /// <para>When to use: When the unit cannot route to its defend post.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="problem">The route problem.</param>
    public static string PostOutOfReach(string problem) => $"Defend post is out of reach for this unit: {problem}";

    /// <summary>Says that a unit has no standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Used by cancel.</para>
    /// <para>When to use: When a cancel names a unit with no order.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static string NoOrder(UnitId unit) => string.Create(CultureInfo.InvariantCulture, $"No standing order found for unit {unit}");

    /// <summary>Gives the reference's name of an order type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes hold_fire with an underscore.</para>
    /// <para>When to use: When a text names an order type.</para>
    /// <para>Expected outcome: The lower-case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The order type.</param>
    internal static string Name(StandingOrderType type) => type == StandingOrderType.HoldFire ? "hold_fire" : type.ToString().ToLowerInvariant();

    /// <summary>Gives the reference's name of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes unit types in lower case.</para>
    /// <para>When to use: When a text names a unit type.</para>
    /// <para>Expected outcome: The lower-case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static string TypeName(UnitType type) => type.ToString().ToLowerInvariant();
}
