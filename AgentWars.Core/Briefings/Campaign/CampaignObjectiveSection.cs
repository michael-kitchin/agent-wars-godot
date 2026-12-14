using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Campaign;

/// <summary>Writes the Campaign Objective section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsCampaign.ts</c>: the campaign's target, its approach, its staging hex and phase, the home defenders and the last-enemy reminder.</para>
/// <para>When to use: Once for each briefing of a seat that has a campaign plan.</para>
/// <para>Expected outcome: The section text with a first level heading.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignObjectiveSection
{
    /// <summary>Finds the seat that holds a campaign target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignTargetHolderSeatId</c>. An explored hex has the controller on record. An unexplored one belongs to the only active enemy whose home holds it.</para>
    /// <para>When to use: By the section and the pact check.</para>
    /// <para>Expected outcome: The seat, or null when nobody is known to hold it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="target">The target hex.</param>
    public static SeatId? HolderOf(CommanderView view, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.Perspective.Explored.Contains(target))
        {
            return view.State.Control.TryGetValue(target, out Owner holder) ? holder.Seat : null;
        }

        SeatId[] homes = [.. view.State.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive && seat.Home.Hexes.Contains(target)).Select(seat => seat.Id)];
        return homes.Length == 1 ? homes[0] : null;
    }

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's lines in order.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="plan">The campaign plan.</param>
    public static string Build(CommanderView view, CampaignPlan plan)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(plan);
        MatchState state = view.State;
        Campaigns.Campaign objective = plan.Objective;
        string target = view.Codes.Code(objective.Target);
        int urban = state.Infrastructure.GetValueOrDefault(objective.Target).UrbanCells;
        SeatId? holder = HolderOf(view, objective.Target);
        string? owner = holder is { } holderId ? state.Seats.FirstOrDefault(seat => seat.Id == holderId)?.Home.DisplayName : null;
        string cityNoun = owner is not null ? $"a {owner} city" : "an enemy city";
        string chooser = objective.Source == CampaignSource.Commander ? "You chose" : "The engine chose";
        List<string> lines =
        [
            HeadingText.TopLevel(SectionHeadings.CampaignObjective),
            string.Empty,
            string.Create(CultureInfo.InvariantCulture, $"- Target: {target}, {cityNoun} with {urban} {(urban == 1 ? "city cell" : "city cells")} and {FortificationPhrase(view, objective.Target)}. {chooser} it on turn {objective.ChosenTurn}."),
        ];
        if (owner is not null && holder is { } partner && CampaignPactPartners.PartnersOf(state, view.Seat).Contains(partner))
        {
            lines.Add($"- Agreement: you have an active pact with {owner}, which holds {target}. Marching on {target} breaks that pact.");
        }

        AddApproach(lines, view, plan, target);
        if (!plan.Defenders.IsDefaultOrEmpty)
        {
            string threatNoun = plan.HomeThreatCount == 1 ? "enemy ground unit is" : "enemy ground units are";
            string capSentence = plan.HomeDefenseCapped ? " At most half your ground units stay home." : string.Empty;
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"- Home defenders: {string.Join(", ", plan.Defenders.Select(Storage.StoredText.Of))}. {plan.HomeThreatCount} {threatNoun} within {CampaignRules.HomeDefenseRadius} hexes of your units at home, so these units stay home.{capSentence}"));
        }

        if (LastEnemyBullet(view) is { } lastEnemy)
        {
            lines.Add(lastEnemy);
        }

        return string.Join('\n', lines);
    }

    private static void AddApproach(List<string> lines, CommanderView view, CampaignPlan plan, string target)
    {
        Campaigns.Campaign objective = plan.Objective;
        if (objective.ApproachOrLand == CampaignApproach.Sea)
        {
            lines.Add($"- Approach: by sea. Fewer than half your ground units can reach {target} by land, so the engine sails the campaign there in campaign lifts. Active Operations shows the lift.");
        }
        else if (objective.Staging is not { } stagingCell)
        {
            lines.Add($"- Staging hex: none. No hex you control is far enough from {target}, so campaign units march on it directly.");
            lines.Add($"- Phase: assault. There is no staging hex, so the assault continues until {target} is taken.");
        }
        else
        {
            string staging = view.Codes.Code(stagingCell);
            lines.Add($"- Staging hex: {staging}.");
            if (objective.Phase == CampaignPhase.Assemble)
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"- Phase: assemble. {plan.MassedCount} of {plan.Threshold} ground units {(plan.MassedCount == 1 ? "is" : "are")} within {CampaignRules.MassRadius} hexes of {staging}. The assault starts when {plan.Threshold} are."));
            }
            else
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"- Phase: assault. {plan.MassedCount} {(plan.MassedCount == 1 ? "ground unit is" : "ground units are")} within {CampaignRules.MassRadius} hexes of {staging} or {target}. The campaign falls back to assemble below {(int)Math.Ceiling(plan.Threshold / 2.0)}."));
            }
        }
    }

    private static string? LastEnemyBullet(CommanderView view)
    {
        MatchSeat[] enemies = [.. view.State.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive)];
        string? name = enemies.Length == 1 ? enemies[0].Home.DisplayName : null;
        if (view.State.Settings.Victory.Rule == VictoryRule.MostCityHexesAtTurnLimit || string.IsNullOrEmpty(name))
        {
            return null;
        }

        return string.Create(CultureInfo.InvariantCulture, $"- Last enemy: {name} is the only side left. Only knocking it out wins, by taking its home's cities or every city it holds. A city outside its home helps only as a step toward it. A \"campaignTarget\" you name may be up to {CampaignRules.ReachLimitSteps} land steps away, or {CampaignSeaConstants.SeaReachLimitSteps} steps by sea.");
    }

    private static string FortificationPhrase(CommanderView view, HexCell target)
    {
        int fortified = view.Perspective.Explored.Contains(target) ? Math.Max(0, Fortifications.FortifiedCount(view.State, target)) : 0;
        return fortified == 0 ? "no known fortifications" : fortified == 1 ? "1 known fortified cell" : string.Create(CultureInfo.InvariantCulture, $"{fortified} known fortified cells");
    }
}
