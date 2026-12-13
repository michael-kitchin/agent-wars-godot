using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the client against a scripted server.</summary>
/// <remarks>
/// <para>Purpose: Covers a full call, each one-time resend, the marks a model keeps, the out-of-credits shortcut for one key, a seat's own key and the model list.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("TimeLimits")]
public sealed class OpenRouterClientTests
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: Every call needs a key.</para>
    /// <para>When to use: In every test that does not compare two keys.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ApiKey Key = new("test-key-not-real");

    /// <summary>A reply that holds a message with text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test about the request ignore the reply.</para>
    /// <para>When to use: For a call that should succeed.</para>
    /// <para>Expected outcome: Valid JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OkReply = """{"provider":"Novita","choices":[{"message":{"content":"hello"},"finish_reason":"stop"}]}""";

    /// <summary>Makes limits that should never fire, and a short retry delay.</summary>
    /// <remarks>
    /// <para>Purpose: No test here is about time, and a busy check machine can pause for many seconds. A limit only ends a test that hangs.</para>
    /// <para>When to use: For every client.</para>
    /// <para>Expected outcome: Five minutes for every limit, the idle one included, because its default of 15 seconds is too short for such a pause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ModelCallTimings Timings() => new()
    {
        Request = TimeSpan.FromMinutes(5),
        ReplyIdle = TimeSpan.FromMinutes(5),
        ReplyTotal = TimeSpan.FromMinutes(5),
        RetryDelay = () => TimeSpan.FromMilliseconds(10),
    };

    /// <summary>Makes a request with a system message and two user messages.</summary>
    /// <remarks>
    /// <para>Purpose: Two user messages in a row are what the join rule needs.</para>
    /// <para>When to use: For every chat call.</para>
    /// <para>Expected outcome: A new request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChatRequest Request(IModelCallObserver? observer = null, JsonArray? tools = null, ToolChoice? choice = null, JsonObject? format = null) => new()
    {
        Messages =
        [
            new JsonObject { ["role"] = "system", ["content"] = "rules" },
            new JsonObject { ["role"] = "user", ["content"] = "lead-in" },
            new JsonObject { ["role"] = "user", ["content"] = "situation" },
        ],
        Label = "test",
        Tools = tools,
        ToolChoice = choice,
        ResponseFormat = format,
        Observer = observer,
    };

    /// <summary>Parses the body of a captured request.</summary>
    /// <remarks>
    /// <para>Purpose: Tests check fields and not text.</para>
    /// <para>When to use: After a call.</para>
    /// <para>Expected outcome: The root node of the body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonNode BodyOf(CapturedRequest request) => JsonNode.Parse(request.Body)!;

    /// <summary>Makes a model list reply for the given rows.</summary>
    /// <remarks>
    /// <para>Purpose: Puts rows into the shape of the service's list.</para>
    /// <para>When to use: Before a list call.</para>
    /// <para>Expected outcome: A 200 reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ScriptedReply ListReply(string rows) => ScriptedReply.Text(200, "{\"data\":" + rows + "}");

    /// <summary>A full call with tools sends the body of the reference and parses the reply and its usage.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the normal path.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fields of the body and the completion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFullCallWithToolsSendsTheBodyAndParsesTheReply()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, """
            {"provider":"Novita","choices":[{"finish_reason":"tool_calls","native_finish_reason":"tool_use",
              "message":{"content":null,"tool_calls":[{"id":"c1","type":"function","function":{"name":"look","arguments":"{\"hex\":1}"}}]}}],
             "usage":{"cost":0.002,"prompt_tokens":10,"completion_tokens":5,"prompt_tokens_details":{"cached_tokens":4,"cache_write_tokens":2}}}
            """));
        using var client = new OpenRouterClient(server.Address, Timings());
        var tools = new JsonArray(new JsonObject { ["type"] = "function", ["function"] = new JsonObject { ["name"] = "look" } });
        ChatRequest request = Request(tools: tools, choice: ToolChoice.Auto);
        ChatResult result = await client.SendAsync(new SeatModel(Key, "openai/gpt-x", null, ProviderSort.Price), request, TestContext.Current.CancellationToken);

        ChatCompletion completion = Assert.IsType<ChatCompletion>(result.Completion);
        Assert.Null(result.Error);
        Assert.True(completion.HasMessage);
        Assert.Equal("tool_calls", completion.FinishReason);
        Assert.Equal("tool_use", completion.NativeFinishReason);
        Assert.Equal("Novita", completion.Provider);
        ChatToolCall call = Assert.Single(completion.ToolCalls);
        Assert.Equal(new ChatToolCall("c1", "look", "{\"hex\":1}"), call);
        Assert.Equal(new ChatUsage(0.002, 10, 5, 4, 2), completion.Usage);

        JsonNode body = BodyOf(Assert.Single(server.Requests));
        Assert.Equal("openai/gpt-x", (string?)body["model"]);
        Assert.Equal(8192, (int)body["max_tokens"]!);
        Assert.Equal("price", (string?)body["provider"]!["sort"]);
        Assert.Equal("auto", (string?)body["tool_choice"]);
        Assert.Equal("look", (string?)body["tools"]![0]!["function"]!["name"]);
        Assert.Equal(3, body["messages"]!.AsArray().Count);
        Assert.Null(body["reasoning"]);
        Assert.Null(body["response_format"]);
        Assert.Equal("rules", (string?)body["messages"]![0]!["content"]);

        // The same request can be sent again, because the client copied what it used.
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        ChatResult again = await client.SendAsync(new SeatModel(Key, "openai/gpt-x", null, ProviderSort.Price), request, TestContext.Current.CancellationToken);
        Assert.NotNull(again.Completion);
    }

    /// <summary>A required tool choice that the model rejects is sent again as auto, and then remembered.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the tool choice resend and its mark.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: required then auto, and auto at once on the next call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARejectedRequiredToolChoiceIsResentAsAutoAndRemembered()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"Provider returned error","metadata":{"raw":"{\"message\":\"tool_choice: type any is not supported\"}"}}}"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        var observer = new RecordingModelCallObserver();
        var model = new SeatModel(Key, "m/x", null, ProviderSort.Throughput);

        ChatResult first = await client.SendAsync(model, Request(observer, choice: ToolChoice.Required), TestContext.Current.CancellationToken);
        Assert.NotNull(first.Completion);
        Assert.Equal(["required", "auto"], server.Requests.Select(r => (string?)BodyOf(r)["tool_choice"]));
        Assert.Equal([ModelCallFallback.ToolChoiceAuto], observer.Fallbacks);
        Assert.Contains("Model rejected a required tool call; retrying once with automatic tool choice.", observer.LineTexts);

        await client.SendAsync(model, Request(choice: ToolChoice.Required), TestContext.Current.CancellationToken);
        Assert.Equal("auto", (string?)BodyOf(server.Requests[2])["tool_choice"]);
        Assert.Equal(3, server.Requests.Count);
    }

    /// <summary>A tool choice is sent without tools, and not when the model lacks the parameter.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the repair call that sends none without tools.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: none is sent for an unknown model, and nothing for a model without tool_choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AToolChoiceDoesNotNeedToolsAndNeedsModelSupport()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        server.Enqueue(ListReply("""[{"id":"m/notools","supported_parameters":["response_format"]}]"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());

        await client.SendAsync(new SeatModel(Key, "m/x", null, ProviderSort.Throughput), Request(choice: ToolChoice.None), TestContext.Current.CancellationToken);
        Assert.Equal("none", (string?)BodyOf(server.Requests[0])["tool_choice"]);
        Assert.Null(BodyOf(server.Requests[0])["tools"]);

        await client.ListModelsAsync(Key, TestContext.Current.CancellationToken);
        var tools = new JsonArray(new JsonObject { ["type"] = "function" });
        await client.SendAsync(new SeatModel(Key, "m/notools", null, ProviderSort.Throughput), Request(tools: tools, choice: ToolChoice.Auto), TestContext.Current.CancellationToken);
        JsonNode body = BodyOf(server.Requests[2]);
        Assert.Null(body["tool_choice"]);
        Assert.Null(body["tools"]);
    }

    /// <summary>A cache mark rejection is sent again without the mark, and the model keeps the mark off.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the cache resend, its mark and the models that get a mark.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A marked system message, then a plain one, and a plain one on the next call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACacheMarkRejectionIsResentWithoutTheMark()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"cache_control is not supported"}}"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        var observer = new RecordingModelCallObserver();
        var model = new SeatModel(Key, "anthropic/test-model", null, ProviderSort.Throughput);

        ChatResult result = await client.SendAsync(model, Request(observer), TestContext.Current.CancellationToken);
        Assert.NotNull(result.Completion);
        JsonNode first = BodyOf(server.Requests[0])["messages"]![0]!;
        Assert.Equal("text", (string?)first["content"]![0]!["type"]);
        Assert.Equal("ephemeral", (string?)first["content"]![0]!["cache_control"]!["type"]);
        Assert.Equal("rules", (string?)BodyOf(server.Requests[1])["messages"]![0]!["content"]);
        Assert.Equal([ModelCallFallback.CacheBreakpointDropped], observer.Fallbacks);

        await client.SendAsync(model, Request(), TestContext.Current.CancellationToken);
        Assert.Equal("rules", (string?)BodyOf(server.Requests[2])["messages"]![0]!["content"]);

        await client.SendAsync(new SeatModel(Key, "openai/gpt", null, ProviderSort.Throughput), Request(), TestContext.Current.CancellationToken);
        Assert.Equal("rules", (string?)BodyOf(server.Requests[3])["messages"]![0]!["content"]);
    }

    /// <summary>Two user messages in a row are joined after a rejection, and a cache rejection that follows is handled.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the join resend and the cache rule that follows it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three sends, with the join first and the cache mark dropped last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AJoinResendIsFollowedByACacheResend()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"Roles must alternate"}}"""));
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"cache_control is not supported"}}"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        var observer = new RecordingModelCallObserver();

        ChatResult result = await client.SendAsync(new SeatModel(Key, "anthropic/test-model", null, ProviderSort.Throughput), Request(observer), TestContext.Current.CancellationToken);
        Assert.NotNull(result.Completion);
        Assert.Equal(3, server.Requests.Count);
        Assert.Equal(3, BodyOf(server.Requests[0])["messages"]!.AsArray().Count);
        JsonNode second = BodyOf(server.Requests[1]);
        Assert.Equal(2, second["messages"]!.AsArray().Count);
        Assert.Equal("lead-in\nsituation", (string?)second["messages"]![1]!["content"]);
        Assert.NotNull(second["messages"]![0]!["content"]!.AsArray());
        JsonNode third = BodyOf(server.Requests[2]);
        Assert.Equal(2, third["messages"]!.AsArray().Count);
        Assert.Equal("rules", (string?)third["messages"]![0]!["content"]);
        Assert.Equal([ModelCallFallback.SituationMessagesJoined, ModelCallFallback.CacheBreakpointDropped], observer.Fallbacks);
    }

    /// <summary>A response format that the model rejects is sent again without it, and the model is marked when that works.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the outermost rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A format and plugin first, none after, and none on the next call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARejectedResponseFormatIsResentWithoutItAndRemembered()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ListReply("""[{"id":"m/json","supported_parameters":["response_format","structured_outputs"]}]"""));
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"bad request"}}"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        await client.ListModelsAsync(Key, TestContext.Current.CancellationToken);
        var observer = new RecordingModelCallObserver();
        var model = new SeatModel(Key, "m/json", null, ProviderSort.Throughput);
        var format = new JsonObject { ["type"] = "json_schema" };

        ChatResult result = await client.SendAsync(model, Request(observer, format: format), TestContext.Current.CancellationToken);
        Assert.NotNull(result.Completion);
        JsonNode first = BodyOf(server.Requests[1]);
        Assert.Equal("json_schema", (string?)first["response_format"]!["type"]);
        Assert.Equal("response-healing", (string?)first["plugins"]![0]!["id"]);
        JsonNode second = BodyOf(server.Requests[2]);
        Assert.Null(second["response_format"]);
        Assert.Null(second["plugins"]);
        Assert.Equal([ModelCallFallback.StructuredOutputDropped], observer.Fallbacks);

        await client.SendAsync(model, Request(format: format), TestContext.Current.CancellationToken);
        Assert.Null(BodyOf(server.Requests[3])["response_format"]);
    }

    /// <summary>A format that is rejected twice does not mark the model.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the failed retry case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The next call still sends the format.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedFormatResendDoesNotMarkTheModel()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ListReply("""[{"id":"m/json","supported_parameters":["response_format","structured_outputs"]}]"""));
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"bad request"}}"""));
        server.Enqueue(ScriptedReply.Text(400, """{"error":{"message":"bad request"}}"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        await client.ListModelsAsync(Key, TestContext.Current.CancellationToken);
        var model = new SeatModel(Key, "m/json", null, ProviderSort.Throughput);
        var format = new JsonObject { ["type"] = "json_schema" };

        ChatResult failed = await client.SendAsync(model, Request(format: format), TestContext.Current.CancellationToken);
        Assert.NotNull(failed.Error);
        await client.SendAsync(model, Request(format: format), TestContext.Current.CancellationToken);
        Assert.NotNull(BodyOf(server.Requests[3])["response_format"]);
    }

    /// <summary>A model's effort and reply size come from its listed profile.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the reasoning field and the advertised size.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The effort and the model's limit in the body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AListedModelShapesTheBody()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ListReply("""[{"id":"m/think","reasoning":{"supported_efforts":null},"top_provider":{"max_completion_tokens":20000}}]"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        await client.ListModelsAsync(Key, TestContext.Current.CancellationToken);
        await client.SendAsync(new SeatModel(Key, "m/think", "high", ProviderSort.Nitro), Request(), TestContext.Current.CancellationToken);
        JsonNode body = BodyOf(server.Requests[1]);
        Assert.Equal("high", (string?)body["reasoning"]!["effort"]);
        Assert.Equal(20000, (int)body["max_tokens"]!);
        Assert.Equal("m/think:nitro", (string?)body["model"]);
        Assert.Null(body["provider"]);
    }

    /// <summary>An account with no credits fails fast for its key only.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the out-of-credits shortcut and the one-key rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No request for the first key's second call, and a request for another key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OutOfCreditsFailsFastForOneKeyOnly()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(402, """{"error":{"message":"Insufficient credits. Add more using https://openrouter.ai/settings/credits"}}"""));
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        var other = new ApiKey("test-key-other");

        ChatResult first = await client.SendAsync(new SeatModel(Key, "m/x", null, ProviderSort.Throughput), Request(), TestContext.Current.CancellationToken);
        Assert.Equal(OpenRouterErrorText.InsufficientCredits, first.Error);
        Assert.Equal(402, first.HttpStatus);
        ChatResult second = await client.SendAsync(new SeatModel(Key, "m/x", null, ProviderSort.Throughput), Request(), TestContext.Current.CancellationToken);
        Assert.Equal(OpenRouterErrorText.InsufficientCredits, second.Error);
        Assert.Single(server.Requests);

        ChatResult third = await client.SendAsync(new SeatModel(other, "m/x", null, ProviderSort.Throughput), Request(), TestContext.Current.CancellationToken);
        Assert.NotNull(third.Completion);
        Assert.Equal("Bearer test-key-other", server.Requests[1].Headers["Authorization"]);

        server.Enqueue(ScriptedReply.Text(200, OkReply));
        client.ForgetLimits(Key);
        Assert.NotNull((await client.SendAsync(new SeatModel(Key, "m/x", null, ProviderSort.Throughput), Request(), TestContext.Current.CancellationToken)).Completion);
    }

    /// <summary>Each seat's key is the one that is sent.</summary>
    /// <remarks>
    /// <para>Purpose: Covers a seat with its own key.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The bearer token matches the seat's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatsOwnKeyIsSent()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, OkReply));
        using var client = new OpenRouterClient(server.Address, Timings());
        await client.SendAsync(new SeatModel(new ApiKey("test-key-seat-two"), "m/x", null, ProviderSort.Throughput), Request(), TestContext.Current.CancellationToken);
        Assert.Equal("Bearer test-key-seat-two", server.Requests.Single().Headers["Authorization"]);
    }

    /// <summary>A reply that is not JSON is an error, and a reply without a message is still a completion.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the parse rules.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text of the reference, and a completion with no message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ReplyParsingFollowsTheReference()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, "<html>not json</html>"));
        server.Enqueue(ScriptedReply.Text(200, """{"usage":{"cost":0.5}}"""));
        using var client = new OpenRouterClient(server.Address, Timings());
        var model = new SeatModel(Key, "m/x", null, ProviderSort.Throughput);

        ChatResult invalid = await client.SendAsync(model, Request(), TestContext.Current.CancellationToken);
        Assert.Equal("AI response was not valid JSON. Please try again.", invalid.Error);
        Assert.Null(invalid.Completion);
        ChatResult empty = await client.SendAsync(model, Request(), TestContext.Current.CancellationToken);
        Assert.False(empty.Completion!.HasMessage);
        Assert.Equal(0.5, empty.Completion.Usage!.Cost);
        Assert.Equal(2, server.Requests.Count);
    }

    /// <summary>The model list reads a 200, a 401 and a body without data.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the list call and its errors.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed models, then the errors, with the old models kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheModelListReadsSuccessAndFailure()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ListReply("""[{"id":"b/two","name":"Two"},{"id":"a/one","name":"One"},{"id":"x/y:batch"}]"""));
        server.Enqueue(ScriptedReply.Text(401, """{"error":{"message":"No auth"}}"""));
        server.Enqueue(ScriptedReply.Text(503, "down"));
        server.Enqueue(ScriptedReply.Text(200, "not json"));
        server.Enqueue(ScriptedReply.Text(200, """{"nothing":1}"""));
        using var client = new OpenRouterClient(server.Address, Timings());

        ModelListResult ok = await client.ListModelsAsync(Key, TestContext.Current.CancellationToken);
        Assert.Equal(["a/one", "b/two"], ok.Models!.Value.Select(m => m.Id));
        Assert.Equal("GET", server.Requests[0].Method);
        Assert.Equal("/models", server.Requests[0].Path);
        Assert.Equal("Bearer test-key-not-real", server.Requests[0].Headers["Authorization"]);
        Assert.False(server.Requests[0].Headers.ContainsKey("Content-Type"));

        Assert.Equal("Invalid API key", (await client.ListModelsAsync(Key, TestContext.Current.CancellationToken)).Error);
        Assert.Equal("API error: 503", (await client.ListModelsAsync(Key, TestContext.Current.CancellationToken)).Error);
        Assert.Equal("OpenRouter model list was not valid JSON.", (await client.ListModelsAsync(Key, TestContext.Current.CancellationToken)).Error);
        Assert.NotNull(client.FindModel("a/one"));

        ModelListResult empty = await client.ListModelsAsync(Key, TestContext.Current.CancellationToken);
        Assert.Equal(ImmutableArray<OpenRouterModel>.Empty, empty.Models);
        Assert.Null(client.FindModel("a/one"));
    }

    /// <summary>A cancelled call throws.</summary>
    /// <remarks>
    /// <para>Purpose: Covers cancellation through the client.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An operation cancelled exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledCallThrows()
    {
        await using var server = new ScriptedModelServer();
        using var client = new OpenRouterClient(server.Address, Timings());
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.SendAsync(new SeatModel(Key, "m/x", null, ProviderSort.Throughput), Request(), cancel.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.ListModelsAsync(Key, cancel.Token));
        Assert.Empty(server.Requests);
    }

    /// <summary>Checks that half of an escaped character does not make a body unreadable.</summary>
    /// <remarks>
    /// <para>Purpose: A model that stops at its reply size can end in the middle of an emoji. JavaScript reads such text, while .NET throws.</para>
    /// <para>When to use: When the reading of reply bodies changes.</para>
    /// <para>Expected outcome: The half becomes U+FFFD, and whole pairs and escaped backslashes stay as they are, in replies, errors and the model list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HalfOfAnEscapedCharacterIsReplaced()
    {
        const string Broken = @"whole \ud83d\ude00, escaped \\ud83d, half \ud83d";
        const string Read = "whole \U0001F600, escaped \\ud83d, half \uFFFD";
        ChatCompletion? completion = ChatCompletion.Parse("{\"choices\":[{\"message\":{\"content\":\"" + Broken + "\"}}]}");
        Assert.Equal(Read, completion?.Content);
        var key = new ApiKey("test-key-not-real");
        Assert.Equal("API error: " + Read, OpenRouterErrorText.Format(500, "{\"error\":{\"message\":\"" + Broken + "\"}}", key, new KeyLimits(TimeProvider.System)));
    }
}
