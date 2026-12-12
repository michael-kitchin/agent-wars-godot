namespace AgentWars.Core.Orders;

/// <summary>The kinds of standing order.</summary>
/// <remarks>
/// <para>Purpose: A unit keeps a standing order from turn to turn until it is cancelled or ends.</para>
/// <para>When to use: In a standing order.</para>
/// <para>Expected outcome: One of five values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum StandingOrderType
{
    /// <summary>Defend a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Holds a post and engages enemies that come within range.</para>
    /// <para>When to use: As the type of an order.</para>
    /// <para>Expected outcome: The unit stays on or returns to its post.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Defend,

    /// <summary>March to a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Moves along a route over several turns.</para>
    /// <para>When to use: As the type of an order.</para>
    /// <para>Expected outcome: The unit reaches its destination or is blocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    March,

    /// <summary>Pursue a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Follows a chosen enemy unit.</para>
    /// <para>When to use: As the type of an order.</para>
    /// <para>Expected outcome: The unit closes with its target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Pursue,

    /// <summary>Patrol waypoints.</summary>
    /// <remarks>
    /// <para>Purpose: Visits waypoints in turn and engages enemies on the way.</para>
    /// <para>When to use: As the type of an order.</para>
    /// <para>Expected outcome: The unit cycles through its waypoints.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Patrol,

    /// <summary>Hold fire.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the unit from shooting on its own.</para>
    /// <para>When to use: As the type of an order.</para>
    /// <para>Expected outcome: The unit does not fire without an order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HoldFire,
}
