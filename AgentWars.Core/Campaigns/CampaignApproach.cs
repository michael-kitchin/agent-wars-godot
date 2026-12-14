namespace AgentWars.Core.Campaigns;

/// <summary>How the force of a campaign reaches its target.</summary>
/// <remarks>
/// <para>Purpose: Tells a target that the ground units can walk to from one that the engine ships them to.</para>
/// <para>When to use: When a campaign is stored, briefed or kept.</para>
/// <para>Expected outcome: <c>Land</c> when ground units march to the target and <c>Sea</c> when the target is out of land reach.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CampaignApproach
{
    /// <summary>Ground units march to the target.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where ground units march to the target</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Land,

    /// <summary>The target is out of land reach and campaign lifts carry the force.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the target is out of land reach and campaign lifts carry the force</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Sea,
}
