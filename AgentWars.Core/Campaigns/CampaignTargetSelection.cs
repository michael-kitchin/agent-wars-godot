namespace AgentWars.Core.Campaigns;

/// <summary>The limits of choosing a campaign target.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class CampaignTargetSelection
{
    /// <summary>The most land steps that a city may be from half the ground units to count as reachable by land</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLandSteps = 12;
}
