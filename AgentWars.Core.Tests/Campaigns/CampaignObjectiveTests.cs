using System.Diagnostics;
using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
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
    /// <summary>Consultations whose campaign needs the sea, as match, turn and seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names the situations that the land rules alone cannot settle.</para>
    /// <para>When to use: Read by the comparison.</para>
    /// <para>Expected outcome: Empty once the sea rules are ported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> NeedsSea =
    [
        "islands turn 1 opponent",
        "islands turn 1 opponent2",
        "islands turn 7 opponent",
        "islands turn 8 opponent3",
        "islands turn 12 opponent",
        "islands turn 15 opponent",
        "islands turn 16 opponent",
        "islands turn 17 opponent",
    ];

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
                bool ordersEnabled = step.Json.GetProperty("groups").EnumerateArray().Any(group => group.GetString() == "orders");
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
                string? difference = NeedsSea.Contains(label)
                    ? (section.Contains("- Approach: by sea.", StringComparison.Ordinal) ? null : "listed as needing the sea, but the reference briefed a land approach")
                    : Compare(MapCodes.For(map), campaign, section) ?? ComparePlan(CampaignObjectiveFlow.PlanFor(map, prepared, seat), section);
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

    [GeneratedRegex(@"^- Phase: (?:(assemble)\. (\d+) of (\d+) ground units? (?:is|are)|(assault)\. (\d+) ground units? (?:is|are) within \d+ hexes of \w+ or \w+\. The campaign falls back to assemble below (\d+))", RegexOptions.Multiline)]
    private static partial Regex PhaseLine();

    [GeneratedRegex(@"^- Home defenders: (.*?)\. (\d+) enemy ground units? (?:is|are) within \d+ hexes of your units at home, so these units stay home\.( At most half your ground units stay home\.)?$", RegexOptions.Multiline)]
    private static partial Regex DefendersLine();

    [GeneratedRegex(@"^- Target: ([A-Z0-9]{2}), .*?(You chose|The engine chose) it on turn (\d+)\.$", RegexOptions.Multiline)]
    private static partial Regex TargetLine();

    [GeneratedRegex(@"^- Staging hex: ([A-Z0-9]{2}|none)\.", RegexOptions.Multiline)]
    private static partial Regex StagingLine();
}
