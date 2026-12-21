using AgentWars.Core.Tests.Consultations;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Compares which triggers fired for every seat of the matches with battles, and whether the seat was consulted.</summary>
/// <remarks>
/// <para>Purpose: A battle changes what the next turn's triggers see: the new contacts, the combat marks and the facts of the turn. Each evaluation in a talk step, and each strategic consultation, is rebuilt from the tables before it and compared on its overrides, its subscriptions and its decision to consult.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: The counted evaluations and consultations, and no difference.</para>
/// <para>Exceptions: An assertion failure.</para>
/// </remarks>
public sealed class BattleMatchEventTests
{
    /// <summary>Every evaluation and every strategic consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the trigger evaluation of the port against each exported one, with the talk stage on.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The counts below, and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryEvaluationAndConsultationFiresTheSameEvents()
    {
        ConsultEventsTests.EventsRun run = ConsultEventsTests.Run(ExportedBattleMatch.MatchNames, ExportedBattleMatch.Match, true, true);
        Assert.Equal((62, 3, 62, 95, 53), (run.Consultations, run.FailedCalls, run.Evaluations, run.InBattle, run.BattleTalks));
        Assert.True(run.Differences.Count == 0, $"{run.Differences.Count} differences in {run.Consultations} consultations and {run.Evaluations} evaluations:\n{string.Join("\n", run.Differences.Take(20))}");
    }

    /// <summary>A trigger that the port fires and the reference did not is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the comparison can fail, by handing the shared comparison one changed list.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference for equal lists and one for lists that differ.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedTriggerIsReported()
    {
        List<string> found = [];
        ConsultEventsTests.Compare(found, "x", "overrides", ["a", "b"], ["a", "b"]);
        Assert.Empty(found);
        ConsultEventsTests.Compare(found, "x", "overrides", ["a", "c"], ["a", "b"]);
        Assert.Single(found);
    }
}
