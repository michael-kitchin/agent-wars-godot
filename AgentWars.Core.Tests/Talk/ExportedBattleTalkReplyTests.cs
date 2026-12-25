using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Battles.Briefing;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Replays every recorded talk of a battle against the port's talk request.</summary>
/// <remarks>
/// <para>Purpose: Proves that a battle talk sends the reference's request, in the reference's response format, and turns the recorded reply into the reference's messages, stances and drops, or into its silence.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: No differences over every recorded talk of a battle, but the listed ones of the corrected rule: against a human the port calls the model where the reference had no one to write to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleTalkReplyTests
{
    /// <summary>Replays every talk of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the battle before each talk, reads its prompt, serves the recorded reply and compares the request and the result.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Only the listed differences, and at least four talks that spoke.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryBattleTalkAsksAndAnswersAsInTheReference()
    {
        List<string> differences = [];
        int talks = 0;
        int spoken = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "talk"))
            {
                MatchState state = AiStates.Build(map, start, names, step.Before);
                foreach (JsonElement entry in step.Json.GetProperty("spoken").EnumerateArray().Where(row => row.GetProperty("battle").ValueKind == JsonValueKind.String))
                {
                    using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
                    Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
                    string seatName = entry.GetProperty("seat").GetString() ?? string.Empty;
                    SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                    string where = $"{name} {seatName} beat {entry.GetProperty("beat").GetInt32()}";
                    talks++;
                    TalkPromptRead read = BattleTalkPromptReader.Read(map, state with { Battle = battle }, seat, ExportedBattleBriefingTests.NotesOf(step, seatName, battle, state, names));
                    TalkResult result = await ExportedTalkReplyTests.PlayAsync(read, ExportedBattleAi.Text, entry, where, differences);
                    spoken += result.Reply is null ? 0 : 1;
                    differences.AddRange(ExportedTalkReplyTests.CompareResult(where, state, names, result, entry.GetProperty("result")));
                }
            }
        }

        Assert.True(talks >= 11, $"Only {talks} talks were replayed.");
        Assert.True(spoken >= 4, $"Only {spoken} talks spoke.");
        NamedDifferences.Check(differences, CorrectedHumanTalk);
    }

    /// <summary>The differences of the corrected rule: in a battle against a human the reference's AI party had no one to write to, and the port's writes to the human.</summary>
    private static readonly NamedDifference[] CorrectedHumanTalk =
    [
            new("An AI party writes to the human it fights", "player opponent beat 1: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 1: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
            new("An AI party writes to the human it fights", "player opponent beat 2: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 2: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
            new("An AI party writes to the human it fights", "player opponent beat 3: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 3: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
            new("An AI party writes to the human it fights", "player opponent beat 4: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 4: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
            new("An AI party writes to the human it fights", "player opponent beat 5: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 5: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
            new("An AI party writes to the human it fights", "player opponent beat 6: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 6: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
            new("An AI party writes to the human it fights", "player opponent beat 6: 1 calls, the reference sent none"),
            new("An AI party writes to the human it fights", "player opponent beat 6: silent Failed, wanted {\"kind\":\"silent\",\"reason\":\"no_recipients\",\"costUsd\":0}"),
        ];
}
