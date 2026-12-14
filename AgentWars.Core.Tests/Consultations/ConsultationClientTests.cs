using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Runs a consultation through the real client against a scripted server on this machine.</summary>
/// <remarks>
/// <para>Purpose: Proves that the consultation and the client fit together: the tool round, the structured answer, the telemetry and the secrecy of the key.</para>
/// <para>When to use: Run with the Core tests. The server listens on the loopback address only.</para>
/// <para>Expected outcome: One consultation finishes in two calls, and nothing but the model service's own header holds the key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultationClientTests
{
    private static readonly ApiKey Key = new("test-key-not-real");

    private const string ToolReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"tool_calls","message":{"content":null,"tool_calls":[{"id":"c1","type":"function","function":{"name":"check_distance","arguments":"{\"from\":\"CJ\",\"to\":\"CK\"}"}}]}}],
         "usage":{"cost":0.001,"prompt_tokens":100,"completion_tokens":10}}
        """;

    private const string OrdersReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    [Fact]
    public async Task ARealClientRunsAToolRoundAndAFinalReply()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, ToolReply));
        server.Enqueue(ScriptedReply.Text(200, OrdersReply));
        using var client = new OpenRouterClient(server.Address, new ModelCallTimings { RetryDelay = () => TimeSpan.FromMilliseconds(10) });
        (AgentWars.Core.Maps.GameMap map, AgentWars.Core.State.MatchState state) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = state.Seats[0].Id;
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, true), seat);

        ConsultResult result = await new Consultation(client).RunAsync(workspace, new SeatModel(Key, "scripted/model", null, ProviderSort.Throughput), new ConsultSettings(), TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(1, result.ToolCounts["planning"]);
        Assert.Equal(250, result.Usage.InputTokens);
        Assert.Equal(30, result.Usage.OutputTokens);
        Assert.Equal(0.003, result.Usage.Cost, 6);
        Assert.Equal(2, result.Telemetry.Attempts.Length);
        Assert.Equal(2, server.Requests.Count);
        JsonNode second = JsonNode.Parse(server.Requests[1].Body)!;
        Assert.Equal("tool", (string?)second["messages"]!.AsArray()[^1]!["role"]);
        Assert.Equal("auto", (string?)second["tool_choice"]);
        Assert.All(server.Requests, request => Assert.DoesNotContain("test-key-not-real", request.Body, StringComparison.Ordinal));
    }
}
