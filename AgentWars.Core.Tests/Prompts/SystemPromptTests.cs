using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Compares the system prompt with the 140 exported ones.</summary>
/// <remarks>
/// <para>Purpose: Proves that the prompt text, its gates and its order are the reference's.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All 140 prompts are equal as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class SystemPromptTests
{
    /// <summary>Compares every exported system prompt with the written one.</summary>
    /// <remarks>
    /// <para>Purpose: The parity check of the system prompt.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference. A failure names the first differing line and its section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySystemPromptIsTheReferences()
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
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                string expected = ExportedConsultations.SystemPrompt(step);
                ImmutableArray<string> tools = ListedTools(expected);
                                string label = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                string got = SystemPrompt.Build(new SystemPromptInput(CommanderView.For(map, state, seat), tools, Structured(expected), true));
                if (!string.Equals(got, expected, StringComparison.Ordinal))
                {
                    differences.Add($"{label}: {FirstDifference(got, expected)}");
                }
            }
        }

        Assert.Equal(140, count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Reads the tools that an exported prompt lists.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation may run without tools, so the list is read from the prompt itself.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The tool names in the order listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">The exported system prompt.</param>
    private static ImmutableArray<string> ListedTools(string prompt) =>
        ExportedConsultations.Section(prompt, "# Available Tools") is { } body
            ? [.. body.Split('\n').Select(line => ToolLine().Match(line)).Where(match => match.Success).Select(match => match.Groups[1].Value)]
            : [];

    /// <summary>Matches a numbered tool line.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the name of a listed tool.</para>
    /// <para>When to use: By <c>ListedTools</c>.</para>
    /// <para>Expected outcome: A pattern whose first group is the name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^\d+\. ([a-z_]+)\(")]
    private static partial Regex ToolLine();

    /// <summary>Tells whether a prompt asks for structured outputs.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the flag from the exported prompt.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: True when the prompt has no header line for the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">The exported system prompt.</param>
    private static bool Structured(string prompt) => !prompt.Contains("Submit your final JSON only", StringComparison.Ordinal);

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
