using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Stores every recorded talk of a battle and compares what is stored.</summary>
/// <remarks>
/// <para>Purpose: Proves that the messages and stances of a battle's talk are stored as in the reference, and that a message written in a battle remembers the battle and the beat.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: No differences, and a tag on each message of a battle talk.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleTalkRoundTests
{
    /// <summary>Stores every recorded round.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the recorded results of each round, stores them with the battle's scope when the round was in a battle, and compares the diplomacy tables with the recorded changes.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedRoundStoresAsInTheReference()
    {
        List<string> differences = [];
        int steps = 0;
        int tagged = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "talk"))
            {
                steps++;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                int turn = step.Json.GetProperty("turn").GetInt32();
                JsonElement first = step.Json.GetProperty("spoken")[0];
                (BattleId, int)? scope = first.GetProperty("battle").ValueKind == JsonValueKind.String ? (new BattleId(first.GetProperty("battle").GetString() ?? string.Empty), first.GetProperty("beat").GetInt32()) : null;
                var draws = new ListedSources(step.Json.GetProperty("limitDraws").EnumerateArray().Select(draw => draw.GetDouble()));
                ImmutableSortedDictionary<int, TalkResult> results = ExportedTalkRoundTests.ResultsOf(step, state, names);
                TalkStored stored = TalkResults.Store(map, state, turn, results, draws, scope);
                string label = $"{name} turn {turn} beat {scope?.Item2}";
                differences.AddRange(AiComparison.Differences(label, map, stored.State, names, step.After, AiDiplomacyStates.Tables));

                IEnumerable<AgentWars.Core.Diplomacy.SideMessage> written = stored.Sent.Values.SelectMany(rows => rows);
                foreach (AgentWars.Core.Diplomacy.SideMessage message in written)
                {
                    tagged += scope is { } expected && message.Battle == expected.Item1 && message.Beat == expected.Item2 ? 1 : 0;
                    if (scope is null != message.Battle is null)
                    {
                        differences.Add($"{label}: message {message.Id} has the wrong battle tag");
                    }
                }
            }
        }

        Assert.True(steps >= 10, $"Only {steps} rounds were stored.");
        Assert.True(tagged >= 3, $"Only {tagged} messages were tagged with a battle.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences:\n{string.Join("\n", differences.Take(12))}");
    }
}
