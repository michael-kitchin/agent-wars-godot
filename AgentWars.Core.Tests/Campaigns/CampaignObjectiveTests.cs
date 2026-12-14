using System.Diagnostics;
using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>Compares the campaigns the port resolves with the ones the reference briefed.</summary>
/// <remarks>
/// <para>Purpose: Proves the target, the staging hex, the phase, who chose it and when, from the exported situations.</para>
/// <para>When to use: Part of the campaign tests.</para>
/// <para>Expected outcome: Every consultation that briefed a campaign gets the same one. A quiet follow-up briefing leaves the section out, so a missing section proves nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class CampaignObjectiveTests
{
    /// <summary>Resolves the campaign of every consultation and compares it with the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: The stored campaign before the consultation is read from the exported tables, so the comparison covers both the choice and the keeping of a target.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: 91 briefed campaigns match, and 49 briefings leave the section out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryBriefedCampaignIsTheReferences()
    {
        List<string> differences = [];
        int briefed = 0;
        int none = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                bool ordersEnabled = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step))).OrdersEnabled;
                string label = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                MatchState prepared = ConsultPreparation.Prepare(map, state, seat, ordersEnabled);
                Campaign? campaign = prepared.Seats.First(candidate => candidate.Id == seat).Memory.Campaign;
                string? section = ExportedConsultations.Section(ExportedConsultations.PromptMessage(step, 2), "## Campaign Objective");
                if (section is null)
                {
                    none++;
                    continue;
                }

                briefed++;
                string? difference = Compare(MapCodes.For(map), campaign, section) ?? ComparePlan(CampaignObjectiveFlow.PlanFor(map, prepared, seat), section);
                if (difference is not null)
                {
                    differences.Add($"{label}: {difference}");
                }
            }
        }

        Assert.Equal(91, briefed);
        Assert.Equal(49, none);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }

    /// <summary>Compares the port's campaign with the target, approach, staging and phase lines of the reference's briefing section.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the first field on which the resolved campaign differs from the section the reference wrote.</para>
    /// <para>When to use: Called once for each briefed consultation.</para>
    /// <para>Expected outcome: Null when every field agrees, otherwise a sentence that names the field and both values. A sea approach stops after the approach check, because the briefing has no staging line for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The two-letter codes of the map's hexes.</param>
    /// <param name="campaign">The campaign the port holds before the consultation, or null.</param>
    /// <param name="section">The text of the Campaign Objective section.</param>
    private static string? Compare(MapCodes codes, Campaign? campaign, string section)
    {
        if (campaign is null)
        {
            return "the port holds no campaign";
        }

        Match target = TargetLine().Match(section);
        if (!target.Success)
        {
            return "the target line is missing";
        }

        string mine = $"{codes.Code(campaign.Target)} {(campaign.Source == CampaignSource.Commander ? "You chose" : "The engine chose")} {campaign.ChosenTurn}";
        string wanted = $"{target.Groups[1].Value} {target.Groups[2].Value} {target.Groups[3].Value}";
        if (!string.Equals(mine, wanted, StringComparison.Ordinal))
        {
            return $"target [{mine}] but wanted [{wanted}]";
        }

        bool sea = section.Contains("- Approach: by sea.", StringComparison.Ordinal);
        if (sea != (campaign.ApproachOrLand == CampaignApproach.Sea))
        {
            return $"approach sea={sea} but the port holds {campaign.ApproachOrLand}";
        }

        if (sea)
        {
            return null;
        }

        Match staging = StagingLine().Match(section);
        string stagingWanted = staging.Success ? staging.Groups[1].Value : "?";
        string stagingMine = campaign.Staging is { } cell ? codes.Code(cell) : "none";
        if (!string.Equals(stagingMine, stagingWanted, StringComparison.Ordinal))
        {
            return $"staging [{stagingMine}] but wanted [{stagingWanted}]";
        }

        string phaseWanted = section.Contains("- Phase: assemble.", StringComparison.Ordinal) ? "assemble" : section.Contains("- Phase: assault.", StringComparison.Ordinal) ? "assault" : "?";
        string phaseMine = campaign.Phase == CampaignPhase.Assemble ? "assemble" : "assault";
        return string.Equals(phaseMine, phaseWanted, StringComparison.Ordinal) ? null : $"phase [{phaseMine}] but wanted [{phaseWanted}]";
    }

    /// <summary>Compares the port's plan with the phase and home defenders lines of the briefing section.</summary>
    /// <remarks>
    /// <para>Purpose: The phase counts and the home defenders come from the plan, not from the stored campaign, so they are checked apart from <see cref="Compare"/>.</para>
    /// <para>When to use: Called once for each briefed consultation.</para>
    /// <para>Expected outcome: Null when the phase counts (checked only when a staging hex exists) and the defenders agree, otherwise a sentence that names the difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The plan the port builds for the seat, or null.</param>
    /// <param name="section">The text of the Campaign Objective section.</param>
    private static string? ComparePlan(CampaignPlan? plan, string section)
    {
        if (plan is null)
        {
            return "the port builds no plan";
        }

        Match phase = PhaseLine().Match(section);
        string mine = plan.Objective.Phase == CampaignPhase.Assemble ? $"assemble {plan.MassedCount} {plan.Threshold}" : $"assault {plan.MassedCount} {(int)Math.Ceiling(plan.Threshold / 2.0)}";
        string wanted = !phase.Success ? "none"
            : phase.Groups[1].Success ? $"assemble {phase.Groups[2].Value} {phase.Groups[3].Value}"
            : $"assault {phase.Groups[5].Value} {phase.Groups[6].Value}";
        if (plan.Objective.Staging is not null && !string.Equals(mine, wanted, StringComparison.Ordinal))
        {
            return $"plan [{mine}] but wanted [{wanted}]";
        }

        Match defenders = DefendersLine().Match(section);
        string defendersMine = plan.Defenders.IsEmpty ? "none" : $"{string.Join(", ", plan.Defenders)} {plan.HomeThreatCount} {(plan.HomeDefenseCapped ? "capped" : "free")}";
        string defendersWanted = defenders.Success ? $"{defenders.Groups[1].Value} {defenders.Groups[2].Value} {(defenders.Groups[3].Success ? "capped" : "free")}" : "none";
        return string.Equals(defendersMine, defendersWanted, StringComparison.Ordinal) ? null : $"defenders [{defendersMine}] but wanted [{defendersWanted}]";
    }

    /// <summary>Matches the phase line of a campaign section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the massed and threshold counts of an assemble phase, or the counts of an assault phase.</para>
    /// <para>When to use: Used by <see cref="ComparePlan"/>.</para>
    /// <para>Expected outcome: Groups 1 to 3 hold the assemble case and groups 4 to 6 the assault case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^- Phase: (?:(assemble)\. (\d+) of (\d+) ground units? (?:is|are)|(assault)\. (\d+) ground units? (?:is|are) within \d+ hexes of \w+ or \w+\. The campaign falls back to assemble below (\d+))", RegexOptions.Multiline)]
    private static partial Regex PhaseLine();

    /// <summary>Matches the home defenders line of a campaign section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the defenders, the count of enemy ground units near home, and the half cap note.</para>
    /// <para>When to use: Used by <see cref="ComparePlan"/>.</para>
    /// <para>Expected outcome: Group 1 is the defender list, group 2 the enemy count, and group 3 is set when the half cap applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^- Home defenders: (.*?)\. (\d+) enemy ground units? (?:is|are) within \d+ hexes of your units at home, so these units stay home\.( At most half your ground units stay home\.)?$", RegexOptions.Multiline)]
    private static partial Regex DefendersLine();

    /// <summary>Matches the target line of a campaign section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the target's code, who chose it and the turn it was chosen.</para>
    /// <para>When to use: Used by <see cref="Compare"/>.</para>
    /// <para>Expected outcome: Group 1 is the hex code, group 2 is <c>You chose</c> or <c>The engine chose</c>, and group 3 is the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^- Target: ([A-Z0-9]{2}), .*?(You chose|The engine chose) it on turn (\d+)\.$", RegexOptions.Multiline)]
    private static partial Regex TargetLine();

    /// <summary>Matches the staging hex line of a campaign section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the staging hex's code, or <c>none</c>.</para>
    /// <para>When to use: Used by <see cref="Compare"/> for a land approach.</para>
    /// <para>Expected outcome: Group 1 is the code or <c>none</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^- Staging hex: ([A-Z0-9]{2}|none)\.", RegexOptions.Multiline)]
    private static partial Regex StagingLine();
}
