using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Production;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Production;

/// <summary>Compares the production section and its attention bullets to the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: <c>## Production Status</c> with its sub-sections must match in every exported situation, and the production bullets of the attention flags must appear in the exported flags.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All situations that have the section match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProductionBriefingTests
{
    /// <summary>Rebuilds each exported consultation that has a Production Status and compares the section and the production attention bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the production text and the idle-hex bullet of the attention flags against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: More than 100 consultations are compared. Each section equals the exported one, and each bullet the port writes appears in the exported Attention Flags.</para>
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
                string? wanted = ExportedConsultations.Section(prompt, "## Production Status");
                if (wanted is null)
                {
                    continue;
                }

                compared++;
                ProductionBriefing mine = ProductionBriefing.For(workspace);
                string text = HeadingText.ShiftHeadings(mine.Text, 1).Trim();
                string expected = CorrectedPrompt.BuildingColumn("## Production Status\n\n" + wanted.Trim('\n'));
                if (!string.Equals(expected, text, StringComparison.Ordinal))
                {
                    string[] left = expected.Split('\n');
                    string[] right = text.Split('\n');
                    int at = Enumerable.Range(0, Math.Max(left.Length, right.Length)).First(index => (index < left.Length ? left[index] : null) != (index < right.Length ? right[index] : null));
                    differences.Add($"{where}:\nline {at}\nwanted: {(at < left.Length ? left[at] : "(none)")}\ngot:    {(at < right.Length ? right[at] : "(none)")}");
                }

                string flags = ExportedConsultations.Section(prompt, "## Attention Flags") ?? string.Empty;
                string? bullet = ProductionAttention.Bullet(mine.IdleHexes);
                if (bullet is not null && !flags.Replace("\n  ", " ").Contains(bullet, StringComparison.Ordinal))
                {
                    differences.Add($"{where} production bullet:\nwanted in: {flags}\ngot:    {bullet}");
                }
            }
        }

        Assert.Equal(109, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences: " + string.Join("; ", differences.Select(text => text.Split((char)10)[0])) + ". First:\n" + string.Join("\n=====\n", differences.Take(4)));
    }
}
