using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Mercenaries;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Mercenaries;

/// <summary>Compares the mercenary section to the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: <c>## Mercenaries</c> with its sub-sections must match in every exported situation, and the section must be absent exactly when the port writes nothing.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All situations that have the section match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MercenariesBriefingTests
{
    /// <summary>Rebuilds each exported consultation that has a briefing and compares its Mercenaries section and attention bullets.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the mercenary section and the three treasury and hiring bullets of the attention flags against the reference's prompts, including the cases where the reference writes no section.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: More than 100 consultations are compared. Each section equals the exported one or is absent where the export has none, and each bullet the port writes appears in the exported Attention Flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedSectionIsEqual()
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
                string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                string? wanted = ExportedConsultations.Section(prompt, "## Mercenaries");
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step)));
                CampaignPlan? plan = ordersEnabled ? CampaignObjectiveFlow.PlanFor(workspace.View) : null;
                string text = HeadingText.ShiftHeadings(MercenariesBriefing.Build(workspace, flags.ProductionEnabled, plan?.Objective.Target), 1).Trim();
                string expected = wanted is null ? string.Empty : "## Mercenaries\n\n" + wanted.Trim('\n');
                compared++;
                string flagText = (ExportedConsultations.Section(prompt, "## Attention Flags") ?? string.Empty).Replace("\n  ", " ");
                TreasuryForecast forecast = TreasuryForecast.For(map, state, seat);
                string? runOut = flags.ProductionEnabled ? forecast.RunOutAttention() : null;
                string?[] bullets = [runOut, flags.ProductionEnabled ? forecast.HoardAttention(state, seat) : null, flags.ProductionEnabled && runOut is null ? MercenaryRaiseAttention.Build(workspace, plan?.Objective.Target).Text : null];
                foreach (string bullet in bullets.OfType<string>().Where(bullet => !flagText.Contains(bullet, StringComparison.Ordinal)))
                {
                    differences.Add($"{where} attention bullet:\nwanted in: {flagText}\ngot: {bullet}");
                }

                if (!string.Equals(expected, text, StringComparison.Ordinal))
                {
                    string[] left = expected.Split('\n');
                    string[] right = text.Split('\n');
                    int at = Enumerable.Range(0, Math.Max(left.Length, right.Length)).First(index => (index < left.Length ? left[index] : null) != (index < right.Length ? right[index] : null));
                    differences.Add($"{where}:\nline {at}\nwanted: {(at < left.Length ? left[at] : "(none)")}\ngot:    {(at < right.Length ? right[at] : "(none)")}");
                }
            }
        }

        Assert.True(compared > 100, $"compared {compared}");
        Assert.True(differences.Count == 0, $"{differences.Count} differences: " + string.Join("; ", differences.Select(text => text.Split((char)10)[0])) + ". First:\n" + string.Join("\n=====\n", differences.Take(4)));
    }
}
