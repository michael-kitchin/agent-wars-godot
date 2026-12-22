using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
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
public sealed class SystemPromptTests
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
        int applied = 0;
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
                string label = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                string expected = ElectronPrompt.Message(label, 0, ExportedConsultations.SystemPrompt(step));
                applied += FortificationsSection.Applies(label) ? 1 : 0;
                ImmutableArray<string> tools = ExportedPromptFacts.ListedTools(expected);
                string got = SystemPrompt.Build(new SystemPromptInput(CommanderView.For(map, state, seat), tools, Structured(expected), true));
                if (!string.Equals(got, expected, StringComparison.Ordinal))
                {
                    differences.Add($"{label}: {FirstDifference(got, expected)}");
                }
            }
        }

        Assert.Equal(140, count);
        Assert.Equal(2, applied);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>The Fortifications rule is in a commander's prompt only when the commander knows of a fortified hex, or production is on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counted every fortified hex of the match, so a prompt told a fogged commander that some hex somewhere is fortified. The rule now counts only the hexes the seat controls or has explored.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With fog on and production off, no section while the fortified hex is unexplored and foreign, a section once the seat controls it, and a section with fog off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFortificationsRuleNeedsAFortifiedHexTheSeatKnows()
    {
        ExportedAiMatch match = ExportedAi.Match("europe");
        (GameMap map, MatchState start) = AiStates.Start(match);
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = ExportedConsultations.Consultations(match).First(candidate => candidate.Json.GetProperty("turn").GetInt32() == 2 && candidate.Json.GetProperty("seat").GetString() == "opponent2");
        MatchState state = AiStates.Build(map, start, names, step.Before);
        SeatId seat = state.Seats[Array.IndexOf(names, "opponent2")].Id;
        string electron = ExportedConsultations.SystemPrompt(step);
        ImmutableArray<string> tools = ExportedPromptFacts.ListedTools(electron);
        HexCell fortified = state.FortifiedCells.First(pair => pair.Value.Count > 0).Key;
        Assert.True(state.Settings.FogOfWar);
        Assert.False(CommanderView.For(map, state, seat).Perspective.KnowsFortifications(fortified));

        string Prompt(MatchState from) => SystemPrompt.Build(new SystemPromptInput(CommanderView.For(map, from, seat), tools, Structured(electron), true));

        Assert.DoesNotContain(FortificationsSection.Heading, Prompt(state), StringComparison.Ordinal);
        Assert.Contains(FortificationsSection.Heading, Prompt(state with { Control = state.Control.SetItem(fortified, Owner.Of(seat)) }), StringComparison.Ordinal);
        Assert.Contains(FortificationsSection.Heading, Prompt(state with { Settings = state.Settings with { FogOfWar = false } }), StringComparison.Ordinal);
    }

    /// <summary>Tells whether a prompt asks for structured outputs.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the flag from the exported prompt.</para>
    /// <para>When to use: By the tests that build a system prompt.</para>
    /// <para>Expected outcome: True when the prompt has no header line for the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">The exported system prompt.</param>
    private static bool Structured(string prompt) => !prompt.Contains("Submit your final JSON only", StringComparison.Ordinal);

    /// <summary>Describes the first line where two texts differ.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a failure readable.</para>
    /// <para>When to use: By <see cref="EverySystemPromptIsTheReferences"/>.</para>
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
