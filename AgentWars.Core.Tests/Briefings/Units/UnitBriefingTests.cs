using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Units;

/// <summary>Compares the unit parts of the briefing to the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: The narrative, the unit status table, the unit attention bullets and the active callbacks table must match in every exported situation.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All 140 situations match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitBriefingTests
{
    [Fact]
    public void EveryExportedUnitSectionIsEqual()
    {
        int compared = 0;
        List<string> differences = [];
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                string? prompt = Enumerable.Range(0, step.Json.GetProperty("prompt").GetArrayLength())
                    .Select(position => ExportedConsultations.PromptMessage(step, position))
                    .FirstOrDefault(text => text.Contains("\n## Unit Status and Threats\n", StringComparison.Ordinal));
                if (prompt is null)
                {
                    continue;
                }

                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                bool ordersEnabled = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step))).OrdersEnabled;
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, ordersEnabled), seat);
                CampaignPlan? plan = ordersEnabled ? CampaignObjectiveFlow.PlanFor(workspace.View) : null;
                var rows = OptionRows.Collect(ActionIndex.For(workspace.View), plan);
                UnitBriefing mine = UnitBriefing.For(workspace, plan, rows, ordersEnabled);
                string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                compared++;
                Check(differences, where, "narrative", Between(prompt, "# Commander's Briefing\n\n", "\n\n## Unit Status and Threats"), mine.Narrative);
                Check(differences, where, "unit table", Between(prompt, "## Unit Status and Threats\n\n", "\n\n## Attention Flags"), mine.StatusTable);
                string flags = Between(prompt, "## Attention Flags\n\n", "\n\n## Operational Map");
                if (mine.AttentionBullets != "None." && !flags.StartsWith(mine.AttentionBullets, StringComparison.Ordinal))
                {
                    differences.Add($"{where} attention flags:\nwanted: {flags}\ngot:    {mine.AttentionBullets}");
                }

                Check(differences, where, "callbacks", ExportedConsultations.Section(prompt, "## Active Callbacks")!.Trim(), mine.ActiveCallbacks);
            }
        }

        Assert.Equal(140, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences: " + string.Join("; ", differences.Select(text => text.Split((char)10)[0])) + ". First:\n" + string.Join("\n=====\n", differences.Take(4)));
    }

    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal) + from.Length;
        int end = text.IndexOf(to, start, StringComparison.Ordinal);
        return text[start..(end < 0 ? text.Length : end)];
    }

    private static void Check(List<string> differences, string where, string part, string wanted, string mine)
    {
        if (!string.Equals(wanted, mine, StringComparison.Ordinal))
        {
            differences.Add($"{where} {part}:\n{FirstDifference(wanted, mine)}");
        }
    }

    private static string FirstDifference(string wanted, string mine)
    {
        string[] left = wanted.Split('\n');
        string[] right = mine.Split('\n');
        for (int index = 0; index < Math.Max(left.Length, right.Length); index++)
        {
            string a = index < left.Length ? left[index] : "(none)";
            string b = index < right.Length ? right[index] : "(none)";
            if (a != b)
            {
                return $"line {index}\nwanted: {a}\ngot:    {b}";
            }
        }

        return "same lines";
    }
}
