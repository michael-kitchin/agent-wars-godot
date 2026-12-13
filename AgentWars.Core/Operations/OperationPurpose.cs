namespace AgentWars.Core.Operations;

/// <summary>Why a sea operation was launched.</summary>
/// <remarks>
/// <para>Purpose: A raid takes one city for its own sake, and a campaign lift ships the ground units that cannot walk to the campaign.</para>
/// <para>When to use: When an operation picks its slot, its landing hexes and its briefing words.</para>
/// <para>Expected outcome: <c>Raid</c> or <c>Campaign</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationPurpose
{
    /// <summary>The operation takes one city for its own sake.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the operation takes one city for its own sake</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Raid,

    /// <summary>The operation ships ground units to the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the operation ships ground units to the campaign</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Campaign,
}
