using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Battles.Briefing;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Compares every talk prompt of a battle with the reference's.</summary>
/// <remarks>
/// <para>Purpose: Proves the battle form of the talk prompt reader and of both texts against the four scripted matches of the reference: the system text, the situation text and the seats a commander may write to.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: No differences over every talk that has a battle, but the listed ones of the corrected rule: against a human the port addresses the human.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleTalkPromptTests
{
    /// <summary>Compares the prompts and the recipients.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the state before each talk and reads the prompt as the host would.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Equal texts and equal recipients.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryBattleTalkPromptIsTheReferences()
    {
        List<string> differences = [];
        int talks = 0;
        int prompts = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "talk"))
            {
                MatchState state = AiStates.Build(map, start, names, step.Before);
                foreach (JsonElement spoken in step.Json.GetProperty("spoken").EnumerateArray().Where(row => row.GetProperty("battle").ValueKind == JsonValueKind.String))
                {
                    using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
                    Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
                    string seatName = spoken.GetProperty("seat").GetString() ?? string.Empty;
                    SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                    string where = $"{name} {seatName} beat {spoken.GetProperty("beat").GetInt32()}";
                    talks++;
                    MatchState inBattle = state with { Battle = battle };
                    TalkPromptRead read = BattleTalkPromptReader.Read(map, inBattle, seat, ExportedBattleBriefingTests.NotesOf(step, seatName, battle, state, names));
                    string[] wanted = [.. spoken.GetProperty("addressable").EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
                    string[] got = [.. read.Addressable.Select(id => names[state.Seats.ToList().FindIndex(candidate => candidate.Id == id)])];
                    if (!wanted.SequenceEqual(got, StringComparer.Ordinal))
                    {
                        differences.Add($"{where}: sides {string.Join(",", got)}, wanted {string.Join(",", wanted)}");
                    }

                    if (!spoken.TryGetProperty("prompt", out JsonElement prompt) || prompt.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    prompts++;
                    Compare(differences, where + " system", ExportedBattleAi.Text(prompt[0][1]), TalkSystemText.Build(read.Input));
                    Compare(differences, where + " situation", ExportedBattleAi.Text(prompt[1][1]), TalkPromptText.Situation(read.Input));
                }
            }
        }

        Assert.Equal(11, talks);
        Assert.Equal(4, prompts);
        NamedDifferences.Check(differences, CorrectedHumanTalk);
    }

    /// <summary>Adds the first difference of two texts.</summary>
    /// <remarks>
    /// <para>Purpose: Names where a text departs from the reference's.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: Nothing added when the texts are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The differences so far.</param>
    /// <param name="label">What is compared.</param>
    /// <param name="wanted">The reference's text.</param>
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

    /// <summary>The differences of the corrected rule: in a battle against a human the reference's AI party had no one to write to, and the port's writes to the human.</summary>
    private static readonly NamedDifference[] CorrectedHumanTalk =
    [
            new("An AI party writes to the human it fights", "player opponent beat 1: sides human, wanted "),
            new("An AI party writes to the human it fights", "player opponent beat 2: sides human, wanted "),
            new("An AI party writes to the human it fights", "player opponent beat 3: sides human, wanted "),
            new("An AI party writes to the human it fights", "player opponent beat 4: sides human, wanted "),
            new("An AI party writes to the human it fights", "player opponent beat 5: sides human, wanted "),
            new("An AI party writes to the human it fights", "player opponent beat 6: sides human, wanted "),
            new("An AI party writes to the human it fights", "player opponent beat 6: sides human, wanted "),
        ];
}
