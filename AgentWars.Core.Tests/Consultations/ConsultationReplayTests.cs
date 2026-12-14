using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Replays every exported consultation through the consultation flow.</summary>
/// <remarks>
/// <para>Purpose: Proves that each request, in order, and each outcome equal the reference's, with the replies the reference got.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every request has the exported tool choice, tool offer, format and added messages, and every result equals the exported answer and tables.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ConsultationReplayTests
{
    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    private static string Canonical(JsonNode? node) => node switch
    {
        JsonObject record => "{" + string.Join(",", record.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"\"{pair.Key}\":{Canonical(pair.Value)}")) + "}",
        JsonArray list => "[" + string.Join(",", list.Select(Canonical)) + "]",
        null => "null",
        _ => node.ToJsonString(),
    };

    [Fact]
    public async Task EveryExportedConsultationAsksAndAnswersAsInTheReference()
    {
        List<string> differences = [];
        int replayed = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                replayed++;
                differences.AddRange(await ReplayAsync(name, map, start, names, step));
            }
        }

        // One known difference: in the islands match, turn 4 of the second AI, two armored units march one hex further than the reference's route ends its first turn. The route is the same in both. The reference gives the armor a range of 1 on that turn, because the pathfinding session that the turn's operations tick built has units with no weather tags and the later routes of the seat reuse it (Reference Bugs Kept Until the End of the Port, item 8 in doc/combat-rules-v4.md). The port reads the units' tags, so the armor has a range of 2. The golden tables do not say that the tick assigned an order that turn, so the port cannot copy the cache from them.
        differences.RemoveAll(line => line.StartsWith("islands turn 4 opponent2: moves differ", StringComparison.Ordinal));
        Assert.Equal(140, replayed);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {replayed} consultations:\n{string.Join("\n", differences.Take(25))}");
    }

    private static async Task<List<string>> ReplayAsync(string name, GameMap map, MatchState start, string[] names, ExportedAiStep step)
    {
        int turn = step.Json.GetProperty("turn").GetInt32();
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        string label = $"{name} turn {turn} {seatName}";
        MatchState state = AiStates.Build(map, start, names, step.Before);
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        string system = ExportedConsultations.SystemPrompt(step);
        ImmutableArray<string> listed = ExportedPromptFacts.ListedTools(system);
        ToolFlags flags = ToolGroups.FlagsFor(listed);
        int promptLength = step.Json.GetProperty("prompt").GetArrayLength();
        ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
        var settings = new ConsultSettings(groups, step.Json.GetProperty("usePrecomputation").GetBoolean());
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
        ModelFacts facts = FactsOf(step, system, promptLength);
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

            CheckRequest(found, label, index, request, exchanges[index], step, facts, previousCount);
            previousCount = request.Messages.Length;
            return ChatResult.Success(CompletionOf(exchanges[index].GetProperty("reply")));
        });

        ConsultResult result = await new Consultation(calls).RunAsync(workspace, Model, settings, TestContext.Current.CancellationToken);
        if (calls.Requests.Count != exchanges.Length)
        {
            found.Add($"{label}: asked {calls.Requests.Count} times, the reference {exchanges.Length}");
        }

        CompareAnswer(found, label, result, step.Json.GetProperty("answer"));
        if (result.Outcome is not null)
        {
            found.AddRange(AiComparison.Differences(label, map, workspace.State, names, step.After, AiComparison.AllTables).Where(line => !line.Contains("fog_new_contacts", StringComparison.Ordinal) && !line.Contains("ai_combat", StringComparison.Ordinal)));
        }

        return found;
    }

    private static ModelFacts FactsOf(ExportedAiStep step, string system, int promptLength)
    {
        string[]? supported = step.Json.TryGetProperty("parameters", out JsonElement parameters) && parameters.ValueKind == JsonValueKind.Array
            ? [.. parameters.EnumerateArray().Select(item => item.GetString() ?? string.Empty)]
            : null;
        RequestProfile profile = supported is null ? RequestProfile.Baseline : RequestProfile.Baseline with
        {
            ToolCalling = supported.Contains("tools"),
            ToolChoice = supported.Contains("tool_choice"),
            StructuredOutputs = supported.Contains("response_format") && supported.Contains("structured_outputs"),
        };
        bool structured = !system.Contains("Submit your final JSON only", StringComparison.Ordinal);
        return new ModelFacts(profile with { StructuredOutputs = structured }, promptLength == 2, false);
    }

    private static void CheckRequest(List<string> found, string label, int index, ChatRequest request, JsonElement exchange, ExportedAiStep step, ModelFacts facts, int previousCount)
    {
        string wantedChoice = exchange.GetProperty("toolChoice").ValueKind == JsonValueKind.Null ? "null" : exchange.GetProperty("toolChoice").GetString() ?? "null";
        string gotChoice = request.ToolChoice is { } choice ? choice.ToString().ToLowerInvariant() : "null";
        if (wantedChoice != gotChoice)
        {
            found.Add($"{label} call {index}: tool choice {gotChoice}, wanted {wantedChoice}");
        }

        if ((request.Tools is not null) != exchange.GetProperty("offersTools").GetBoolean())
        {
            found.Add($"{label} call {index}: tools offered {request.Tools is not null}, wanted {exchange.GetProperty("offersTools").GetBoolean()}");
        }

        bool format = request.ResponseFormat is not null && facts.Profile.StructuredOutputs && !facts.StructuredOutputsRejected;
        if (format != exchange.GetProperty("hasFormat").GetBoolean())
        {
            found.Add($"{label} call {index}: response format {format}, wanted {exchange.GetProperty("hasFormat").GetBoolean()}");
        }

        ImmutableArray<JsonNode> wanted = index == 0 ? PromptMessages(step) : [.. exchange.GetProperty("added").EnumerateArray().Select(MessageOf)];
        int offset = index == 0 ? 0 : previousCount;
        if (request.Messages.Length != offset + wanted.Length)
        {
            found.Add($"{label} call {index}: {request.Messages.Length} messages, wanted {offset + wanted.Length}");
            return;
        }

        for (int position = 0; position < wanted.Length; position++)
        {
            string got = Canonical(Anonymous(request.Messages[offset + position]));
            string want = Canonical(Anonymous(wanted[position]));
            if (got != want)
            {
                int at = 0;
                while (at < got.Length && at < want.Length && got[at] == want[at])
                {
                    at++;
                }

                found.Add($"{label} call {index} message {position}: differs at {at}, got ...{got[Math.Max(0, at - 60)..Math.Min(got.Length, at + 100)]} wanted ...{want[Math.Max(0, at - 60)..Math.Min(want.Length, at + 100)]}");
            }
        }
    }

    // The reference's database numbers queue entries and hire orders across the whole match, and the port numbers them from one, so a tool result is compared without those numbers.
    private static JsonObject Anonymous(JsonNode message)
    {
        JsonObject copy = (JsonObject)message.DeepClone();
        if (copy["content"] is JsonValue value && value.TryGetValue(out string? text))
        {
            copy["content"] = EntryNumbers().Replace(text, "\"$1\":0");
        }

        return copy;
    }

    [GeneratedRegex("\"(entryId|orderId)\":\\d+")]
    private static partial Regex EntryNumbers();

    private static ImmutableArray<JsonNode> PromptMessages(ExportedAiStep step) =>
    [
        .. step.Json.GetProperty("prompt").EnumerateArray().Select(message => (JsonNode)new JsonObject { ["role"] = message[0].GetString(), ["content"] = ExportedAi.Text(message[1]) }),
    ];

    private static JsonNode MessageOf(JsonElement added)
    {
        var record = new JsonObject();
        foreach (JsonProperty property in added.EnumerateObject())
        {
            record[property.Name] = property.Name switch
            {
                "content" when property.Value.ValueKind == JsonValueKind.Null => null,
                "content" => JsonValue.Create(ExportedAi.Text(property.Value)),
                _ => JsonNode.Parse(property.Value.GetRawText()),
            };
        }

        return record;
    }

    private static ChatCompletion CompletionOf(JsonElement reply)
    {
        ImmutableArray<ChatToolCall> calls = reply.TryGetProperty("tool_calls", out JsonElement list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(call => new ChatToolCall(call.GetProperty("id").GetString() ?? string.Empty, call.GetProperty("function").GetProperty("name").GetString() ?? string.Empty, call.GetProperty("function").GetProperty("arguments").GetString() ?? string.Empty))]
            : [];
        string? content = reply.TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null;
        return new ChatCompletion { Content = content, ToolCalls = calls, HasMessage = true };
    }

    private static void CompareAnswer(List<string> found, string label, ConsultResult result, JsonElement answer)
    {
        bool success = answer.GetProperty("success").GetBoolean();
        if (!success)
        {
            string error = answer.GetProperty("error").GetString() ?? string.Empty;
            if (result.Kind != ConsultOutcomeKind.Failed || result.Error != error)
            {
                found.Add($"{label}: ended {result.Kind} {result.Error}, wanted the failure {error}");
            }

            return;
        }

        if (result.Outcome is not { } outcome)
        {
            found.Add($"{label}: ended {result.Kind} with no orders, wanted orders");
            return;
        }

        OrderSet wanted = AiOrderSets.PlanOf(answer);
        Same(found, label, "moves", outcome.Orders.Moves, wanted.Moves);
        Same(found, label, "ranged", outcome.Orders.RangedAttacks, wanted.RangedAttacks);
        Same(found, label, "strikes", outcome.Orders.AirStrikes, wanted.AirStrikes);
        Same(found, label, "ferries", outcome.Orders.Ferries, wanted.Ferries);
        Same(found, label, "boardings", outcome.Orders.Boardings, wanted.Boardings);
        Same(found, label, "missiles", outcome.Orders.MissileLaunches, wanted.MissileLaunches);
        Same(found, label, "drops", outcome.Orders.AirDrops, wanted.AirDrops);
        string[] reasons = answer.TryGetProperty("dropReasons", out JsonElement rows) ? [.. rows.EnumerateArray().Select(row => row.GetString() ?? string.Empty)] : [];
        if (!outcome.DropReasons.SequenceEqual(reasons, StringComparer.Ordinal))
        {
            found.Add($"{label}: the drop reasons differ, {outcome.DropReasons.Length} against {reasons.Length}");
        }

        if (answer.TryGetProperty("strategy", out JsonElement strategy) && outcome.Strategy != strategy.GetString())
        {
            found.Add($"{label}: the strategy text differs");
        }

        foreach (JsonProperty group in answer.GetProperty("toolInvocationCounts").EnumerateObject().Where(group => result.ToolCounts.ContainsKey(group.Name) && group.Name != "precomputation"))
        {
            if (result.ToolCounts[group.Name] != group.Value.GetInt32())
            {
                found.Add($"{label}: group {group.Name} used {result.ToolCounts[group.Name]} times, wanted {group.Value.GetInt32()}");
            }
        }
    }

    private static void Same<T>(List<string> found, string label, string what, ImmutableArray<T> got, ImmutableArray<T> wanted)
    {
        if (!got.SequenceEqual(wanted))
        {
            found.Add($"{label}: {what} differ, {got.Length} against {wanted.Length}");
        }
    }
}
