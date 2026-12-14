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
    /// <summary>Rebuilds each exported consultation and compares the narrative, status table, attention flags and callbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the four unit sections against the reference's prompts, with the options rows and campaign plan built from the rebuilt state.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: All 140 consultations are compared. The narrative, the table and the callbacks equal the exported text, and the exported flags start with the port's bullets unless the port says "None.".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Cuts the part of a prompt between two markers.</summary>
    /// <remarks>
    /// <para>Purpose: Takes one section out of the exported prompt so it can be compared on its own.</para>
    /// <para>When to use: By <see cref="EveryExportedUnitSectionIsEqual"/> for the narrative, the table and the flags.</para>
    /// <para>Expected outcome: The text after the first marker and before the next occurrence of the closing marker, or to the end of the text when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The prompt.</param>
    /// <param name="from">The marker that starts the part.</param>
    /// <param name="to">The marker that ends the part.</param>
    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal) + from.Length;
        int end = text.IndexOf(to, start, StringComparison.Ordinal);
        return text[start..(end < 0 ? text.Length : end)];
    }

    /// <summary>Compares one section and records the first different line when it does not match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the failure output of a long section down to the first line that differs.</para>
    /// <para>When to use: By <see cref="EveryExportedUnitSectionIsEqual"/> for the narrative, the table and the callbacks.</para>
    /// <para>Expected outcome: Nothing is added when the texts are equal. Otherwise one entry names the situation and the part, with the wanted and actual first different line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list that collects the mismatches.</param>
    /// <param name="where">The match, turn and seat of the situation.</param>
    /// <param name="part">The name of the section.</param>
    /// <param name="wanted">The exported text.</param>
    /// <param name="mine">The text the port wrote.</param>
    private static void Check(List<string> differences, string where, string part, string wanted, string mine)
    {
        if (!string.Equals(wanted, mine, StringComparison.Ordinal))
        {
            differences.Add($"{where} {part}:\n{FirstDifference(wanted, mine)}");
        }
    }

    /// <summary>Finds the first line where two texts differ.</summary>
    /// <remarks>
    /// <para>Purpose: A whole section is too long to read in a failure message, so only the first different line is reported.</para>
    /// <para>When to use: By <see cref="Check"/> when a section does not match.</para>
    /// <para>Expected outcome: The line number with the wanted and the actual line, "(none)" for a missing line, or "same lines" when no line differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The exported text.</param>
    /// <param name="mine">The text the port wrote.</param>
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
