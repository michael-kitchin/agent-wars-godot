using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Compares the messages that open a consultation with the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: Every message of every exported consultation must equal the reference's, character by character, with nothing normalized.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences in the 140 consultations.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultPromptTests
{
    /// <summary>Builds the opening messages of every exported consultation and compares them with the exported prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the prompt text of the reference: the system message and the user messages must match, character by character.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Each consultation gives the exported number of messages, and every message is equal under ordinal comparison. Any difference fails the test with its first position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMessageIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                count++;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                string expectedSystem = ExportedConsultations.SystemPrompt(step);
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(expectedSystem));
                int messages = step.Json.GetProperty("prompt").GetArrayLength();
                ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
                var settings = new ConsultSettings(groups, step.Json.GetProperty("usePrecomputation").GetBoolean(), !expectedSystem.Contains("Submit your final JSON only", StringComparison.Ordinal), messages == 2, ExportedPromptFacts.ListedTools(expectedSystem).Length > 0, Messages: false);
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
                ConsultMessages got = ConsultPrompt.Build(workspace, settings);
                List<string> mine = [got.System, .. got.Users];
                if (mine.Count != messages)
                {
                    differences.Add($"{where}: {mine.Count} messages, wanted {messages}");
                    continue;
                }

                for (int position = 0; position < messages; position++)
                {
                    string wanted = ExportedConsultations.PromptMessage(step, position);
                    wanted = position == 0 ? FortificationsSection.FromElectron(where, wanted) : wanted;
                    if (!string.Equals(wanted, mine[position], StringComparison.Ordinal))
                    {
                        differences.Add($"{where} message {position}: {FirstDifference(wanted, mine[position])}");
                    }
                }
            }
        }

        Assert.Equal(140, count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n=====\n", differences.Take(3)));
    }

    /// <summary>Describes where two texts first differ.</summary>
    /// <remarks>
    /// <para>Purpose: A failure names the section and the first different line.</para>
    /// <para>When to use: Only when a comparison fails.</para>
    /// <para>Expected outcome: The section heading, the line number and both lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The exported text.</param>
    /// <param name="got">The written text.</param>
    private static string FirstDifference(string wanted, string got)
    {
        string[] left = wanted.Split('\n');
        string[] right = got.Split('\n');
        int at = Enumerable.Range(0, Math.Max(left.Length, right.Length)).First(index => (index < left.Length ? left[index] : null) != (index < right.Length ? right[index] : null));
        string section = left.Take(at + 1).Reverse().FirstOrDefault(line => line.StartsWith('#')) ?? "(start)";
        return $"section {section}, line {at}:\nwanted: {(at < left.Length ? left[at] : "(none)")}\ngot:    {(at < right.Length ? right[at] : "(none)")}";
    }

    /// <summary>Checks that no message names a unit the seat cannot see.</summary>
    /// <remarks>
    /// <para>Purpose: Fog of war keeps units of other sides out of a commander's prompt. A leak would show as a hidden unit's ID in a message.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No message holds the ID of a unit of another side that the view hides, in any exported consultation with fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoMessageNamesAUnitTheViewHides()
    {
        List<string> leaks = [];
        int withFog = 0;
        int hiddenUnits = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                if (!state.Settings.FogOfWar)
                {
                    continue;
                }

                withFog++;
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                string system = ExportedConsultations.SystemPrompt(step);
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(system));
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
                ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
                ConsultMessages got = ConsultPrompt.Build(workspace, new ConsultSettings(groups, step.Json.GetProperty("usePrecomputation").GetBoolean(), !system.Contains("Submit your final JSON only", StringComparison.Ordinal), false, flags.PlanningEnabled || flags.OrdersEnabled || flags.AssessmentEnabled, Messages: false));
                HashSet<UnitId> visible = [.. workspace.View.Units.Select(unit => unit.Id)];
                string text = string.Join("\n", got.Users);
                foreach (MatchUnit hidden in workspace.State.Units.Where(unit => unit.Owner.Seat != seat && !visible.Contains(unit.Id)))
                {
                    hiddenUnits++;
                    if (System.Text.RegularExpressions.Regex.IsMatch(text, "(?<![A-Za-z0-9-])" + System.Text.RegularExpressions.Regex.Escape(hidden.Id.ToString()) + "(?![0-9])"))
                    {
                        leaks.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}: {hidden.Id}");
                    }
                }
            }
        }

        Assert.Equal(76, withFog);
        Assert.Equal(2128, hiddenUnits);
        Assert.True(leaks.Count == 0, $"{leaks.Count} leaks. First: " + string.Join(", ", leaks.Take(5)));
    }

    /// <summary>Checks that building the prompt reads and clears the tool-limit mark once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads and clears the mark while it builds the prompt, so the warning shows in one consultation and not the next.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The first prompt carries the warning and clears the mark. The second carries none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheToolLimitWarningShowsOnceAndClearsTheMark()
    {
        Briefings.Situation situation = Briefings.SituationSections.Each().First();
        ConsultWorkspace workspace = situation.Workspace;
        Assert.True(workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { ToolLimitExceeded = true } })));
        var settings = new ConsultSettings();
        string first = ConsultPrompt.Build(workspace, settings).Users[^1];
        Assert.Contains("WARNING: Last turn's planning reached the tool-call limit (20 rounds)", first, StringComparison.Ordinal);
        Assert.False(workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.ToolLimitExceeded);
        Assert.DoesNotContain("WARNING: Last turn's planning", ConsultPrompt.Build(workspace, settings).Users[^1], StringComparison.Ordinal);
    }
}
