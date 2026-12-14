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
        var kind = new ReplayKind(ExportedTalk.Text, true, AiComparison.TalkTables);
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                replayed++;
                differences.AddRange(await ConsultationReplayTests.ReplayAsync(name, map, start, names, step, kind));
            }
        }

        Assert.Equal(106, replayed);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {replayed} consultations:\n{string.Join("\n", differences.Take(25))}");
    }
}
