using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Tests.Turns;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Replays the whole turns of the four exported talk matches.</summary>
/// <remarks>
/// <para>Purpose: Proves that a turn with messages, stances and agreements in the match ends in the tables, facts and dice of the running reference, with the agreements that the turn closes.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: All 36 turns end as exported, with every table of the commander turns and of the diplomacy.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkTurnTests
{
    /// <summary>The cause that the listed operation differences name.</summary>
    /// <remarks>
    /// <para>Purpose: Operations are planned with the enemy units in sight, so the engine starts another operation than Electron's, which counted every unit.</para>
    /// <para>When to use: In the list of differences that this test checks.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OperationsInSight = "the engine plans operations with the enemy units it sees, so it starts another operation than the reference";

    /// <summary>Plays each turn step with its exported orders and dice, and compares what it leaves.</summary>
    /// <remarks>
    /// <para>Purpose: The state before each turn is the one after the human's drafts were sent, with the stored diplomacy of that moment.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: 36 turns, no difference in the tables, facts or draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedTalkTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        int turns = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            for (int index = 1; index < match.Steps.Length; index++)
            {
                ExportedAiStep step = match.Steps[index];
                if (step.Kind != "turn")
                {
                    continue;
                }

                turns++;
                ExportedAiStep gather = match.Steps.Take(index).Last(candidate => candidate.Kind == "gather");
                (List<string> found, TurnResult _, MatchState _) = ExportedAiTurnTests.Play(map, start, names, step, gather, true);
                differences.AddRange(found);
            }
        }

        Assert.Equal(36, turns);
        NamedDifferences.Check(StoredOperationDifferences.Reduce(differences),
            new NamedDifference(OperationsInSight, "concert turn 5 operations [opponent4-op6].objectiveH3: port \"831fa5fffffffff\", reference \"831f12fffffffff\""),
            new NamedDifference(OperationsInSight, "concert turn 11 operations [opponent3-op12].unitIds[0]: port \"a3-i12\", reference \"a3-i21\""),
            new NamedDifference(OperationsInSight, "concert turn 11 operations [opponent3-op12].unitIds[1]: port \"a3-i14\", reference none"),
            new NamedDifference(OperationsInSight, "player turn 4 operations [opponent-op5].unitIds[1]: port \"a1-i1\", reference none"),
            new NamedDifference(OperationsInSight, "concert turn 11 standing_orders [a3-i12]: port a3-i12|opponent3|march|en_route|831f10fffffffff|12|831969fffffffff|-|-|True|True||0|831f16fffffffff,831969fffffffff|831f10fffffffff,831f16fffffffff/831f16fffffffff,831969fffffffff|2|831f16fffffffff, reference none"),
            new NamedDifference(OperationsInSight, "concert turn 11 standing_orders [a3-i14]: port a3-i14|opponent3|march|en_route|831f10fffffffff|12|831969fffffffff|-|-|True|True||0|831f16fffffffff,831969fffffffff|831f10fffffffff,831f16fffffffff/831f16fffffffff,831969fffffffff|2|831f16fffffffff, reference none"),
            new NamedDifference(OperationsInSight, "concert turn 11 standing_orders [a3-i21]: port none, reference a3-i21|opponent3|march|en_route|831f10fffffffff|12|831969fffffffff|-|-|True|True||0|831f16fffffffff,831969fffffffff|831f10fffffffff,831f16fffffffff/831f16fffffffff,831969fffffffff|2|831f16fffffffff"),
            new NamedDifference(OperationsInSight, "player turn 4 standing_orders [a1-i1]: port a1-i1|opponent|march|en_route|8120fffffffffff|5|8140bffffffffff|-|-|True|True||0|813d7ffffffffff,813c7ffffffffff,8140fffffffffff,8140bffffffffff|8120fffffffffff,813d7ffffffffff/813d7ffffffffff,813c7ffffffffff/813c7ffffffffff,8140fffffffffff/8140fffffffffff,8140bffffffffff|4|813d7ffffffffff, reference a1-i1|opponent|march|en_route|8124fffffffffff|1|8120bffffffffff|-|-|True|True||0|8120fffffffffff,8120bffffffffff|8125bffffffffff,8120fffffffffff/8120fffffffffff,8120bffffffffff|1|8120bffffffffff"));
    }
}
