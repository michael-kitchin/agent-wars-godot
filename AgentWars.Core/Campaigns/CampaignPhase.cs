namespace AgentWars.Core.Campaigns;

/// <summary>Whether the ground units of a campaign are gathering or attacking.</summary>
/// <remarks>
/// <para>Purpose: Names the two stored phases without stringly typed checks.</para>
/// <para>When to use: When a campaign is stored, read or briefed.</para>
/// <para>Expected outcome: <c>Assemble</c> while gathering and <c>Assault</c> while attacking.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CampaignPhase
{
    /// <summary>The ground units gather at the staging hex.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the ground units gather at the staging hex</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Assemble,

    /// <summary>The ground units attack the target.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the ground units attack the target</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Assault,
}
