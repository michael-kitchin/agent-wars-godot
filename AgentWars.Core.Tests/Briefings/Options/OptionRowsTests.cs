using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Options;

/// <summary>Checks the options of each unit against the best options tables of the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: Every row of every exported table must be an option the port finds, with the same unit, action and hex.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All 140 situations pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OptionRowsTests
{
    [Fact]
    public void EveryExportedTableRowIsAnOption()
    {
        int compared = 0;
        int rows = 0;
        List<string> differences = [];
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
                CommanderView view = CommanderView.For(map, ConsultPreparation.Prepare(map, state, seat, ordersEnabled), seat);
                CampaignPlan? plan = ordersEnabled ? CampaignObjectiveFlow.PlanFor(view) : null;
                var options = OptionRows.Collect(ActionIndex.For(view), plan);
                compared++;
                foreach ((string[] units, string action, string code) in ExportedTable(step))
                {
                    rows++;
                    HexCell cell = view.Codes.Cell(code);
                    foreach (string unit in units)
                    {
                        bool found = options.Any(option => option.UnitId == unit && option.Target == cell && option.Actions.Split(", ").Contains(ActionName(action)));
                        if (!found)
                        {
                            differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}: no option {unit} {action} {code}");
                        }
                    }
                }
            }
        }

        Assert.Equal(140, compared);
        Assert.True(rows > 100, $"Only {rows} table rows were compared.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n", differences.Take(8)));
    }

    private static string ActionName(string label) => label == "ranged" ? OptionRows.Ranged : label;

    private static IEnumerable<(string[] Units, string Action, string Code)> ExportedTable(ExportedAiStep step)
    {
        string? text = Enumerable.Range(0, step.Json.GetProperty("prompt").GetArrayLength())
            .Select(position => ExportedConsultations.Section(ExportedConsultations.PromptMessage(step, position), "### Best Options This Turn"))
            .FirstOrDefault(section => section is not null);
        if (text is null)
        {
            yield break;
        }

        foreach (string line in text.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(2))
        {
            string[] cells = line.Split('|');
            yield return (cells[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), cells[2].Trim(), cells[3].Trim());
        }
    }
}
