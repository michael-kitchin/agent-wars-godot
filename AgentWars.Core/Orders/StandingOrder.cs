using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>A standing order of one unit.</summary>
/// <remarks>
/// <para>Purpose: Holds what a unit keeps doing from turn to turn, and the route that it is following.</para>
/// <para>When to use: In the match state, one for each unit that has an order.</para>
/// <para>Expected outcome: An immutable value. Nothing that can be worked out again is stored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record StandingOrder
{
    /// <summary>The unit that holds the order.</summary>
    /// <remarks>
    /// <para>Purpose: Keys the order, because a unit has at most one.</para>
    /// <para>When to use: To find the order of a unit.</para>
    /// <para>Expected outcome: The unit ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId Unit { get; init; }

    /// <summary>The seat that gave the order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host refuse an edit by another seat.</para>
    /// <para>When to use: To check who may cancel or change the order.</para>
    /// <para>Expected outcome: The owning seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Owner { get; init; }

    /// <summary>The kind of order.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses how the order moves the unit.</para>
    /// <para>When to use: By the order rules at the end of each turn.</para>
    /// <para>Expected outcome: One of five types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StandingOrderType Type { get; init; }

    /// <summary>How the order is going.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat what its unit is doing.</para>
    /// <para>When to use: To show the order and to decide whether it goes on.</para>
    /// <para>Expected outcome: One of seven statuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StandingOrderStatus Status { get; init; }

    /// <summary>The hex where the unit stood when the order was given.</summary>
    /// <remarks>
    /// <para>Purpose: A stored route is only valid while the unit is still on it.</para>
    /// <para>When to use: To tell whether the unit was moved by another order.</para>
    /// <para>Expected outcome: A strategic cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Origin { get; init; }

    /// <summary>The turn on which the order was given.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how long the order has run.</para>
    /// <para>When to use: In views and in tests.</para>
    /// <para>Expected outcome: A turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int CreatedTurn { get; init; }

    /// <summary>The destination of a march or the post of a defend order.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the one hex that the order is about.</para>
    /// <para>When to use: By march and defend rules.</para>
    /// <para>Expected outcome: A strategic cell, or null for orders that have none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell? Target { get; init; }

    /// <summary>The unit that a pursuit follows.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the target of a pursuit.</para>
    /// <para>When to use: By pursuit rules.</para>
    /// <para>Expected outcome: A unit ID, or null for other orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId? TargetUnit { get; init; }

    /// <summary>How far a pursuit may go from where it began.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a pursuit that has gone too far.</para>
    /// <para>When to use: By pursuit rules.</para>
    /// <para>Expected outcome: A number of hexes, or null for no limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? MaxDistance { get; init; }

    /// <summary>Whether a march goes around enemy units.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the hexes that route planning avoids.</para>
    /// <para>When to use: By march rules and when planning a route.</para>
    /// <para>Expected outcome: True when enemies are avoided.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool AvoidsEnemies { get; init; }

    /// <summary>Whether a march fires at the nearest enemy it passes.</summary>
    /// <remarks>
    /// <para>Purpose: Only a march reads it. A march fires on the way only when this is true.</para>
    /// <para>When to use: By <see cref="StandingOrderActions"/>.</para>
    /// <para>Expected outcome: False unless the seat asked for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool EngagesEnRoute { get; init; }

    /// <summary>The hexes of a patrol.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the places a patrol visits in turn.</para>
    /// <para>When to use: By patrol rules.</para>
    /// <para>Expected outcome: Empty for other orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexCell> Waypoints { get; init; }

    /// <summary>The waypoint that a patrol is heading for.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers where the patrol is.</para>
    /// <para>When to use: By patrol rules.</para>
    /// <para>Expected outcome: An index into the waypoints.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int WaypointIndex { get; init; }

    /// <summary>The hexes where the turns of the stored route end.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a march continue without planning again.</para>
    /// <para>When to use: By march and patrol rules.</para>
    /// <para>Expected outcome: Empty when no route is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexCell> TurnEnds { get; init; }

    /// <summary>The cells of each turn of the stored route.</summary>
    /// <remarks>
    /// <para>Purpose: The reference caches the whole route, and a commander's tool lists it. The first cell of the first turn is where the route began.</para>
    /// <para>When to use: By the commander's tool that lists standing orders.</para>
    /// <para>Expected outcome: Empty when no route is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ImmutableArray<HexCell>> RouteSegments { get; init; } = [];

    /// <summary>The number of turns the stored route still needs.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how far a march has to go.</para>
    /// <para>When to use: In views and by march rules.</para>
    /// <para>Expected outcome: Zero when no route is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnsRemaining { get; init; }

    /// <summary>The hex where this turn of the route ends.</summary>
    /// <remarks>
    /// <para>Purpose: The move that the order gives for this turn.</para>
    /// <para>When to use: By the turn rules.</para>
    /// <para>Expected outcome: A strategic cell, or null when the unit does not move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell? NextMove { get; init; }
}
