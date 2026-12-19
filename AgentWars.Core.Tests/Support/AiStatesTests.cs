using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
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

    /// <summary>Changes one value of a rebuilt state and checks that the comparison reports exactly that table.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the comparison can fail. Every replay of the exported consultations and turns rests on it, so a comparison that reported nothing would hide every difference.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The unchanged state has no difference. A seat with one more credit differs in the credits table only, and a seat with one more combat mark differs in the combat table only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedValueIsReportedInItsOwnTableOnly()
    {
        ExportedAiMatch match = ExportedAi.Match("europe");
        (GameMap map, MatchState start) = AiStates.Start(match);
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = match.Steps[0];
        MatchState state = AiStates.Build(map, start, names, step.After);
        SeatId seat = state.Seats[0].Id;
        Assert.Empty(AiComparison.Differences("same", map, state, names, step.After, AiComparison.AllTables));

        MatchState richer = state.WithSeat(seat, own => own with { Credits = own.Credits + 1 });
        List<string> credits = AiComparison.Differences("credits", map, richer, names, step.After, AiComparison.AllTables);
        Assert.Single(credits);
        Assert.Contains(": credits:", credits[0], StringComparison.Ordinal);

        MatchState marked = state.WithSeat(seat, own => own with { Memory = own.Memory with { CombatSinceConsultation = own.Memory.CombatSinceConsultation.Add(state.Units[0].Id) } });
        List<string> combat = AiComparison.Differences("combat", map, marked, names, step.After, AiComparison.AllTables);
        Assert.Single(combat);
        Assert.Contains(": ai_combat:", combat[0], StringComparison.Ordinal);
    }
}
