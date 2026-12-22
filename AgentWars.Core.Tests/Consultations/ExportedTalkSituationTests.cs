using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Compares the messages that open a consultation with the 106 exported by the four talk matches.</summary>
/// <remarks>
/// <para>Purpose: Proves that the Messages section, with its threads, stances, records and agreements, is the reference's, for every mode, option and number of humans that the matches cover.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every message of every consultation is equal as text, and the numbers of the messages that a prompt shows are the numbers of the lines marked new.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkSituationTests
{
    /// <summary>Builds every exported talk consultation and compares its messages with the exported ones.</summary>
    /// <remarks>
    /// <para>Purpose: The parity check of the situation with messages on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference. A failure names the section and the first differing line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMessageIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                count++;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                string expectedSystem = ExportedTalk.Text(step.Json.GetProperty("prompt")[0][1]);
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(expectedSystem));
                int messages = step.Json.GetProperty("prompt").GetArrayLength();
                ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
                var settings = new ConsultSettings(groups, step.Json.GetProperty("usePrecomputation").GetBoolean(), !expectedSystem.Contains("Submit your final JSON only", StringComparison.Ordinal), messages == 2, ExportedPromptFacts.ListedTools(expectedSystem).Length > 0, Messages: true);
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
                ConsultMessages got = ConsultPrompt.Build(workspace, settings);
                List<string> mine = [got.System, .. got.Users];
                if (mine.Count != messages)
                {
                    differences.Add($"{where}: {mine.Count} messages, wanted {messages}");
                    continue;
                }

                for (int position = 1; position < messages; position++)
                {
                    string wanted = ElectronPrompt.Message(where, position, ExportedTalk.Text(step.Json.GetProperty("prompt")[position][1]), mine[position]);
                    if (!string.Equals(wanted, mine[position], StringComparison.Ordinal))
                    {
                        differences.Add($"{where} message {position}: {FirstDifference(wanted, mine[position])}");
                    }
                }
            }
        }

        Assert.Equal(106, count);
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
}
