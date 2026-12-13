namespace AgentWars.Core.Losses;

/// <summary>Why a unit was lost, in the reference's six groups.</summary>
/// <remarks>
/// <para>Purpose: The reference groups a turn's losses by cause, and the commander's loss notes keep that grouping.</para>
/// <para>When to use: When losses are sorted, stored or written into a prompt.</para>
/// <para>Expected outcome: A member for each group, in the order the reference lists them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LossBucket
{
    /// <summary>A unit lost to direct ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: The group stored as "ranged".</para>
    /// <para>When to use: By the loss notes.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ranged,

    /// <summary>A unit lost in a melee.</summary>
    /// <remarks>
    /// <para>Purpose: The group stored as "melee".</para>
    /// <para>When to use: By the loss notes.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Melee,

    /// <summary>A unit lost to return fire, or an air striker shot down.</summary>
    /// <remarks>
    /// <para>Purpose: The group stored as "returnFire".</para>
    /// <para>When to use: By the loss notes.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ReturnFire,

    /// <summary>A unit lost to an air strike.</summary>
    /// <remarks>
    /// <para>Purpose: The group stored as "airStrike".</para>
    /// <para>When to use: By the loss notes.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirStrike,

    /// <summary>A unit lost to a missile strike.</summary>
    /// <remarks>
    /// <para>Purpose: The group stored as "missileStrike".</para>
    /// <para>When to use: By the loss notes.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MissileStrike,

    /// <summary>A unit lost for any other reason.</summary>
    /// <remarks>
    /// <para>Purpose: The group stored as "other".</para>
    /// <para>When to use: By the loss notes.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Other,
}
