namespace AgentWars.Core.Campaigns;

/// <summary>Who picked the target of a campaign.</summary>
/// <remarks>
/// <para>Purpose: Lets the briefing say whether the engine or the commander chose the city.</para>
/// <para>When to use: When a campaign is stored or briefed.</para>
/// <para>Expected outcome: <c>Engine</c> or <c>Commander</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CampaignSource
{
    /// <summary>The engine picked the target.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the engine picked the target</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Engine,

    /// <summary>The commander named the target in its reply.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the commander named the target in its reply</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Commander,
}
