using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Operations;

namespace AgentWars.Core.Prompts;

/// <summary>The rules text of the campaign.</summary>
/// <remarks>
/// <para>Purpose: Teaches the campaign target, the phases and the lift.</para>
/// <para>When to use: Read by the strategic context.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignRuleText
{
    /// <summary>Writes the Campaign section.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how the engine picks and pursues a campaign target.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: A sub heading and its paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operationsEnabled">Whether operations are on</param>
    /// <param name="talk">What the wording about pacts depends on, or null for the wording of a match without agreements</param>
    public static string Build(bool operationsEnabled, TalkGates? talk = null)
    {
        GameLog.Trace("Writing the campaign rules, operations {0}", operationsEnabled);
        CultureInfo c = CultureInfo.InvariantCulture;
        string raidShare = operationsEnabled
            ? string.Create(c, $" While at least {OperationRules.MinGroundUnits} of your ground units that could sail cannot walk to the campaign, a new sea operation may use only half of your posture's lift share, counting your ground units already in other operations, so the rest stays free for campaign lifts.")
            : string.Empty;
        string choose = "To choose a different target, set \"campaignTarget\" to the hex code of an enemy city in your final JSON. Omit it to keep the target. Sending the current target does not restart its phase. The engine keeps your target until you take it, it stops being an enemy city, or no ground unit can reach it by land or by a campaign lift. An unknown or unreachable city is dropped."
            + (operationsEnabled ? " You may instead launch a land row of Operation Options; both do the same thing." : string.Empty)
            + PactSentences(talk);
        string[] paragraphs =
        [
            "The engine picks one enemy city for your ground units to take: the campaign target. The Campaign Objective section of the briefing names it, a staging hex near it, and the phase.",
            string.Create(c, $"In the assemble phase, campaign units march to the staging hex and hold there. When enough of them are within {CampaignRules.MassRadius} hexes of it, the phase becomes assault and they march on the target together. Units that arrive one at a time are destroyed one at a time."),
            string.Create(c, $"When enemy ground units are within {CampaignRules.HomeDefenseRadius} hexes of your ground units at home, the engine keeps one home unit per enemy unit as a home defender, nearest the enemy first, and never more than half your ground units. Home defenders stay out of the campaign. A unit within {CampaignRules.ContactRadius} hex of an enemy keeps fighting it."),
            "Campaign Orders, under Standing Order Status, lists each campaign unit whose standing order should change, and each home defender still marching on the campaign target or staging hex. Give each listed unit the order its row names. A campaign unit without a standing order has the campaign hex as its Suggested Destination.",
            "Best Options lists advance rows for campaign units. An advance row is a one-step move toward the campaign hex. Copy it into explicit_move like an approach row.",
            string.Create(c, $"A city that fewer than half your ground units can reach within {CampaignTargetSelection.MaxLandSteps} land steps can still be the target when a campaign lift can carry them there. Its distance is the march to a port you hold, the sailing turns, and {CampaignSeaConstants.SeaStepPenalty} turns for loading and landing. The engine gathers the ground units that cannot walk to the campaign at a port and sails them as a campaign lift. A lift carries at most your posture's lift share of your ground units, and it sails only with at least {CampaignSeaConstants.LiftForceRatio} times the enemy units in sight within {LiftRules.ObjectiveClearRadius} hexes of the target and those that can reach it within {CampaignSeaConstants.LiftReinforcerWindowTurns} turns or before the lift lands, whichever is sooner, less your ground units already near it. Each later lift lands beside the target or on a hex you hold near it, so a landing is reinforced lift by lift. A target that waits {CampaignSeaConstants.SeaLaunchWaitTurns} turns with no campaign lift is dropped, and the engine does not pick it again for {CampaignSeaConstants.SeaSkipTurns} turns.{raidShare}"),
            choose,
        ];
        return $"{HeadingText.Sub(SectionHeadings.Campaign)}\n\n{string.Join("\n\n", paragraphs)}";
    }

    /// <summary>Writes the sentences that say what the engine does about pact partners.</summary>
    /// <remarks>
    /// <para>Purpose: The engine never picks the city of a side with which the seat has a pact, and drops such a target once the seat records one.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The sentences, or an empty text while agreements are not in play or no pact kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="talk">The gates of the seat, or null.</param>
    private static string PactSentences(TalkGates? talk) => talk is { AgreementsEnabled: true, PactKinds.Length: > 0 }
        ? $" The engine never picks a city held by a side you have an active {string.Join(" or ", talk.PactKinds.Select(AgreementNames.Of))} agreement with, and it drops a target it picked itself once you record one with that city's holder. To attack such a side, name its city in \"campaignTarget\"."
        : string.Empty;
}
