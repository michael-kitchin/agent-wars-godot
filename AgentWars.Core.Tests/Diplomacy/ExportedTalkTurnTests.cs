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
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(8)));
    }
}
