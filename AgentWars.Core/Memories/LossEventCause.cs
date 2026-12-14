namespace AgentWars.Core.Memories;

/// <summary>How a unit that a seat lost since its last consultation was killed.</summary>
/// <remarks>
/// <para>Purpose: Lets the briefing tell a loss to fire that the seat started from a loss to return fire or to melee.</para>
/// <para>When to use: When a loss event is stored or told to a commander.</para>
/// <para>Expected outcome: One of three causes, which the match file stores as <c>direct_fire</c>, <c>return_fire</c> and <c>melee_or_other</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LossEventCause
{
    /// <summary>The unit was killed by fire that another seat ordered.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the unit was killed by fire that another seat ordered</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    DirectFire,

    /// <summary>The unit was killed while it answered fire.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the unit was killed while it answered fire</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ReturnFire,

    /// <summary>The unit was killed in a melee or by any other cause.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the unit was killed in a melee or by any other cause</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MeleeOrOther,
}
