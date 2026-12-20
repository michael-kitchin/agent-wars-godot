using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Consultations;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Replays every consultation of the matches with battles with the reference's replies.</summary>
/// <remarks>
/// <para>Purpose: A consultation that happens after a battle, or inside one, reads a state that the matches without battles never reach. Each one is rebuilt from the tables before it, served the exported replies, and compared on every request, its answer, its tool counts and the tables after it.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: 62 strategic and 95 battle consultations are replayed, the failed calls are counted, and no difference remains.</para>
/// <para>Exceptions: An assertion failure.</para>
/// </remarks>
public sealed class BattleMatchConsultationTests
{
    /// <summary>The strategic consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Replays each strategic consultation, whether a battle is open or not, with the talk stage on.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The counted consultations and failed calls, and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task EveryStrategicConsultationAsksAndAnswersAsInTheReference()
    {
        var kind = new ReplayKind(ExportedBattleMatch.Text, true, AiComparison.AllTables, (replay, step) => BattleMatchStates.Build(replay.Map, replay.Start, replay.Match, step.Before));
        (int replayed, int failed, List<string> differences) = await RunAsync(step => !step.Json.TryGetProperty("beat", out _), (replay, step) => ConsultationReplayTests.ReplayAsync(replay, step, kind));

        // Known Mismatches in doc/parity-gate.md: the first request of three consultations of `campaign` lists a city that the seat has not explored with the map's printed city cells. BattleMatchPromptTests compares that same message line by line and skips only the table rows, so here the whole message of those three requests is left out and the other requests of the consultation are compared.
        string[] known = ["battle-match/campaign turn 3 opponent call 0 message 2:", "battle-match/campaign turn 4 opponent call 0 message 2:", "battle-match/campaign turn 8 opponent call 0 message 2:"];
        Assert.Equal(known.Length, differences.RemoveAll(line => known.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal))));
        Assert.Equal(62, replayed);
        Assert.Equal(3, failed);
        NamedDifferences.Check(differences, new NamedDifference("an AI unit whose move is refused stays aboard its carrier (the reply sends armor a1-t2 from its ship at sea to 835f58fffffffff, and the move check refuses it with: armor can move at most 2 hex(es))", "battle-match/quiet-front turn 8 opponent: cargo: the port has 3 rows and the reference 2; only the port [a1-t2|a1-n1], only the reference []"));
    }

    /// <summary>The battle consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Replays each consultation inside a battle from the battle that was open before it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The counted consultations and failed calls, and no difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task EveryBattleConsultationAsksAndAnswersAsInTheReference()
    {
        (int replayed, int failed, List<string> differences) = await RunAsync(step => step.Json.TryGetProperty("beat", out _), BattleAsync);
        Assert.Equal(95, replayed);
        Assert.Equal(7, failed);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {replayed} consultations:\n{string.Join("\n", differences.Take(25))}");
    }

    /// <summary>A changed row after a consultation is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the replay can fail: one stored value after a strategic consultation is changed, and the comparison must name it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference for the exported step, and at least one for the changed copy.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AChangedRowAfterAConsultationIsReported()
    {
        ReplayMatch replay = Open(ExportedBattleMatch.MatchNames[0]);
        var kind = new ReplayKind(ExportedBattleMatch.Text, true, AiComparison.AllTables, (match, step) => BattleMatchStates.Build(match.Map, match.Start, match.Match, step.Before));
        ExportedAiStep step = replay.Match.Steps.First(candidate => candidate.Kind == "consult" && !candidate.Json.TryGetProperty("beat", out _) && !ConsultationReplayTests.FailedCall(candidate) && candidate.After.Of("units").Length > 0);
        Assert.Empty(await ConsultationReplayTests.ReplayAsync(replay, step, kind));
        System.Text.Json.Nodes.JsonObject row = System.Text.Json.Nodes.JsonNode.Parse(step.After.Of("units")[0].GetRawText())?.AsObject() ?? throw new InvalidOperationException("No unit row.");
        row["h3_index"] = "8001fffffffffff";
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(row.ToJsonString());
        ExportedAiStep changed = step with { After = step.After with { Rows = step.After.Rows.SetItem("units", step.After.Of("units").SetItem(0, document.RootElement.Clone())) } };
        Assert.NotEmpty(await ConsultationReplayTests.ReplayAsync(replay, changed, kind));
    }

    private static ReplayMatch Open(string name)
    {
        ExportedAiMatch match = ExportedBattleMatch.Match(name);
        (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
        return new ReplayMatch(name, map, start, AiStates.NamesOf(match), match);
    }

    private static async Task<(int Replayed, int Failed, List<string> Differences)> RunAsync(Func<ExportedAiStep, bool> include, Func<ReplayMatch, ExportedAiStep, Task<List<string>>> replay)
    {
        int replayed = 0;
        int failed = 0;
        List<string> differences = [];
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            ReplayMatch match = Open(name);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match.Match).Where(include))
            {
                replayed++;
                failed += ConsultationReplayTests.FailedCall(step) ? 1 : 0;
                differences.AddRange(await replay(match, step));
            }
        }

        return (replayed, failed, differences);
    }

    private static async Task<List<string>> BattleAsync(ReplayMatch replay, ExportedAiStep step)
    {
        MatchState state = BattleMatchStates.Build(replay.Map, replay.Start, replay.Match, step.Before);
        Battle battle = state.Battle ?? throw new InvalidDataException($"{replay.Name}: no open battle before a battle consultation.");
        return await BattleConsultationReplayTests.ReplayAsync(replay, step, (state, battle), ExportedBattleMatch.Text, (true, null));
    }
}
