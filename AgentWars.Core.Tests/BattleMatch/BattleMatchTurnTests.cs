using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Tests.Turns;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Plays every strategic turn of the exported matches with battles from the state before it and compares it with the reference.</summary>
/// <remarks>
/// <para>Purpose: Proves that a turn that offers battles, fights one and leaves the others to the world map ends as it did in the reference: its tables, facts, draws, the contests it offered and the one that was chosen.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: No difference in any of the turns.</para>
/// <para>Exceptions: An assertion failure.</para>
/// </remarks>
public sealed class BattleMatchTurnTests
{
    /// <summary>Every turn of the three matches.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each turn step through the pause before melee and the finish that leaves out the fought hex.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Twenty-two turns, nine of them with a fought hex, and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        int turns = 0;
        int fought = 0;
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleMatch.Match(name);
            BattleMatchHistory.Walk walk = BattleMatchHistory.Of(name);
            for (int index = 1; index < match.Steps.Length; index++)
            {
                ExportedAiStep step = match.Steps[index];
                if (step.Kind != "turn")
                {
                    continue;
                }

                turns++;
                fought += step.Json.GetProperty("fought").ValueKind == JsonValueKind.String ? 1 : 0;
                Assert.Equal("gather", match.Steps[index - 1].Kind);
                differences.AddRange(walk.Turns[index]?.Differences ?? throw new InvalidOperationException("A turn step was not played."));
            }
        }

        Assert.Equal(22, turns);
        Assert.Equal(13, fought);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: {string.Join(" || ", differences.Take(8))}");
    }

    /// <summary>A changed row of the reference's tables is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the turn comparison can fail: the first turn is played against its tables, and then against a copy whose tables hold one changed unit row.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference for the real tables, and one in the units for the changed copy.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedRowOfTheReferenceIsReported()
    {
        ExportedAiMatch match = ExportedBattleMatch.Match(ExportedBattleMatch.MatchNames[0]);
        (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
        string[] names = AiStates.NamesOf(match);
        int index = match.Steps.ToList().FindIndex(step => step.Kind == "turn");
        ExportedAiStep turn = match.Steps[index];
        Assert.Empty(ExportedAiTurnTests.Play(map, start, names, turn, match.Steps[index - 1], true).Differences);

        ExportedAiStep changed = turn with { After = BattleMatchStateTests.Changed(turn.After, "units", _ => true, "birth_country_name") };
        Assert.Contains(ExportedAiTurnTests.Play(map, start, names, changed, match.Steps[index - 1], true).Differences, text => text.Contains("units", StringComparison.Ordinal));
    }
}
