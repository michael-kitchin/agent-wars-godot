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
    /// <summary>Checks that each unit, action and hex in an exported Best Options table is among the options the port collects.</summary>
    /// <remarks>
    /// <para>Purpose: The table shows only five rows for each unit, so this checks the other direction of the table test: whatever the reference lists, the port must be able to produce.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: All 140 consultations are visited, more than 100 table rows are compared, and every unit in a row has an option for that hex with the row's action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Maps a table label to the action name that the option rows use.</summary>
    /// <remarks>
    /// <para>Purpose: The table calls the ranged attack "ranged", while the option rows use the longer name of <see cref="OptionRows.Ranged"/>.</para>
    /// <para>When to use: By <see cref="EveryExportedTableRowIsAnOption"/> before it looks for a matching option.</para>
    /// <para>Expected outcome: The row name for "ranged", and the label itself for every other action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The action label of an exported table row.</param>
    private static string ActionName(string label) => label == "ranged" ? OptionRows.Ranged : label;

    /// <summary>Reads the rows of the exported Best Options table of one consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the markdown table of the prompt back into units, action and hex code.</para>
    /// <para>When to use: By <see cref="EveryExportedTableRowIsAnOption"/>, once for each consultation.</para>
    /// <para>Expected outcome: One tuple for each table row after the header and the divider, with the units split at commas. Nothing is returned when the prompt has no table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation.</param>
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
