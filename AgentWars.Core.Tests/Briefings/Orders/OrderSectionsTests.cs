using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Orders;

/// <summary>Compares the memory and standing order sections to the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: <c>## Your Strategic Memory</c> and <c>## Standing Order Status</c> with their sub-sections must match in every exported situation.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All 140 situations match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderSectionsTests
{
    /// <summary>Rebuilds each exported consultation that has a unit status and compares its Strategic Memory and Standing Order Status sections.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the two sections against the reference's prompts, using the unit briefing's held and suggested orders for the standing order text.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: More than 100 memory sections and more than 100 order sections are compared and none differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedSectionIsEqual()
    {
        int memories = 0;
        int orders = 0;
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
                UnitBriefing units = UnitBriefing.For(workspace, plan, OptionRows.Collect(ActionIndex.For(workspace.View), plan), ordersEnabled);
                string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                MatchSeat own = workspace.State.Seats.First(candidate => candidate.Id == seat);
                if (prompt.Contains("\n## Your Strategic Memory\n", StringComparison.Ordinal))
                {
                    memories++;
                    string mine = HeadingText.ShiftHeadings(StrategicMemorySection.Build(own.Memory, workspace.State.TurnNumber), 1).Trim();
                    Check(differences, where, "memory", "## Your Strategic Memory\n\n" + ExportedConsultations.Section(prompt, "## Your Strategic Memory")!.Trim('\n'), mine);
                }

                if (prompt.Contains("\n## Standing Order Status\n", StringComparison.Ordinal))
                {
                    orders++;
                    string mine = HeadingText.ShiftHeadings(StandingOrderStatusSection.Build(workspace, plan, units.Held, units.Suggestions), 1).Trim();
                    Check(differences, where, "standing orders", "## Standing Order Status\n\n" + ExportedConsultations.Section(prompt, "## Standing Order Status")!.Trim('\n'), mine);
                }
            }
        }

        Assert.True(memories > 100 && orders > 100, $"compared {memories} memories and {orders} order sections");
        Assert.True(differences.Count == 0, $"{differences.Count} differences: " + string.Join("; ", differences.Select(text => text.Split((char)10)[0])) + ". First:\n" + string.Join("\n=====\n", differences.Take(4)));
    }

    /// <summary>Compares one section and records the first different line when it does not match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the long failure output of a whole section down to one line of each mismatch.</para>
    /// <para>When to use: By <see cref="EveryExportedSectionIsEqual"/> for each memory and order section.</para>
    /// <para>Expected outcome: Nothing is added when the texts are equal. Otherwise one entry names the situation, the part, the line number and the wanted and actual lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list that collects the mismatches.</param>
    /// <param name="where">The match, turn and seat of the situation.</param>
    /// <param name="part">The name of the section.</param>
    /// <param name="wanted">The exported text.</param>
    /// <param name="mine">The text the port wrote.</param>
    private static void Check(List<string> differences, string where, string part, string wanted, string mine)
    {
        if (string.Equals(wanted, mine, StringComparison.Ordinal))
        {
            return;
        }

        string[] left = wanted.Split('\n');
        string[] right = mine.Split('\n');
        int at = Enumerable.Range(0, Math.Max(left.Length, right.Length)).First(index => (index < left.Length ? left[index] : null) != (index < right.Length ? right[index] : null));
        differences.Add($"{where} {part}:\nline {at}\nwanted: {(at < left.Length ? left[at] : "(none)")}\ngot:    {(at < right.Length ? right[at] : "(none)")}");
    }
}
