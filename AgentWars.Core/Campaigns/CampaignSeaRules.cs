using AgentWars.Core.Logging;

namespace AgentWars.Core.Campaigns;

/// <summary>The rules of a campaign that sails.</summary>
/// <remarks>
/// <para>Purpose: Ports the parts of <c>campaignSeaRules.ts</c> that decide whether a sea target has expired, which approach a target needs and which target to skip.</para>
/// <para>When to use: When a campaign objective is resolved.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class CampaignSeaRules
{
    /// <summary>Tells whether a sea target waited too long for its lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignSeaTargetExpired</c>.</para>
    /// <para>When to use: When a stored campaign is resolved.</para>
    /// <para>Expected outcome: True when the approach is sea, the target is not reachable by land, no lift runs and more than <see cref="CampaignSeaConstants.SeaLaunchWaitTurns"/> turns passed since the launch, or since the choice when none launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="objective">The stored campaign.</param>
    /// <param name="turnNumber">The turn now.</param>
    /// <param name="landReachable">Whether the force can reach the target by land.</param>
    /// <param name="liftRunning">Whether a campaign lift is under way.</param>
    public static bool TargetExpired(Campaign objective, int turnNumber, bool landReachable, bool liftRunning)
    {
        ArgumentNullException.ThrowIfNull(objective);
        return objective.Approach == CampaignApproach.Sea
            && !landReachable
            && !liftRunning
            && turnNumber - (objective.LiftLaunchedTurn ?? objective.ChosenTurn) > CampaignSeaConstants.SeaLaunchWaitTurns;
    }

    /// <summary>Tells which approach a target needs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignApproachFor</c>: sea when a sea route is known and the land steps are missing or beyond the reach limit.</para>
    /// <para>When to use: When a campaign is chosen or kept.</para>
    /// <para>Expected outcome: Land or sea.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="landSteps">The land steps, if any.</param>
    /// <param name="seaSteps">The sea steps, if any.</param>
    public static CampaignApproach ApproachFor(int? landSteps, int? seaSteps) =>
        seaSteps is not null && (landSteps is null || landSteps > CampaignRules.ReachLimitSteps) ? CampaignApproach.Sea : CampaignApproach.Land;

    /// <summary>Finds the target to leave out of this turn's choice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignSkipFor</c>: an expired sea target is skipped from now, and a skip stored earlier lasts while it is active.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The skip, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored campaign, or null.</param>
    /// <param name="turnNumber">The turn now.</param>
    /// <param name="storedLandReachable">Whether the force can reach the stored target by land.</param>
    /// <param name="liftRunning">Whether a campaign lift is under way.</param>
    public static CampaignSkip? SkipFor(Campaign? stored, int turnNumber, bool storedLandReachable, bool liftRunning)
    {
        GameLog.Trace("Looking for a campaign target to skip on turn {0}", turnNumber);
        if (stored is null)
        {
            return null;
        }

        return TargetExpired(stored, turnNumber, storedLandReachable, liftRunning) ? new CampaignSkip(stored.Target, turnNumber) : ActiveSkip(stored, turnNumber);
    }

    /// <summary>Gives the skip that is still in force.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>activeCampaignSkip</c>.</para>
    /// <para>When to use: When a target is chosen or overridden.</para>
    /// <para>Expected outcome: The stored skip while fewer than <see cref="CampaignSeaConstants.SeaSkipTurns"/> turns have passed, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored campaign, or null.</param>
    /// <param name="turnNumber">The turn now.</param>
    public static CampaignSkip? ActiveSkip(Campaign? stored, int turnNumber) =>
        stored?.Skipped is { } skip && turnNumber - skip.Turn < CampaignSeaConstants.SeaSkipTurns ? skip : null;
}
