using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Compares the talk prompts of the port with the four exported talk matches.</summary>
/// <remarks>
/// <para>Purpose: Proves that the system text, the situation text and the sides a seat may write to are the reference's for every seat that spoke.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: No difference in 98 prompts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkPromptTests
{
    /// <summary>Compares every prompt of every talk step.</summary>
    /// <remarks>
    /// <para>Purpose: The state a prompt was written from is the state before the step. The events that the step evaluates first change only the seat's callbacks and overrides, which no talk prompt reads.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: 98 prompts compared and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTalkPromptIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "talk"))
            {
                MatchState state = AiStates.Build(map, start, names, step.Before);
                foreach (JsonElement spoken in step.Json.GetProperty("spoken").EnumerateArray())
                {
                    count++;
                    string seatName = spoken.GetProperty("seat").GetString() ?? string.Empty;
                    string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                    SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                    TalkPromptRead read = TalkPromptReader.Read(map, state, seat);
                    Compare(differences, where + " system", ExportedTalk.Text(spoken.GetProperty("prompt")[0][1]), TalkSystemText.Build(read.Input));
                    Compare(differences, where + " situation", ExportedTalk.Text(spoken.GetProperty("prompt")[1][1]), TalkPromptText.Situation(read.Input));
                    string[] wanted = [.. spoken.GetProperty("addressable").EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
                    string[] got = [.. read.Addressable.Select(id => names[state.Seats.ToList().FindIndex(candidate => candidate.Id == id)])];
                    if (!wanted.SequenceEqual(got, StringComparer.Ordinal))
                    {
                        differences.Add($"{where}: sides {string.Join(",", got)}, wanted {string.Join(",", wanted)}");
                    }
                }
            }
        }

        Assert.Equal(98, count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {count} prompts:\n{string.Join("\n", differences.Take(12))}");
    }

    /// <summary>Records where two texts first differ.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the failure message short and shows the place of the difference.</para>
    /// <para>When to use: By the comparison above.</para>
    /// <para>Expected outcome: A line added to the list when the texts differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list of differences.</param>
    /// <param name="label">Names the prompt.</param>
    /// <param name="wanted">The exported text.</param>
    /// <param name="got">The port's text.</param>
    private static void Compare(List<string> found, string label, string wanted, string got)
    {
        if (string.Equals(wanted, got, StringComparison.Ordinal))
        {
            return;
        }

        int at = 0;
        while (at < got.Length && at < wanted.Length && got[at] == wanted[at])
        {
            at++;
        }

        found.Add($"{label}: differs at {at}, got ...{got[Math.Max(0, at - 50)..Math.Min(got.Length, at + 90)]} wanted ...{wanted[Math.Max(0, at - 50)..Math.Min(wanted.Length, at + 90)]}");
    }
}
