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
    /// <summary>The key that the test gives to the client.</summary>
    /// <remarks>
    /// <para>Purpose: A recognizable fake key, so the test can search every request body for it.</para>
    /// <para>When to use: In the test, as the key of the seat's model.</para>
    /// <para>Expected outcome: An API key with the text test-key-not-real.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ApiKey Key = new("test-key-not-real");

    /// <summary>The first scripted reply: the model asks for the check_distance tool.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the consultation run a tool round before it answers.</para>
    /// <para>When to use: Queued first on the scripted server.</para>
    /// <para>Expected outcome: A reply that finishes with a tool call to check_distance, and reports a cost of 0.001 with 100 input and 10 output tokens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ToolReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"tool_calls","message":{"content":null,"tool_calls":[{"id":"c1","type":"function","function":{"name":"check_distance","arguments":"{\"from\":\"CJ\",\"to\":\"CK\"}"}}]}}],
         "usage":{"cost":0.001,"prompt_tokens":100,"completion_tokens":10}}
        """;

    /// <summary>The second scripted reply: the final answer with a strategy and no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the consultation after the tool round.</para>
    /// <para>When to use: Queued second on the scripted server.</para>
    /// <para>Expected outcome: A reply that stops with the strategy Hold and an empty list of orders, and reports a cost of 0.002 with 150 input and 20 output tokens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OrdersReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>Runs a consultation through the real client against a scripted server on this machine.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the consultation and the client fit: the tool round, the structured result, the added usage and the secrecy of the key.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The consultation finishes after two calls with one planning tool use and the summed usage (250 input tokens, 30 output tokens, cost 0.003). The second request carries the tool message and an auto tool choice, and no request body holds the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
