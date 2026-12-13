using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Support;

/// <summary>Tests that exported tables become a state and back without loss.</summary>
/// <remarks>
/// <para>Purpose: Proves the builder and the comparison before any turn depends on them.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: A state built from the tables of any step describes the same rows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AiStatesTests
{
    /// <summary>Builds a state from the tables after every step and compares it with them.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a table that the builder drops, reads wrongly or reorders.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No difference in any table, including cargo and intel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStateBuiltFromAnyStepsTablesHasThoseTables()
    {
        List<string> differences = [];
        int checkedSteps = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach ((ExportedAiStep step, int index) in match.Steps.Select((step, index) => (step, index)))
            {
                MatchState state = AiStates.Build(map, start, names, step.After);
                differences.AddRange(AiComparison.Differences($"{name} step {index} ({step.Kind})", map, state, names, step.After, AiComparison.AllTables));
                checkedSteps++;
            }
        }

        Assert.True(checkedSteps > 100);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(5)));
    }
}
