using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>One exported consultation, rebuilt as a workspace.</summary>
/// <remarks>
/// <para>Purpose: Gives a section test everything it needs to write a section and the text that the reference wrote.</para>
/// <para>When to use: Built by <see cref="SituationSections.Each"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Where">The match, turn and seat.</param>
/// <param name="Workspace">The workspace of the seat.</param>
/// <param name="Plan">The campaign plan, or null when orders are off.</param>
/// <param name="Flags">The tool groups of the consultation.</param>
/// <param name="Prompt">The exported situation message.</param>
public sealed record Situation(string Where, ConsultWorkspace Workspace, CampaignPlan? Plan, ToolFlags Flags, string Prompt)
{
    /// <summary>Reads a section of the exported message.</summary>
    /// <remarks>
    /// <para>Purpose: The text of a level-two section including its heading, or an empty text when the message has none.</para>
    /// <para>When to use: To get what a port must reproduce.</para>
    /// <para>Expected outcome: The section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="heading">The heading text without the marks.</param>
    public string Wanted(string heading) => ExportedConsultations.Section(Prompt, "## " + heading) is { } body ? $"## {heading}\n{body.TrimEnd('\n')}" : string.Empty;
}

/// <summary>Runs a section writer over every exported consultation.</summary>
/// <remarks>
/// <para>Purpose: Every section of the briefing is compared with the same loop, so the loop lives here.</para>
/// <para>When to use: By the section tests.</para>
/// <para>Expected outcome: The differences, each with the situation and the first different line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SituationSections
{
    /// <summary>Lists every exported situation that has a briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the state of each consultation from the golden data.</para>
    /// <para>When to use: By <see cref="Differences"/>.</para>
    /// <para>Expected outcome: One situation for each consultation with a briefing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IEnumerable<Situation> Each()
    {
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
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step)));
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
                CampaignPlan? plan = flags.OrdersEnabled ? CampaignObjectiveFlow.PlanFor(workspace.View) : null;
                yield return new Situation($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}", workspace, plan, flags, prompt);
            }
        }
    }

    /// <summary>Compares a section writer with the exported text.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the section for each situation and reports the first different line of each mismatch.</para>
    /// <para>When to use: By the section tests.</para>
    /// <para>Expected outcome: An empty list when every section is equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="heading">The heading text without the marks.</param>
    /// <param name="write">Writes the section of a situation. An empty text means the section is absent.</param>
    /// <param name="compared">The number of situations compared.</param>
    public static List<string> Differences(string heading, Func<Situation, string> write, out int compared)
    {
        List<string> differences = [];
        compared = 0;
        int present = 0;
        foreach (Situation situation in Each())
        {
            compared++;
            string got = write(situation).Trim();
            string wanted = ElectronPrompt.Section(situation.Where, situation.Wanted(heading), got);
            present += wanted.Length > 0 ? 1 : 0;
            if (string.Equals(wanted, got, StringComparison.Ordinal))
            {
                continue;
            }

            string[] left = wanted.Split('\n');
            string[] right = got.Split('\n');
            int at = Enumerable.Range(0, Math.Max(left.Length, right.Length)).First(index => (index < left.Length ? left[index] : null) != (index < right.Length ? right[index] : null));
            differences.Add($"{situation.Where} {heading}, line {at}:\nwanted: {(at < left.Length ? left[at] : "(none)")}\ngot:    {(at < right.Length ? right[at] : "(none)")}");
        }

        if (present == 0)
        {
            differences.Add($"{heading} appears in no exported situation, so nothing was compared.");
        }

        return differences;
    }

    /// <summary>Fails a test with the differences.</summary>
    /// <remarks>
    /// <para>Purpose: Prints the count and the first few mismatches.</para>
    /// <para>When to use: By the section tests, after <see cref="Differences"/>.</para>
    /// <para>Expected outcome: Passes when the list is empty.</para>
    /// <para>Exceptions: An assertion failure when there are differences.</para>
    /// </remarks>
    /// <param name="differences">The differences.</param>
    public static void AssertNone(List<string> differences) => Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n=====\n", differences.Take(4)));
}
