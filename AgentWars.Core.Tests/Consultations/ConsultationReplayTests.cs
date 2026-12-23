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
using AgentWars.Core.Turns;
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
    /// <summary>The cause that the listed operation differences name.</summary>
    /// <remarks>
    /// <para>Purpose: Operations are planned with the enemy units in sight, so a reply that names another row of the Operation Options table launches another objective.</para>
    /// <para>When to use: In the lists of differences that this test checks.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OperationsInSight = "a reply names another objective because the seat plans with the enemy units it sees";

    /// <summary>The model of the seat in every replay.</summary>
    /// <remarks>
    /// <para>Purpose: A seat model that needs no real key or service.</para>
    /// <para>When to use: As the model argument of the consultation.</para>
    /// <para>Expected outcome: The model test/model with a fake key, no effort and the throughput provider sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    /// <summary>Writes a JSON value as compact text with the keys of every object in ordinal order.</summary>
    /// <remarks>
    /// <para>Purpose: Messages from the export and from the port may list their keys in different orders, and only their content must be equal.</para>
    /// <para>When to use: By CheckRequest when it compares messages.</para>
    /// <para>Expected outcome: A compact JSON string with sorted keys at every depth. Arrays keep their order and null becomes the text null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The JSON value, or null.</param>
    internal static string Canonical(JsonNode? node) => node switch
    {
        JsonObject record => "{" + string.Join(",", record.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"\"{pair.Key}\":{Canonical(pair.Value)}")) + "}",
        JsonArray list => "[" + string.Join(",", list.Select(Canonical)) + "]",
        null => "null",
        _ => node.ToJsonString(),
    };

    /// <summary>Replays all 140 exported consultations and compares each request and each result with the export.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the whole consultation flow against the reference: what is asked, in what order, and what the answer and the tables become.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: 140 consultations are replayed, and no difference remains except the one islands move that the comment in the body explains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryExportedConsultationAsksAndAnswersAsInTheReference()
    {
        List<string> differences = [];
        int replayed = 0;
        int failedCalls = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ReplayMatch match = ReplayMatch.Of(ExportedAi.Match(name));
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match.Match))
            {
                replayed++;
                failedCalls += FailedCall(step) ? 1 : 0;
                differences.AddRange(await ReplayAsync(match, step, new ReplayKind(ExportedAi.Text, false, AiComparison.AllTables)));
            }
        }

        // One known difference: in the islands match, turn 4 of the second AI, two armored units march one hex further than the reference's route ends its first turn. The route is the same in both. The reference gives the armor a range of 1 on that turn, because the pathfinding session that the turn's operations tick built has units with no weather tags and the later routes of the seat reuse it (A Reference Bug the Port Does Not Copy, in doc/combat-rules-v4.md). The port reads the units' tags, so the armor has a range of 2. The golden tables do not say that the tick assigned an order that turn, so the port cannot copy the cache from them.
        differences.RemoveAll(line => line.StartsWith("islands turn 4 opponent2: moves differ", StringComparison.Ordinal));
        Assert.Equal(140, replayed);
        Assert.Equal(7, failedCalls);
        NamedDifferences.Check(StoredOperationDifferences.Reduce(differences),
            new NamedDifference("an AI unit whose move is refused stays aboard its carrier (the reply sends passenger a2-i2 from its port hex to 831865fffffffff, and the move check refuses it with: infantry can move at most 1 hex(es))", "europe turn 2 opponent2: cargo: the port has 2 rows and the reference 1; only the port [a2-i2|a2-n2], only the reference []"),
            new NamedDifference(OperationsInSight, "europe turn 7 opponent3 operations [opponent3-op7].objectiveH3: port \"831fb4fffffffff\", reference \"831f90fffffffff\""),
            new NamedDifference(OperationsInSight, "europe turn 7 opponent3 operations [opponent3-op7].landingH3: port \"83196bfffffffff\", reference \"831fb1fffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 9 opponent operations [opponent-op9].objectiveH3: port \"811ebffffffffff\", reference \"8131bffffffffff\""));
    }

    /// <summary>Tells whether the reference's call of a consultation failed.</summary>
    /// <remarks>
    /// <para>Purpose: A failed call applies no answer, and the replays compare its tables after the event evaluation. The tests count these consultations so that none can drop out unseen.</para>
    /// <para>When to use: By the replay tests, once for each consultation.</para>
    /// <para>Expected outcome: True when the exported answer has success false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation step.</param>
    internal static bool FailedCall(ExportedAiStep step) => !step.Json.GetProperty("answer").GetProperty("success").GetBoolean();

    /// <summary>Replays one exported consultation with the exported replies and lists where it differs.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the state, the workspace and the scripted service from the export, so each call can be checked as it is made.</para>
    /// <para>When to use: Once for each exported consultation.</para>
    /// <para>Expected outcome: The differences found in the requests, the number of calls, the answer and the tables, or an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The match: its name, map, opening state and seat names.</param>
    /// <param name="step">The exported consultation step.</param>
    /// <param name="kind">How the exported text is read, whether messages are on, and which tables are compared.</param>
    /// <param name="capture">Receives the state that the consultation leaves, for a test that plays a match on from its own states.</param>
    internal static async Task<List<string>> ReplayAsync(ReplayMatch replay, ExportedAiStep step, ReplayKind kind, Action<MatchState>? capture = null)
    {
        (string name, GameMap map, MatchState start, string[] names, _) = replay;
        int turn = step.Json.GetProperty("turn").GetInt32();
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        string label = $"{name} turn {turn} {seatName}";
        MatchState state = kind.Build?.Invoke(replay, step) ?? AiStates.Build(map, start, names, step.Before);
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        state = ContactsTakenLikeTheReference(NumberedLikeTheReference(state, seat, seatName, step), seat);
        string system = kind.Text(step.Json.GetProperty("prompt")[0][1]);
        ImmutableArray<string> listed = ExportedPromptFacts.ListedTools(system);
        ToolFlags flags = ToolGroups.FlagsFor(listed);
        int promptLength = step.Json.GetProperty("prompt").GetArrayLength();
        ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
        var settings = new ConsultSettings { EnabledGroups = groups, UsePrecomputation = step.Json.GetProperty("usePrecomputation").GetBoolean(), StructuredOutputs = !system.Contains("Submit your final JSON only", StringComparison.Ordinal), JoinSituation = promptLength == 2, ToolCalling = listed.Length > 0, Messages = kind.Messages };
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat, withBattleView: false);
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

            CheckRequest(found, label, index, request, (exchanges[index], step, kind.Text), facts, previousCount);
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
            found.AddRange(AiComparison.Differences(label, map, workspace.State, names, step.After, kind.Tables));
            capture?.Invoke(workspace.State);
        }
        else if (result.Kind == ConsultOutcomeKind.Failed)
        {
            // A failed call applies no answer and does not clear the combat marks that the event evaluation adds, so the evaluation runs first, as it does in the reference before it asks.
            MatchState evaluated = EvaluatedBefore(replay, step, workspace.State, seat, flags);
            found.AddRange(AiComparison.Differences(label, map, evaluated, names, step.After, kind.Tables));
            capture?.Invoke(evaluated);
        }
        else
        {
            capture?.Invoke(workspace.State);
        }

        return found;
    }

    /// <summary>Runs the event evaluation that precedes a consultation, for a consultation that failed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference evaluates the triggers before it asks, so the seat's combat marks and contacts change even when the call fails. The replay starts at the call and so runs the evaluation itself.</para>
    /// <para>When to use: After a consultation that ended in a failure.</para>
    /// <para>Expected outcome: The state after ConsultEvents.Evaluate, with the facts of the turn before the consultation and the seat's attack mix as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The match.</param>
    /// <param name="step">The exported consultation step.</param>
    /// <param name="state">The state after the failed call.</param>
    /// <param name="seat">The seat that was consulted.</param>
    /// <param name="flags">The tool flags that the consultation had.</param>
    private static MatchState EvaluatedBefore(ReplayMatch replay, ExportedAiStep step, MatchState state, SeatId seat, ToolFlags flags)
    {
        JsonElement? row = ExportedTurnFacts.RowBefore(replay.Match, step);
        TurnFacts? facts = state.TurnNumber <= 1 || row is null ? null : ExportedTurnFacts.Of(state, replay.Names, row.Value);
        MatchState evaluated = ConsultEvents.Evaluate(replay.Map, state, seat, facts, ConsultMode.Events, flags.OrdersEnabled).State;

        // The reference keeps the attack mix in the memory of its process and the port writes it to the match file as the commander config key attack_mixes, so the tables cannot show it. ConsultEventsTests compares the mix itself.
        MatchSeat before = state.Seats.First(candidate => candidate.Id == seat);
        return evaluated.WithSeat(seat, own => own with { Memory = own.Memory with { LastAttackMix = before.Memory.LastAttackMix } });
    }

    /// <summary>Clears the consulted seat's new contacts, as the reference does when it decides whether to consult.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads and clears a seat's new contacts when it evaluates the triggers (consumeFogNewContactsForPlayer in afterResolution.ts), and the port does the same in ConsultEvents.Evaluate. The replays start at the consultation itself, so they do that step here and then compare the contacts table like any other.</para>
    /// <para>When to use: Before a consultation or a reply replay starts, for the seat that is consulted only.</para>
    /// <para>Expected outcome: The state with no new contacts for that seat. The contacts of every other seat are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state before the consultation.</param>
    /// <param name="seat">The seat that is consulted.</param>
    internal static MatchState ContactsTakenLikeTheReference(MatchState state, SeatId seat) =>
        state.WithSeat(seat, own => own with { Memory = own.Memory with { NewContacts = [] } });

    /// <summary>Gives the seat's next hire order the number the reference's database gave it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference numbers hire orders across the whole match and the port numbers them for each seat, so a reply that cancels an order by its number meets a different order. The first number of a new order is taken from the stored result.</para>
    /// <para>When to use: Before a consultation is replayed.</para>
    /// <para>Expected outcome: The state with the seat's next hire number set, or the same state when the consultation placed no order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state before the consultation.</param>
    /// <param name="seat">The seat that is consulted.</param>
    /// <param name="seatName">The reference's name for the seat.</param>
    /// <param name="step">The exported consultation step.</param>
    internal static MatchState NumberedLikeTheReference(MatchState state, SeatId seat, string seatName, ExportedAiStep step)
    {
        HashSet<int> before = [.. step.Before.Of("res_s_hire_orders").Select(row => row.GetProperty("id").GetInt32())];
        int[] added = [.. step.After.Of("res_s_hire_orders").Where(row => row.GetProperty("player_id").GetString() == seatName).Select(row => row.GetProperty("id").GetInt32()).Where(id => !before.Contains(id))];
        return added.Length == 0 ? state : state.WithSeat(seat, own => own with { NextHireNumber = added.Min() });
    }

    /// <summary>Builds the facts of the model from what the export recorded about it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's requests depended on what the model supported, which the export keeps as a list of parameters and in the style of its system prompt.</para>
    /// <para>When to use: By ReplayAsync.</para>
    /// <para>Expected outcome: Facts whose profile has the tools, the tool choice and the structured outputs that the export implies, and that join the opening messages when the prompt had two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation step.</param>
    /// <param name="system">The system message of the export.</param>
    /// <param name="promptLength">The number of messages in the exported prompt.</param>
    internal static ModelFacts FactsOf(ExportedAiStep step, string system, int promptLength)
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

    /// <summary>Compares one request of the port with one exported exchange.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the request the way the reference sent it: the tool choice, whether tools were offered, the response format and the messages added.</para>
    /// <para>When to use: By the scripted service of ReplayAsync, before it gives the exported reply.</para>
    /// <para>Expected outcome: Lines added to the list for each difference. Nothing is added when the request matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list that receives the differences.</param>
    /// <param name="label">Names the match, the turn and the seat.</param>
    /// <param name="index">The zero-based number of the call.</param>
    /// <param name="request">The request of the port.</param>
    /// <param name="source">The exported exchange, its consultation step and the reader of the exported text.</param>
    /// <param name="facts">The facts of the model.</param>
    /// <param name="previousCount">The number of messages in the previous request.</param>
    internal static void CheckRequest(List<string> found, string label, int index, ChatRequest request, (JsonElement Exchange, ExportedAiStep Step, Func<JsonElement, string> Text) source, ModelFacts facts, int previousCount)
    {
        (JsonElement exchange, ExportedAiStep step, Func<JsonElement, string> text) = source;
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

        ImmutableArray<JsonNode> wanted = index == 0 ? PromptMessages(step, text) : [.. exchange.GetProperty("added").EnumerateArray().Select(added => MessageOf(added, text))];
        int offset = index == 0 ? 0 : previousCount;
        if (request.Messages.Length != offset + wanted.Length)
        {
            found.Add($"{label} call {index}: {request.Messages.Length} messages, wanted {offset + wanted.Length}");
            return;
        }

        for (int position = 0; position < wanted.Length; position++)
        {
            JsonNode wantedMessage = wanted[position];
            if (index == 0)
            {
                string? portContent = Anonymous(request.Messages[offset + position])["content"]?.GetValue<string>();
                wantedMessage = new JsonObject { ["role"] = wantedMessage["role"]?.GetValue<string>(), ["content"] = ElectronPrompt.Message(label, position, wantedMessage["content"]?.GetValue<string>() ?? string.Empty, portContent) };
            }

            string got = Canonical(Anonymous(request.Messages[offset + position]));
            string want = Canonical(Anonymous(wantedMessage));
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
    /// <summary>Copies a message and sets the entry and order numbers in its text to 0.</summary>
    /// <remarks>
    /// <para>Purpose: The reference numbers queue entries and hire orders across the whole match and the port numbers them from one, so only the rest of a tool result can be compared.</para>
    /// <para>When to use: By CheckRequest, for the message of each side.</para>
    /// <para>Expected outcome: A copy with every entryId and orderId in the content replaced by 0. The original is not changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message to copy.</param>
    internal static JsonObject Anonymous(JsonNode message)
    {
        JsonObject copy = (JsonObject)message.DeepClone();
        if (copy["content"] is JsonValue value && value.TryGetValue(out string? text))
        {
            copy["content"] = EntryNumbers().Replace(text, "\"$1\":0");
        }

        return copy;
    }

    /// <summary>Finds the entry and order numbers in a tool result.</summary>
    /// <remarks>
    /// <para>Purpose: Lets Anonymous blank the numbers that differ by design.</para>
    /// <para>When to use: By Anonymous.</para>
    /// <para>Expected outcome: A regular expression that matches an entryId or an orderId and its number, and captures the name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("\"(entryId|orderId)\":\\d+")]
    private static partial Regex EntryNumbers();

    /// <summary>Reads the opening messages from an exported consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The first request has to carry the exported prompt.</para>
    /// <para>When to use: By CheckRequest for the first call.</para>
    /// <para>Expected outcome: One message with a role and text content for each prompt row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported consultation step.</param>
    /// <param name="text">Reads the exported text.</param>
    internal static ImmutableArray<JsonNode> PromptMessages(ExportedAiStep step, Func<JsonElement, string> text) =>
    [
        .. step.Json.GetProperty("prompt").EnumerateArray().Select(message => (JsonNode)new JsonObject { ["role"] = message[0].GetString(), ["content"] = text(message[1]) }),
    ];

    /// <summary>Rebuilds one message that the export recorded as added to the conversation.</summary>
    /// <remarks>
    /// <para>Purpose: Later requests carry only the messages added since the last one.</para>
    /// <para>When to use: By CheckRequest for every call after the first.</para>
    /// <para>Expected outcome: A message with the exported properties. A null content stays null and any other content is read as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="added">The exported message.</param>
    /// <param name="text">Reads the exported text.</param>
    internal static JsonObject MessageOf(JsonElement added, Func<JsonElement, string> text)
    {
        var record = new JsonObject();
        foreach (JsonProperty property in added.EnumerateObject())
        {
            record[property.Name] = property.Name switch
            {
                "content" when property.Value.ValueKind == JsonValueKind.Null => null,
                "content" => JsonValue.Create(text(property.Value)),
                _ => JsonNode.Parse(property.Value.GetRawText()),
            };
        }

        return record;
    }

    /// <summary>Turns an exported reply into the completion that the scripted service returns.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the consultation the same replies the reference got.</para>
    /// <para>When to use: By the scripted service of ReplayAsync.</para>
    /// <para>Expected outcome: A completion with the reply's tool calls and content, marked as having a message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">The exported reply.</param>
    internal static ChatCompletion CompletionOf(JsonElement reply)
    {
        ImmutableArray<ChatToolCall> calls = reply.TryGetProperty("tool_calls", out JsonElement list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(call => new ChatToolCall(call.GetProperty("id").GetString() ?? string.Empty, call.GetProperty("function").GetProperty("name").GetString() ?? string.Empty, call.GetProperty("function").GetProperty("arguments").GetString() ?? string.Empty))]
            : [];
        string? content = reply.TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null;
        return new ChatCompletion { Content = content, ToolCalls = calls, HasMessage = true };
    }

    /// <summary>Compares the result of the consultation with the exported answer.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the end of the flow: the failure text, the orders by kind, the drop reasons, the strategy and the tool counts.</para>
    /// <para>When to use: By ReplayAsync after the consultation ran.</para>
    /// <para>Expected outcome: Lines added to the list for each difference. Nothing is added when the result matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list that receives the differences.</param>
    /// <param name="label">Names the match, the turn and the seat.</param>
    /// <param name="result">The result of the port.</param>
    /// <param name="answer">The exported answer.</param>
    internal static void CompareAnswer(List<string> found, string label, ConsultResult result, JsonElement answer)
    {
        bool success = answer.GetProperty("success").GetBoolean();
        if (!success)
        {
            string error = answer.GetProperty("error").GetString() ?? string.Empty;
            if (result.Kind != ConsultOutcomeKind.Failed || result.Error != error)
            {
                found.Add($"{label}: ended {result.Kind} {result.Error}, wanted the failure {error}");
            }

            // A failed consultation keeps the counts of the groups it used, the precomputation count included, and has no events count.
            CompareToolCounts(found, label, result, answer);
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
            found.Add($"{label}: the drop reasons differ, {outcome.DropReasons.Length} against {reasons.Length}: port-only [{string.Join(" | ", outcome.DropReasons.Except(reasons, StringComparer.Ordinal))}] reference-only [{string.Join(" | ", reasons.Except(outcome.DropReasons, StringComparer.Ordinal))}]");
        }

        if (answer.TryGetProperty("strategy", out JsonElement strategy) && outcome.Strategy != strategy.GetString())
        {
            found.Add($"{label}: the strategy text differs");
        }

        CompareToolCounts(found, label, result, answer);
    }

    /// <summary>Compares the tool group counts of the result with the exported ones.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's Commanders tab shows these counts, including the precomputation count and the events count, so each group the reference counted must be counted by the port, with the same number.</para>
    /// <para>When to use: By the replays, after a consultation that applied an answer.</para>
    /// <para>Expected outcome: A line for each exported group that the port lacks or counts differently. A group that only the port has is reported when its count is not 0, because the port lists every group of its registry with 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list that receives the lines.</param>
    /// <param name="label">Names the match, the turn and the seat.</param>
    /// <param name="result">The result of the port.</param>
    /// <param name="answer">The exported answer.</param>
    internal static void CompareToolCounts(List<string> found, string label, ConsultResult result, JsonElement answer)
    {
        foreach (JsonProperty group in answer.GetProperty("toolInvocationCounts").EnumerateObject())
        {
            if (!result.ToolCounts.TryGetValue(group.Name, out int used))
            {
                found.Add($"{label}: the reference counts the group {group.Name} and the port has no such group");
            }
            else if (used != group.Value.GetInt32())
            {
                found.Add($"{label}: group {group.Name} used {used} times, wanted {group.Value.GetInt32()}");
            }
        }

        JsonElement exported = answer.GetProperty("toolInvocationCounts");
        foreach (KeyValuePair<string, int> own in result.ToolCounts.Where(pair => pair.Value != 0 && !exported.TryGetProperty(pair.Key, out _)))
        {
            found.Add($"{label}: the port counts {own.Value} uses of the group {own.Key} and the reference none");
        }
    }

    /// <summary>Adds a line when two lists of orders are not equal.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps CompareAnswer short, since each kind of order is compared the same way.</para>
    /// <para>When to use: By CompareAnswer for the moves, ranged attacks, strikes, ferries, boardings, missiles and drops.</para>
    /// <para>Expected outcome: Nothing when the lists are equal. Otherwise one line with the kind of order and the two lengths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list that receives the line.</param>
    /// <param name="label">Names the match, the turn and the seat.</param>
    /// <param name="what">Names the kind of order.</param>
    /// <param name="got">The orders of the port.</param>
    /// <param name="wanted">The exported orders.</param>
    private static void Same<T>(List<string> found, string label, string what, ImmutableArray<T> got, ImmutableArray<T> wanted)
    {
        if (!got.SequenceEqual(wanted))
        {
            found.Add($"{label}: {what} differ, {got.Length} against {wanted.Length}");
        }
    }
}
