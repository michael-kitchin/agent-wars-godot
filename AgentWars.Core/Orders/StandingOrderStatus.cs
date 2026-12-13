namespace AgentWars.Core.Orders;

/// <summary>How a standing order is going.</summary>
/// <remarks>
/// <para>Purpose: Tells a seat what its unit is doing under the order.</para>
/// <para>When to use: In a standing order.</para>
/// <para>Expected outcome: One of seven values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum StandingOrderStatus
{
    /// <summary>On the way.</summary>
    /// <remarks>
    /// <para>Purpose: The unit is moving along its route.</para>
    /// <para>When to use: As the status of a march.</para>
    /// <para>Expected outcome: The unit moves again next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    EnRoute,

    /// <summary>At its post.</summary>
    /// <remarks>
    /// <para>Purpose: The unit is at its post or destination.</para>
    /// <para>When to use: As the status of a defend order or a finished march.</para>
    /// <para>Expected outcome: The unit stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Holding,

    /// <summary>Patrolling.</summary>
    /// <remarks>
    /// <para>Purpose: The unit is moving between waypoints.</para>
    /// <para>When to use: As the status of a patrol.</para>
    /// <para>Expected outcome: The unit moves again next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Patrolling,

    /// <summary>Closing on a target.</summary>
    /// <remarks>
    /// <para>Purpose: The unit is moving toward the unit it pursues.</para>
    /// <para>When to use: As the status of a pursuit.</para>
    /// <para>Expected outcome: The unit moves again next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Closing,

    /// <summary>Blocked.</summary>
    /// <remarks>
    /// <para>Purpose: The unit cannot go on, for example because no route exists.</para>
    /// <para>When to use: When a route fails.</para>
    /// <para>Expected outcome: The order is ended or waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Blocked,

    /// <summary>In contact.</summary>
    /// <remarks>
    /// <para>Purpose: The unit met an enemy under the order.</para>
    /// <para>When to use: When a unit meets an enemy.</para>
    /// <para>Expected outcome: The seat can give new orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Contact,

    /// <summary>Target out of range.</summary>
    /// <remarks>
    /// <para>Purpose: The pursued unit is out of sight or too far away.</para>
    /// <para>When to use: When a pursuit cannot continue.</para>
    /// <para>Expected outcome: The order ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TargetOutOfRange,
}
