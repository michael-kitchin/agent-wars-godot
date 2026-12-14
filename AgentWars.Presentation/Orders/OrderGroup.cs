namespace AgentWars.Presentation.Orders;

/// <summary>One of the four groups of the Orders tab.</summary>
/// <remarks>
/// <para>Purpose: Every queued order that Ready will submit is listed in exactly one group.</para>
/// <para>When to use: By <see cref="OrderRows"/> and the Orders tab.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OrderGroup
{
    /// <summary>Standing marches and ferry drafts.</summary>
    /// <remarks>
    /// <para>Purpose: The Movement group.</para>
    /// <para>When to use: For marches and ferries.</para>
    /// <para>Expected outcome: Rows with a target code and a distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Movement,

    /// <summary>Ranged attack drafts.</summary>
    /// <remarks>
    /// <para>Purpose: The Ranged attacks group.</para>
    /// <para>When to use: For ranged attacks.</para>
    /// <para>Expected outcome: Rows with a target code and a distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RangedAttacks,

    /// <summary>Air strike and air drop drafts.</summary>
    /// <remarks>
    /// <para>Purpose: The Air strikes group. An air drop is a row here, and its detail ends with Air drop.</para>
    /// <para>When to use: For strikes and drops.</para>
    /// <para>Expected outcome: Rows with a target code, a distance and a note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirStrikes,

    /// <summary>Missile launch drafts.</summary>
    /// <remarks>
    /// <para>Purpose: The Missile launches group.</para>
    /// <para>When to use: For launches.</para>
    /// <para>Expected outcome: Rows with a target code and a distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MissileLaunches,
}
