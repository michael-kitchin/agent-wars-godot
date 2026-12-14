namespace AgentWars.Core.Operations;

/// <summary>The share of ground units a lift may use</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SeaLiftGroundShare</c>.</para>
/// <para>When to use: Made by <see cref="SeaOperationCandidates"/> and read by the launch.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HasCampaignPlan">Whether the seat has a campaign plan.</param>
/// <param name="CampaignShare">The posture's lift share, if any.</param>
/// <param name="ReserveForCampaignLift">Whether raids leave room for a campaign lift.</param>
public sealed record SeaLiftGroundShare(
    bool HasCampaignPlan,
    double? CampaignShare,
    bool ReserveForCampaignLift);
