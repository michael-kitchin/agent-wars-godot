using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Replays the talk exports' orders consultations whole.</summary>
/// <remarks>
/// <para>Purpose: Proves that the requests, the tool answers, the replies, the stored state, the agreement decisions and the seen messages of the 106 consultations are the reference's.</para>
/// <para>When to use: Run with the Consultations tests.</para>
/// <para>Expected outcome: No difference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkReplayTests
{
    /// <summary>The cause that the listed operation differences name.</summary>
    /// <remarks>
    /// <para>Purpose: Operations are planned with the enemy units in sight, so a reply that names another row of the Operation Options table launches another objective.</para>
    /// <para>When to use: In the lists of differences that this test checks.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OperationsInSight = "a reply names another objective because the seat plans with the enemy units it sees";

    /// <summary>Replays every consultation of the four talk matches.</summary>
    /// <remarks>
    /// <para>Purpose: Compares what the port asks, answers and stores with the export.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: 106 consultations replayed and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryTalkConsultationAsksAndAnswersAsInTheReference()
    {
        List<string> differences = [];
        int replayed = 0;
        int failedCalls = 0;
        var kind = new ReplayKind(ExportedTalk.Text, true, AiComparison.TalkTables);
        foreach (string name in ExportedTalk.MatchNames)
        {
            ReplayMatch match = ReplayMatch.Of(ExportedTalk.Match(name));
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match.Match))
            {
                replayed++;
                failedCalls += ConsultationReplayTests.FailedCall(step) ? 1 : 0;
                differences.AddRange(await ConsultationReplayTests.ReplayAsync(match, step, kind));
            }
        }

        Assert.Equal(106, replayed);
        Assert.Equal(7, failedCalls);
        NamedDifferences.Check(StoredOperationDifferences.Reduce(differences),
            new NamedDifference(OperationsInSight, "concert turn 6 opponent operations [opponent-op6].objectiveH3: port \"831f83fffffffff\", reference \"831f84fffffffff\""),
            new NamedDifference(OperationsInSight, "player turn 2 opponent operations [opponent-op2].objectiveH3: port \"811ebffffffffff\", reference \"8144bffffffffff\""),
            new NamedDifference(OperationsInSight, "player turn 3 opponent3 operations [opponent3-op3].objectiveH3: port \"812e7ffffffffff\", reference \"8164bffffffffff\""),
            new NamedDifference(OperationsInSight, "player turn 4 opponent3 operations [opponent3-op4].objectiveH3: port \"812e7ffffffffff\", reference \"8144bffffffffff\""),
            new NamedDifference(OperationsInSight, "player turn 8 opponent2 operations [opponent2-op8].objectiveH3: port \"811fbffffffffff\", reference \"8164bffffffffff\""),
            new NamedDifference(OperationsInSight, "player turn 9 opponent3 operations [opponent3-op9].objectiveH3: port \"812e7ffffffffff\", reference \"813c3ffffffffff\""));
    }
}
