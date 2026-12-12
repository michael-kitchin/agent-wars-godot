namespace AgentWars.Core.Movement;

/// <summary>The texts of route planning.</summary>
/// <remarks>
/// <para>Purpose: Keeps every refusal, hint and warning in one place, copied character for character from the reference, because a later milestone shows them to the AI and the exported routes compare them.</para>
/// <para>When to use: By <see cref="RoutePlanner"/> only.</para>
/// <para>Expected outcome: The same text as the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RouteMessages
{
    /// <summary>The refusal for a ship that does not start on water or coast.</summary>
    /// <remarks>
    /// <para>Purpose: A ship cannot plan a route from land.</para>
    /// <para>When to use: When the origin is not a place for a ship.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalStart = "No path exists - naval units must start on water/coastal hexes.";

    /// <summary>The refusal for a ship in a seaport that has no way out.</summary>
    /// <remarks>
    /// <para>Purpose: A ship on a land seaport needs an open hex next to it.</para>
    /// <para>When to use: When the one-step reach of the origin is only the origin.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SeaportEgress = "No path exists - seaport naval units require an adjacent water/coastal hex.";

    /// <summary>The start of the refusal when no route exists.</summary>
    /// <remarks>
    /// <para>Purpose: A hint follows it.</para>
    /// <para>When to use: When the search finds no path.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoPath = "No path exists - destination is impassable for this unit type or unreachable.";

    /// <summary>The hint for a land destination with no continent or large island.</summary>
    /// <remarks>
    /// <para>Purpose: Tells why a land unit cannot go there.</para>
    /// <para>When to use: After <see cref="NoPath"/>.</para>
    /// <para>Expected outcome: The reference's text, with a leading space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HintNoLandMass = " Destination has no continent or large-island land mass; land units cannot move there.";

    /// <summary>The hint for a land destination on another land mass.</summary>
    /// <remarks>
    /// <para>Purpose: Tells why no path was found.</para>
    /// <para>When to use: After <see cref="NoPath"/>.</para>
    /// <para>Expected outcome: The reference's text, with a leading space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HintDifferentLandMass = " No path found (destination may be on a different land mass).";

    /// <summary>The hint for a ship sent to pure land.</summary>
    /// <remarks>
    /// <para>Purpose: Tells why a ship cannot go there.</para>
    /// <para>When to use: After <see cref="NoPath"/>.</para>
    /// <para>Expected outcome: The reference's text, with a leading space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HintDestinationLand = " Destination is land; naval units cannot move onto pure land. Use a land unit's position as destination to get a route to the nearest water/coastal hex.";

    /// <summary>The hint for a ship sent to water in another water body.</summary>
    /// <remarks>
    /// <para>Purpose: Tells why no path was found.</para>
    /// <para>When to use: After <see cref="NoPath"/>.</para>
    /// <para>Expected outcome: The reference's text, with a leading space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HintOtherWaterBody = " No path to that water/coastal hex (may be in a different water body).";

    /// <summary>The warning when a land destination was changed to water.</summary>
    /// <remarks>
    /// <para>Purpose: Tells that the route ends at the nearest reachable water.</para>
    /// <para>When to use: When a ship's destination was redirected.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WarningLandRedirect = "Destination was land; route is to the nearest reachable water/coastal hex to that position (naval cannot move onto pure land).";

    /// <summary>The warning when a destination in another water body was changed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells that the route ends at the nearest reachable water toward the destination.</para>
    /// <para>When to use: When the second search found a path.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WarningWaterBodyFallback = "Requested destination is in a different water body; route is to the nearest reachable water/coastal hex toward it.";

    /// <summary>The warning when a ship is already at the redirected hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells that nothing moves this turn.</para>
    /// <para>When to use: When the origin equals the destination after a redirect.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WarningAlreadyAtRedirectedHex = "Unit is already at the nearest water/coastal hex to that land position; no movement this turn.";

    /// <summary>The warning for a ship that starts on a seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Tells that the first step is to an open hex next to the seaport.</para>
    /// <para>When to use: When the origin is a land seaport.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WarningSeaportEgress = "Naval unit starts on a seaport land hex; first step is an adjacent water/coastal egress.";

    /// <summary>The warning when a land route had to pass enemies.</summary>
    /// <remarks>
    /// <para>Purpose: Tells that avoiding enemies was not possible.</para>
    /// <para>When to use: When the second land search, which avoids nothing, found the path.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WarningEnemiesNotAvoided = "Route passes through enemy-occupied hexes - avoidance was not possible.";

    /// <summary>The warning when the destination is the unit's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells that nothing moves this turn.</para>
    /// <para>When to use: When the origin equals the destination and no redirect happened.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WarningAlreadyThere = "Destination resolves to the unit's current hex at map resolution; choose a more distant coordinate to move.";

    /// <summary>The refusal for a unit type that has no routes.</summary>
    /// <remarks>
    /// <para>Purpose: Air and missile units do not follow routes in this port yet.</para>
    /// <para>When to use: When the unit type is not infantry, armor or naval.</para>
    /// <para>Expected outcome: A text of the port's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoRoutesForType = "Only infantry, armor and naval units follow routes.";

    /// <summary>The refusal for an origin that is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that is off the map has no route.</para>
    /// <para>When to use: When the origin or the destination is not a hex of the map.</para>
    /// <para>Expected outcome: A text of the port's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OffMap = "No path exists - destination is not on the map.";
}
