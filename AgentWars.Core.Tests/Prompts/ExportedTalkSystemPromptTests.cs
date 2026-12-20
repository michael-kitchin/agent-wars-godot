using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Compares the system prompt with the 106 exported by the four talk matches.</summary>
/// <remarks>
/// <para>Purpose: Proves that the wording about messages and agreements, its gates and its order are the reference's, for every mode, option and number of humans that the matches cover.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All 106 prompts are equal as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkSystemPromptTests
{
    /// <summary>Compares every exported system prompt of the talk matches with the written one.</summary>
    /// <remarks>
    /// <para>Purpose: The parity check of the system prompt with messages on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference. A failure names the first differing line and its section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySystemPromptIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        int applied = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                count++;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                string label = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                string expected = FortificationsSection.FromElectron(label, ExportedTalk.Text(step.Json.GetProperty("prompt")[0][1]));
                applied += FortificationsSection.Applies(label) ? 1 : 0;
                ImmutableArray<string> tools = ExportedPromptFacts.ListedTools(expected);
                string got = SystemPrompt.Build(new SystemPromptInput(CommanderView.For(map, state, seat), tools, !expected.Contains("Submit your final JSON only", StringComparison.Ordinal), true, true));
                if (!string.Equals(got, expected, StringComparison.Ordinal))
                {
                    differences.Add($"{label}: {FirstDifference(got, expected)}");
                }
            }
        }

        Assert.Equal(106, count);
        Assert.Equal(2, applied);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Describes the first line where two texts differ.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a failure readable.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The line number, the section and both lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="got">The written text.</param>
    /// <param name="expected">The exported text.</param>
    private static string FirstDifference(string got, string expected)
    {
        string[] left = got.Split('\n');
        string[] right = expected.Split('\n');
        int index = 0;
        while (index < left.Length && index < right.Length && string.Equals(left[index], right[index], StringComparison.Ordinal))
        {
            index++;
        }

        string section = right.Take(index + 1).LastOrDefault(line => line.StartsWith('#')) ?? "(none)";
        string a = index < left.Length ? left[index] : "(end)";
        string b = index < right.Length ? right[index] : "(end)";
        int at = 0;
        while (at < a.Length && at < b.Length && a[at] == b[at])
        {
            at++;
        }

        string Around(string line) => line[Math.Max(0, at - 60)..Math.Min(line.Length, at + 140)];
        return $"line {index + 1} under '{section}' at column {at}: got [{Around(a)}] expected [{Around(b)}]";
    }
}
