using AgentWars.Core.Geometry;

namespace AgentWars.Core.Campaigns;

/// <summary>The target, the staging hex and the phase of a ground campaign, kept between consultations.</summary>
/// <remarks>
/// <para>Purpose: One campaign for each commander, replaced once for each strategic consultation.</para>
/// <para>When to use: By the campaign plan, the briefing, the reply parser and the match file.</para>
/// <para>Expected outcome: A target that is still an enemy city the force can reach.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record Campaign
{
    /// <summary>The enemy city that the campaign takes.</summary>
    /// <remarks>
    /// <para>Purpose: Scoring, the briefing and the override echo check read it.</para>
    /// <para>When to use: When a campaign is scored or briefed.</para>
    /// <para>Expected outcome: A candidate city, or a commander target that was a candidate when it was stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>Where the ground units gather before the assault.</summary>
    /// <remarks>
    /// <para>Purpose: The assemble waypoint and the mass check read it.</para>
    /// <para>When to use: When the force assembles.</para>
    /// <para>Expected outcome: A controlled land hex at least two land steps from the target, or null when none qualifies and the campaign attacks directly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Staging { get; init; }

    /// <summary>Whether the force is gathering or attacking.</summary>
    /// <remarks>
    /// <para>Purpose: The waypoint and the ready consultation read it.</para>
    /// <para>When to use: When the campaign advances.</para>
    /// <para>Expected outcome: <c>Assemble</c> or <c>Assault</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CampaignPhase Phase { get; init; }

    /// <summary>Who picked the current target.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing sentence on the chooser reads it.</para>
    /// <para>When to use: When the campaign is briefed.</para>
    /// <para>Expected outcome: <c>Engine</c> or <c>Commander</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CampaignSource Source { get; init; }

    /// <summary>The turn on which the current target was picked.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing target bullet reads it.</para>
    /// <para>When to use: When the campaign is briefed.</para>
    /// <para>Expected outcome: The consultation turn that stored this target. An echo does not change it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int ChosenTurn { get; init; }

    /// <summary>How the force reaches the target.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing, the posture report, the keep rule and the expiry rule read it.</para>
    /// <para>When to use: When the approach matters.</para>
    /// <para>Expected outcome: Null means a land campaign, which is what every earlier save holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CampaignApproach? Approach { get; init; }

    /// <summary>The turn on which the last campaign lift for this target launched.</summary>
    /// <remarks>
    /// <para>Purpose: The expiry rule counts the wait from it.</para>
    /// <para>When to use: When a campaign lift launches or the expiry is checked.</para>
    /// <para>Expected outcome: A turn number, or null until a lift launches. A new target starts without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? LiftLaunchedTurn { get; init; }

    /// <summary>The turn on which the commander last cancelled a campaign lift for this target.</summary>
    /// <remarks>
    /// <para>Purpose: The lift launch reads it to respect the cancel for a fixed number of turns.</para>
    /// <para>When to use: When a lift launch is considered.</para>
    /// <para>Expected outcome: A turn number, or null until the commander cancels. A new target starts without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? LiftCancelledTurn { get; init; }

    /// <summary>A sea target that the engine dropped and will not pick again for a while.</summary>
    /// <remarks>
    /// <para>Purpose: Target choice leaves the city out while the skip is active.</para>
    /// <para>When to use: When a target is chosen.</para>
    /// <para>Expected outcome: The dropped city with its turn, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CampaignSkip? Skipped { get; init; }

    /// <summary>Whether the engine chose this target from the nearest ground unit.</summary>
    /// <remarks>
    /// <para>Purpose: The keep rule and the force steps measure such a target from the nearest unit, so it is not dropped on the next turn that half the force can reach some other city.</para>
    /// <para>When to use: When the keep rule runs.</para>
    /// <para>Expected outcome: True only on an engine target chosen on a turn with no city in reach of half the force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NearestUnitReach { get; init; }

    /// <summary>Reads the approach of the campaign with its default.</summary>
    /// <remarks>
    /// <para>Purpose: Every reader applies the same default for a row stored without an approach.</para>
    /// <para>When to use: Wherever code branches on how the force reaches the target.</para>
    /// <para>Expected outcome: <c>Land</c> when no approach is stored, otherwise the stored approach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CampaignApproach ApproachOrLand => Approach ?? CampaignApproach.Land;
}
