using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>What a seat asks of a unit as a standing order.</summary>
/// <remarks>
/// <para>Purpose: Holds the order type and the parts of it that the type uses, so a client or an AI can ask for any order the same way.</para>
/// <para>When to use: When a seat assigns an order.</para>
/// <para>Expected outcome: A value that the assignment checks and turns into an order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit that gets the order.</param>
/// <param name="Type">The type of order.</param>
public sealed record StandingOrderRequest(UnitId Unit, StandingOrderType Type)
{
    /// <summary>The hex that the order goes to.</summary>
    /// <remarks>
    /// <para>Purpose: A march destination or a defend post. A defend order with no post keeps the unit where it stands.</para>
    /// <para>When to use: For march and defend orders.</para>
    /// <para>Expected outcome: A hex, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Target { get; init; }

    /// <summary>The unit that a pursue order follows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the enemy unit.</para>
    /// <para>When to use: For pursue orders.</para>
    /// <para>Expected outcome: A unit ID, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? TargetUnit { get; init; }

    /// <summary>How far from its origin a pursuit may go.</summary>
    /// <remarks>
    /// <para>Purpose: The pursuit ends in TargetOutOfRange when the target is farther than this from where the unit started.</para>
    /// <para>When to use: For pursue orders.</para>
    /// <para>Expected outcome: A number of hexes, or null for no limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? MaxDistance { get; init; }

    /// <summary>Whether a march goes around enemies.</summary>
    /// <remarks>
    /// <para>Purpose: When null, the default for the owner applies.</para>
    /// <para>When to use: For march orders.</para>
    /// <para>Expected outcome: True, false or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? AvoidsEnemies { get; init; }

    /// <summary>Whether a march fires at the nearest enemy on the way.</summary>
    /// <remarks>
    /// <para>Purpose: Only a march reads it. Null means false, as in the reference.</para>
    /// <para>When to use: For march orders.</para>
    /// <para>Expected outcome: True, false or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? EngagesEnRoute { get; init; }

    /// <summary>The waypoints of a patrol.</summary>
    /// <remarks>
    /// <para>Purpose: The unit visits them in order and starts again after the last.</para>
    /// <para>When to use: For patrol orders.</para>
    /// <para>Expected outcome: At least two hexes for a patrol.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Waypoints { get; init; } = [];

    /// <summary>The number of waypoints the requester wrote, when some of them are not places.</summary>
    /// <remarks>
    /// <para>Purpose: A model may write a patrol with a waypoint that names no hex. The count is what the two-waypoint rule reads, and <see cref="UnplacedWaypoint"/> says where the first such waypoint stands.</para>
    /// <para>When to use: For patrol requests read from a model's reply. A request made from cells leaves it null.</para>
    /// <para>Expected outcome: The count, or null for the length of <see cref="Waypoints"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? WaypointCount { get; init; }

    /// <summary>The place, counting from 0, of the first waypoint that names no hex.</summary>
    /// <remarks>
    /// <para>Purpose: The cells of <see cref="Waypoints"/> stop before this place, so the checks of the waypoints before it still come first.</para>
    /// <para>When to use: For patrol requests read from a model's reply.</para>
    /// <para>Expected outcome: A place, or null when every waypoint is a hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? UnplacedWaypoint { get; init; }
}
