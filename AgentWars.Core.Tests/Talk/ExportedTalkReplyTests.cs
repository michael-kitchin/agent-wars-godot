using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Replays the talk requests of the four exported talk matches.</summary>
/// <remarks>
/// <para>Purpose: Proves that the request a talk sends, and the result it gives for the exported reply, are the reference's for all 98 talks: 85 spoken, 7 unread and 6 failed.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: No difference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkReplyTests
{
    /// <summary>Plays every talk against a scripted model.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the messages and the response format that were sent, and the result that came back, with the export.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: 98 talks, 85 of them spoken, and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryTalkRequestAndResultIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        int spoken = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "talk"))
            {
                MatchState state = AiStates.Build(map, start, names, step.Before);
                foreach (JsonElement entry in step.Json.GetProperty("spoken").EnumerateArray())
                {
                    count++;
                    string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {entry.GetProperty("seat").GetString()}";
                    SeatId seat = state.Seats[Array.IndexOf(names, entry.GetProperty("seat").GetString())].Id;
                    TalkResult result = await PlayAsync(TalkPromptReader.Read(map, state, seat), ExportedTalk.Text, entry, where, differences);
                    spoken += result.Reply is null ? 0 : 1;
                    differences.AddRange(CompareResult(where, state, names, result, entry.GetProperty("result")));
                }
            }
        }

        Assert.Equal(98, count);
        Assert.Equal(85, spoken);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {count} talks:\n{string.Join("\n", differences.Take(12))}");
    }

    /// <summary>Plays one talk.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the talk to a model that answers with the exported reply, or refuses, and checks the request it got.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The talk's result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">What the talk is written from.</param>
    /// <param name="text">Reads a text of the exported file.</param>
    /// <param name="entry">The exported talk.</param>
    /// <param name="where">Names the talk.</param>
    /// <param name="differences">Receives the differences.</param>
    internal static async Task<TalkResult> PlayAsync(TalkPromptRead prompt, Func<JsonElement, string> text, JsonElement entry, string where, List<string> differences)
    {
        ModelFacts facts = FactsOf(entry);
        bool refused = entry.TryGetProperty("refused", out JsonElement flag) && flag.GetBoolean();
        var calls = new ScriptedModelCalls(facts, (_, _) => refused
            ? ChatResult.Failure("refused")
            : ChatResult.Success(new ChatCompletion { Content = entry.GetProperty("reply").GetString(), HasMessage = true }));
        var model = new SeatModel(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);
        TalkResult result = await TalkRequest.RunAsync(prompt, model, calls, TimeProvider.System, TestContext.Current.CancellationToken);
        if (!entry.TryGetProperty("prompt", out _))
        {
            if (calls.Requests.Count != 0)
            {
                differences.Add($"{where}: {calls.Requests.Count} calls, the reference sent none");
            }

            return result;
        }

        if (calls.Requests.Count != 1)
        {
            differences.Add($"{where}: {calls.Requests.Count} calls");
            return result;
        }

        JsonNode wantedRequest = JsonNode.Parse(text(entry.GetProperty("request"))) ?? new JsonObject();
        ChatRequest got = calls.Requests[0];
        JsonArray wantedMessages = [.. entry.GetProperty("prompt").EnumerateArray().Select(message => (JsonNode?)new JsonObject { ["role"] = message[0].GetString(), ["content"] = text(message[1]) })];
        if (!string.Equals(Canonical(new JsonArray([.. got.Messages.Select(message => (JsonNode?)message.DeepClone())])), Canonical(wantedMessages), StringComparison.Ordinal))
        {
            string a = Canonical(new JsonArray([.. got.Messages.Select(message => (JsonNode?)message.DeepClone())]));
            string w = Canonical(wantedMessages);
            int at = 0;
            while (at < a.Length && at < w.Length && a[at] == w[at])
            {
                at++;
            }

            differences.Add($"{where}: the messages differ at {at}: got ...{a[Math.Max(0, at - 40)..Math.Min(a.Length, at + 80)]} wanted ...{w[Math.Max(0, at - 40)..Math.Min(w.Length, at + 80)]}");
        }

        bool schema = facts.Profile.StructuredOutputs;
        if (!string.Equals(Canonical(got.ResponseFormat), Canonical(schema ? wantedRequest["response_format"] : null), StringComparison.Ordinal))
        {
            differences.Add($"{where}: the response format differs");
        }

        return result;
    }

    /// <summary>Reads what the exported model supported.</summary>
    /// <remarks>
    /// <para>Purpose: A model that lists response_format and structured_outputs gets the schema.</para>
    /// <para>When to use: By <see cref="PlayAsync"/>.</para>
    /// <para>Expected outcome: The facts of the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The exported talk.</param>
    private static ModelFacts FactsOf(JsonElement entry)
    {
        string[] supported = entry.TryGetProperty("parameters", out JsonElement parameters) && parameters.ValueKind == JsonValueKind.Array
            ? [.. parameters.EnumerateArray().Select(item => item.GetString() ?? string.Empty)]
            : [];
        return new ModelFacts(RequestProfile.Baseline with { StructuredOutputs = supported.Contains("response_format") && supported.Contains("structured_outputs") }, false, false);
    }

    /// <summary>Compares a result with the exported one.</summary>
    /// <remarks>
    /// <para>Purpose: A spoken result must hold the same messages, stances and agreements, and a silent one the same reason.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: A line for a difference, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="where">Names the talk.</param>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The reference's seat names.</param>
    /// <param name="got">The port's result.</param>
    /// <param name="wanted">The exported result.</param>
    internal static IEnumerable<string> CompareResult(string where, MatchState state, string[] names, TalkResult got, JsonElement wanted)
    {
        string Name(SeatId id) => names[state.Seats.ToList().FindIndex(seat => seat.Id == id)];
        string? Optional(SeatId? id) => id is { } known ? Name(known) : null;
        if (got.Reply is not { } reply)
        {
            string reason = got.Silence?.ToString() ?? string.Empty;
            string wantedReason = wanted.GetProperty("reason").GetString() ?? string.Empty;
            if (wanted.GetProperty("kind").GetString() != "silent" || !string.Equals(reason.Replace("_", string.Empty, StringComparison.Ordinal), wantedReason.Replace("_", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase))
            {
                yield return $"{where}: silent {reason}, wanted {wanted.GetRawText()}";
            }

            yield break;
        }

        var mine = new JsonObject
        {
            ["messages"] = new JsonArray([.. reply.Messages.Select(message => (JsonNode?)new JsonObject { ["toSeatId"] = Name(message.To), ["text"] = message.Text })]),
            ["stances"] = new JsonArray([.. reply.Stances.Select(stance => (JsonNode?)new JsonObject { ["towardSeatId"] = Name(stance.Toward), ["stance"] = StanceNames.Of(stance.Stance), ["reason"] = stance.Reason, ["trust"] = stance.Trust, ["threat"] = stance.Threat })]),
            ["agreements"] = new JsonArray([.. reply.Agreements.Select(deal => (JsonNode?)new JsonObject
            {
                ["agreementId"] = deal.Id,
                ["withSeatId"] = Name(deal.With),
                ["kind"] = AgreementNames.Of(deal.Kind),
                ["terms"] = deal.Terms,
                ["zoneCodes"] = new JsonArray([.. deal.ZoneCodes.Select(code => (JsonNode?)JsonValue.Create(code))]),
                ["againstSeatId"] = Optional(deal.Against),
                ["endTurn"] = deal.EndTurn,
                ["status"] = AgreementNames.Of(deal.Status),
                ["intent"] = AgreementNames.Of(deal.Intent),
                ["reason"] = deal.Reason,
            })]),
            ["droppedCount"] = reply.DroppedCount,
        };
        JsonNode? theirs = JsonNode.Parse(wanted.GetProperty("reply").GetRawText());
        if (wanted.GetProperty("kind").GetString() != "spoke" || !string.Equals(Canonical(mine), Canonical(theirs), StringComparison.Ordinal))
        {
            yield return $"{where}: the reply differs, got {Canonical(mine)[..Math.Min(400, Canonical(mine).Length)]} wanted {Canonical(theirs)[..Math.Min(400, Canonical(theirs).Length)]}";
        }
    }

    /// <summary>Writes a JSON value with the keys of every object in ordinal order.</summary>
    /// <remarks>
    /// <para>Purpose: Compares values and not the order the keys were written in.</para>
    /// <para>When to use: By the comparisons above.</para>
    /// <para>Expected outcome: The compact text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The value.</param>
    private static string Canonical(JsonNode? node) => node switch
    {
        JsonObject record => "{" + string.Join(",", record.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"\"{pair.Key}\":{Canonical(pair.Value)}")) + "}",
        JsonArray list => "[" + string.Join(",", list.Select(Canonical)) + "]",
        null => "null",
        _ => node.ToJsonString(),
    };
}
