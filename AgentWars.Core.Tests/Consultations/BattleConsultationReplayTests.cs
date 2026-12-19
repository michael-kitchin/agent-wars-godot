using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Briefing;
using AgentWars.Core.Tests.Replies;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Replays every recorded battle consultation against the port's consultation.</summary>
/// <remarks>
/// <para>Purpose: Proves that the port asks the model what the reference asks, in the same rounds, and turns the replies into the same orders and the same stored state.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: No differences over every recorded consultation.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleConsultationReplayTests
{
    /// <summary>The model that the replay consults.</summary>
    /// <remarks>
    /// <para>Purpose: A made-up key and model, because the replies are scripted.</para>
    /// <para>When to use: Passed to each consultation.</para>
    /// <para>Expected outcome: A seat model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    /// <summary>Replays every consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Runs each recorded consultation with the recorded replies and compares each request, the orders and the state it left.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryRecordedBattleConsultationAsksAndAnswersAsInTheReference()
    {
        List<string> differences = [];
        int replayed = 0;
        int failedCalls = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "consult"))
            {
                replayed++;
                failedCalls += ConsultationReplayTests.FailedCall(step) ? 1 : 0;
                differences.AddRange(await ReplayAsync(name, map, start, names, step));
            }
        }

        Assert.Equal(21, replayed);
        Assert.Equal(1, failedCalls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {replayed} consultations:\n{string.Join("\n", differences.Take(25))}");
    }

    /// <summary>Replays one consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the battle as it stood before the recorded consultation and serves its recorded replies.</para>
    /// <para>When to use: By the test, once for each recorded consultation.</para>
    /// <para>Expected outcome: The differences found, none when the consultation matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match's name.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="start">The match's opening state.</param>
    /// <param name="names">The seats' names.</param>
    /// <param name="step">The recorded consultation.</param>
    private static async Task<List<string>> ReplayAsync(string name, GameMap map, MatchState start, string[] names, ExportedAiStep step)
    {
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        MatchState state = AiStates.Build(map, start, names, step.Before);
        using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
        Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
        string label = $"{name} {seatName} beat {battle.Beat}";
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        JsonElement recorded = step.Json.GetProperty("prompt");
        string system = ExportedBattleAi.Text(recorded[0][1]);
        ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
        var settings = new ConsultSettings(groups, false, Messages: true, Battle: new BattleConsultInput([.. ExportedBattleBriefingTests.NotesOf(step, seatName, battle, state, names)]));
        var workspace = new ConsultWorkspace(map, state with { Battle = battle }, seat);
        ModelFacts facts = ConsultationReplayTests.FactsOf(step, system, recorded.GetArrayLength());
        ImmutableArray<JsonElement> exchanges = [.. step.Json.GetProperty("exchanges").EnumerateArray()];
        List<string> found = [];
        int previousCount = 0;
        var calls = new ScriptedModelCalls(facts, (index, request) =>
        {
            if (index >= exchanges.Length)
            {
                found.Add($"{label}: asked {index + 1} times, the reference {exchanges.Length}");
                return ChatResult.Failure("no more replies");
            }

            ConsultationReplayTests.CheckRequest(found, label, index, request, (exchanges[index], step, ExportedBattleAi.Text), facts, previousCount);
            previousCount = request.Messages.Length;
            return ChatResult.Success(ConsultationReplayTests.CompletionOf(exchanges[index].GetProperty("reply")));
        });

        ConsultResult result = await new Consultation(calls).RunAsync(workspace, Model, settings, TestContext.Current.CancellationToken);
        if (calls.Requests.Count != exchanges.Length)
        {
            found.Add($"{label}: asked {calls.Requests.Count} times, the reference {exchanges.Length}");
        }

        CompareAnswer(found, label, result, step.Json.GetProperty("answer"), workspace, battle, seat);
        if (result.Outcome is not null)
        {
            // Every table is compared except propaganda: the replay does not make the battle's broadcasts that the reference stores there.
            found.AddRange(AiComparison.Differences(label, map, workspace.State, names, step.After, [.. AiComparison.TalkTables.Where(table => table != "propaganda")]));
        }

        return found;
    }

    /// <summary>Compares the consultation's result with the recorded answer.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the way the consultation ended and, for a finished one, the orders, the drop reasons, the exit, the strategy and the broadcast.</para>
    /// <para>When to use: By the test, after a replay.</para>
    /// <para>Expected outcome: Each difference is added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list of differences.</param>
    /// <param name="label">What the consultation is called in a message.</param>
    /// <param name="result">The port's result.</param>
    /// <param name="answer">The recorded answer.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="battle">The battle before the beat.</param>
    /// <param name="seat">The consulted seat.</param>
    private static void CompareAnswer(List<string> found, string label, ConsultResult result, JsonElement answer, ConsultWorkspace workspace, Battle battle, SeatId seat)
    {
        if (!answer.GetProperty("success").GetBoolean())
        {
            string error = answer.GetProperty("error").GetString() ?? string.Empty;
            if (result.Kind != ConsultOutcomeKind.Failed || result.Error != error)
            {
                found.Add($"{label}: ended {result.Kind} {result.Error}, wanted the failure {error}");
            }

            ConsultationReplayTests.CompareToolCounts(found, label, result, answer);
            return;
        }

        if (result.Outcome?.BattleOrders is not { } orders)
        {
            found.Add($"{label}: ended {result.Kind} with no orders, wanted orders");
            return;
        }

        ExportedBattleReplyTests.Same(found, label, "moves", [.. orders.Moves.Select(row => $"{row.Unit}>{row.To}")], ExportedBattleReplyTests.Rows(answer, "orders", "toH3Index"));
        ExportedBattleReplyTests.Same(found, label, "ranged", [.. orders.Ranged.Select(row => $"{row.Unit}>{row.Target}")], ExportedBattleReplyTests.Rows(answer, "rangedAttacks", "targetH3Index"));
        ExportedBattleReplyTests.Same(found, label, "strikes", [.. orders.Strikes.Select(row => $"{row.Unit}>{row.Target}")], ExportedBattleReplyTests.Rows(answer, "airStrikes", "targetH3Index"));
        ExportedBattleReplyTests.Same(found, label, "ferries", [.. orders.Ferries.Select(row => $"{row.Unit}>{row.Destination}")], ExportedBattleReplyTests.Rows(answer, "ferryOrders", "destinationH3Index"));
        ExportedBattleReplyTests.Same(found, label, "drops", [.. orders.Drops.Select(row => $"{row.Unit}>{row.Target}")], ExportedBattleReplyTests.Rows(answer, "airDropOrders", "targetH3Index"));
        ExportedBattleReplyTests.Same(found, label, "reasons", [.. result.Outcome.DropReasons], answer.TryGetProperty("dropReasons", out JsonElement reasons) ? [.. reasons.EnumerateArray().Select(row => row.GetString() ?? string.Empty)] : []);
        ConsultationReplayTests.CompareToolCounts(found, label, result, answer);
        bool exit = answer.TryGetProperty("exitBattle", out JsonElement flag) && flag.ValueKind == JsonValueKind.True;
        if (orders.ExitBattle != exit)
        {
            found.Add($"{label}: exit differs, wanted {exit}");
        }

        string wantedStrategy = answer.GetProperty("strategy").GetString() ?? string.Empty;
        string wantedPropaganda = answer.GetProperty("propaganda").GetString() ?? string.Empty;
        BattleBeatEntry? entry = workspace.State.Seats.First(candidate => candidate.Id == seat).Memory.BattleBeats.FirstOrDefault(row => row.Battle == battle.Id && row.Beat == battle.Beat);
        if (entry is null || !string.Equals(entry.Strategy, wantedStrategy, StringComparison.Ordinal) || !string.Equals(entry.Propaganda, ReplyReader.CleanPropaganda(wantedPropaganda), StringComparison.Ordinal))
        {
            found.Add($"{label}: the beat entry differs from the strategy and broadcast of the answer");
        }
    }

    /// <summary>A changed row of the tables after a consultation is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the replay can fail: the same consultation that matches is replayed against tables in which one callback row has another turn, and the difference must show.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference for the recorded tables, and at least one for the changed ones.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AChangedRowAfterAConsultationIsReported()
    {
        ExportedAiMatch match = ExportedBattleAi.Match("truce");
        (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = match.Steps.First(candidate => candidate.Kind == "consult" && !ConsultationReplayTests.FailedCall(candidate) && candidate.After.Of("ai_callback_subscriptions").Length > 0);
        Assert.Empty(await ReplayAsync("truce", map, start, names, step));

        System.Text.Json.Nodes.JsonObject row = System.Text.Json.Nodes.JsonNode.Parse(step.After.Of("ai_callback_subscriptions")[0].GetRawText())?.AsObject() ?? throw new InvalidOperationException("No callback row.");
        row["subscribed_turn"] = (row["subscribed_turn"]?.GetValue<int>() ?? 0) + 7;
        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(row.ToJsonString());
        ExportedAiStep changed = step with { After = step.After with { Rows = step.After.Rows.SetItem("ai_callback_subscriptions", step.After.Of("ai_callback_subscriptions").SetItem(0, document.RootElement.Clone())) } };

        Assert.NotEmpty(await ReplayAsync("truce", map, start, names, changed));
    }
}
