using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests of time limits measure real time, so they run when no other test does.</summary>
/// <remarks>
/// <para>Purpose: Names the xUnit collection that keeps the heavy rule tests from using every thread. On a small machine those delay a reply by seconds, and a limit then fires that should not.</para>
/// <para>When to use: Mark any test class whose result depends on which time limit fires first.</para>
/// <para>Expected outcome: Tests in the collection run one at a time, apart from the parallel ones.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[CollectionDefinition("TimeLimits", DisableParallelization = true)]
public sealed class TimeLimitsGroup;

/// <summary>Tests the chat transport against a scripted server.</summary>
/// <remarks>
/// <para>Purpose: Ports the transport cases of the reference that do not use its hang simulation, with real sockets.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes. A limit that should fire is 100 ms to 2 seconds, and one that should not has a margin of at least 1.5 seconds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("TimeLimits")]
public sealed class ChatTransportTests
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: Every send needs a key.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ApiKey Key = new("test-key-not-real");

    /// <summary>A reply body that a success carries.</summary>
    /// <remarks>
    /// <para>Purpose: Names a provider, so a test can check that it is read.</para>
    /// <para>When to use: For a reply that should succeed.</para>
    /// <para>Expected outcome: Valid JSON without a message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OkBody = "{\"provider\":\"Novita\",\"choices\":[]}";

    /// <summary>Makes limits that tests share the shape of.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the limits that a test does not check far away from the one that it does.</para>
    /// <para>When to use: In every send.</para>
    /// <para>Expected outcome: Thirty seconds for each limit that is not given, and a short retry delay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ModelCallTimings Timings(int requestMs = 30_000, int idleMs = 30_000, int totalMs = 30_000) => new()
    {
        Request = TimeSpan.FromMilliseconds(requestMs),
        ReplyIdle = TimeSpan.FromMilliseconds(idleMs),
        ReplyTotal = TimeSpan.FromMilliseconds(totalMs),
        RetryDelay = () => TimeSpan.FromMilliseconds(10),
    };

    /// <summary>Makes a request body.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the credit tests a size to lower.</para>
    /// <para>When to use: In every send.</para>
    /// <para>Expected outcome: A new body with one message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonObject Body(int maxTokens = 4000) => new()
    {
        ["model"] = "x/y",
        ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = "hi" }),
        ["max_tokens"] = maxTokens,
    };

    /// <summary>The result of one send, with what the observer saw.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check the reply, the report and the limits together.</para>
    /// <para>When to use: Returned by <see cref="SendAsync"/>.</para>
    /// <para>Expected outcome: An immutable record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed record Sent(ChatReply Reply, RecordingModelCallObserver Observer, KeyLimits Limits);

    /// <summary>Sends one call through a transport.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to its script and its checks.</para>
    /// <para>When to use: Once for each call under test.</para>
    /// <para>Expected outcome: The reply, the observer and the key's limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static async Task<Sent> SendAsync(ScriptedModelServer server, ModelCallTimings timings, JsonObject? body = null, KeyLimits? limits = null)
    {
        using HttpClient http = OpenRouterHttp.CreateClient();
        var transport = new ChatTransport(http, new Uri(server.Address, "chat/completions"), timings);
        var observer = new RecordingModelCallObserver();
        KeyLimits useLimits = limits ?? new KeyLimits(TimeProvider.System);
        ChatReply reply = await transport.SendAsync(new ChatCall(Key, useLimits, body ?? Body(), "test", observer), TestContext.Current.CancellationToken);
        return new Sent(reply, observer, useLimits);
    }

    /// <summary>A 408 then a 200 takes two attempts and succeeds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the retryable status case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Success, a retried first attempt and the retry line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task A408ThenA200TakesTwoAttempts()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(408, "{}"));
        server.Enqueue(ScriptedReply.Text(200, OkBody));
        Sent sent = await SendAsync(server, Timings());
        Assert.Null(sent.Reply.Error);
        Assert.Equal(2, server.Requests.Count);
        Assert.Equal([ModelCallOutcome.Http, ModelCallOutcome.Ok], sent.Observer.Attempts.Select(a => a.Outcome));
        Assert.Equal([true, false], sent.Observer.Attempts.Select(a => a.IsRetried));
        Assert.Equal([ModelCallFallback.HttpStatusRetry], sent.Observer.Fallbacks);
        Assert.Contains("Model call failed with HTTP 408 (attempt 1 of 2). Retrying...", sent.Observer.LineTexts);
        Assert.Equal("Novita", sent.Observer.Attempts[1].Provider);
    }

    /// <summary>A 500 is sent once.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the not-retried status case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One request and an API error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task A500IsSentOnce()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(500, "{\"error\":{\"message\":\"boom\",\"metadata\":{\"provider_name\":\"Acme\"}}}"));
        Sent sent = await SendAsync(server, Timings());
        Assert.Single(server.Requests);
        Assert.Equal(500, sent.Reply.Status);
        Assert.Equal("API error: boom", sent.Reply.Error);
        Assert.Contains("Model call failed with HTTP 500 (attempt 1 of 2). Not retried.", sent.Observer.LineTexts);
        Assert.Equal("Acme", sent.Observer.Attempts[0].Provider);
        Assert.True(sent.Observer.Lines.All(l => l.IsError));
    }

    /// <summary>A dropped connection then a 200 succeeds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the network retry case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Success after one network attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADroppedConnectionThenA200Succeeds()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { DropConnection = true });
        server.Enqueue(ScriptedReply.Text(200, OkBody));
        Sent sent = await SendAsync(server, Timings());
        Assert.Null(sent.Reply.Error);
        Assert.Equal([ModelCallOutcome.Network, ModelCallOutcome.Ok], sent.Observer.Attempts.Select(a => a.Outcome));
        Assert.Equal([ModelCallFallback.NetworkRetry], sent.Observer.Fallbacks);
        Assert.Contains("Model call network error (attempt 1 of 2). Retrying...", sent.Observer.LineTexts);
    }

    /// <summary>Two network errors give the network error text.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the last attempt's wording.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The error after two attempts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoNetworkErrorsGiveTheNetworkErrorText()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { DropConnection = true });
        server.Enqueue(new ScriptedReply { DropConnection = true });
        Sent sent = await SendAsync(server, Timings());
        Assert.Equal("Model call network error after 2 attempts.", sent.Reply.Error);
        Assert.Null(sent.Reply.Status);
        Assert.Contains("Model call network error (attempt 2 of 2). No retries left.", sent.Observer.LineTexts);
    }

    /// <summary>Missing the request limit before the headers is a timeout.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the timeout case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One request, a timeout, and no retry line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task MissingTheRequestLimitBeforeTheHeadersIsATimeout()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { NeverAnswer = true });
        Sent sent = await SendAsync(server, Timings(requestMs: 2000));
        Assert.Single(server.Requests);
        Assert.Equal("Model call timed out after 2s.", sent.Reply.Error);
        Assert.Equal(ModelCallOutcome.Timeout, sent.Observer.Attempts.Single().Outcome);
        Assert.False(sent.Observer.Attempts.Single().IsRetried);
        Assert.Contains("Model call timed out after 2s (attempt 1 of 2). Not retried.", sent.Observer.LineTexts);
        Assert.DoesNotContain(sent.Observer.LineTexts, l => l.Contains("Retrying", StringComparison.Ordinal));
    }

    /// <summary>Missing the request limit while the body still arrives is a timeout.</summary>
    /// <remarks>
    /// <para>Purpose: The request limit covers the body.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One attempt that timed out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task MissingTheRequestLimitWhileTheBodyArrivesIsATimeout()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply
        {
            Pieces = [.. Enumerable.Repeat("{\"a\":1}"u8.ToArray(), 12)],
            PauseBetweenPieces = TimeSpan.FromMilliseconds(300),
        });
        Sent sent = await SendAsync(server, Timings(requestMs: 1000));
        Assert.Single(server.Requests);
        Assert.Equal(ModelCallOutcome.Timeout, sent.Observer.Attempts.Single().Outcome);
    }

    /// <summary>A body that stops is a stall.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the idle limit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The stall line and no retry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABodyThatStopsIsAStall()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { Pieces = ["{\"a\":"u8.ToArray()], StallAfterPieces = true });
        Sent sent = await SendAsync(server, Timings(idleMs: 200));
        Assert.Single(server.Requests);
        Assert.Equal("Model response stream stalled (attempt 1 of 2). Not retried.", sent.Reply.Error);
        Assert.Equal(ModelCallOutcome.StreamStall, sent.Observer.Attempts.Single().Outcome);
    }

    /// <summary>A body that takes longer than the total limit is a stall.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the total limit, with a value shorter than the request limit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A stall.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABodyOverTheTotalLimitIsAStall()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply
        {
            Pieces = [.. Enumerable.Repeat("{\"a\":1}"u8.ToArray(), 12)],
            PauseBetweenPieces = TimeSpan.FromMilliseconds(300),
        });
        Sent sent = await SendAsync(server, Timings(totalMs: 400));
        Assert.Equal(ModelCallOutcome.StreamStall, sent.Observer.Attempts.Single().Outcome);
    }

    /// <summary>A slow body whose pieces keep arriving succeeds.</summary>
    /// <remarks>
    /// <para>Purpose: The idle limit restarts after each piece. The whole body takes about 3 seconds, which is longer than the limit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Success.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASlowBodyWithSteadyPiecesSucceeds()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply
        {
            Pieces = [.. Encoding.UTF8.GetBytes(OkBody).Chunk(7)],
            PauseBetweenPieces = TimeSpan.FromMilliseconds(500),
        });
        Sent sent = await SendAsync(server, Timings(idleMs: 2000));
        Assert.Null(sent.Reply.Error);
        Assert.Equal(OkBody, sent.Reply.Body);
    }

    /// <summary>A 402 resend sends the affordable size and the key remembers it.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the credit clamp.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two requests, the second with 1000 tokens, and only the headroom line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task A402ResendSendsTheAffordableSize()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(402, "{\"error\":{\"message\":\"You requested up to 4000 tokens, but can only afford 1000.\"}}"));
        server.Enqueue(ScriptedReply.Text(200, OkBody));
        JsonObject body = Body();
        Sent sent = await SendAsync(server, Timings(), body);
        Assert.Null(sent.Reply.Error);
        Assert.Equal(1000, (int)JsonNode.Parse(server.Requests[1].Body)!["max_tokens"]!);
        Assert.Equal(4000, (int)body["max_tokens"]!);
        Assert.Equal(1000, sent.Limits.EffectiveMaxTokens(4000));
        Assert.Equal(["OpenRouter credit headroom: retrying with max_tokens=1000."], sent.Observer.LineTexts);
        Assert.Equal([ModelCallFallback.CreditClamp], sent.Observer.Fallbacks);
        Assert.Equal([true, false], sent.Observer.Attempts.Select(a => a.IsRetried));
    }

    /// <summary>A 402 resend that times out is attempt 2.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the send count in the timeout line.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Attempt 2 of 2 in the line and in the record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task A402ResendThatTimesOutIsAttemptTwo()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(402, "{\"error\":{\"message\":\"can only afford 1000\"}}"));
        server.Enqueue(new ScriptedReply { NeverAnswer = true });
        Sent sent = await SendAsync(server, Timings(requestMs: 2000));
        Assert.Equal(2, server.Requests.Count);
        Assert.Equal(2, sent.Observer.Attempts[1].Attempt);
        Assert.Equal(ModelCallOutcome.Timeout, sent.Observer.Attempts[1].Outcome);
        Assert.Contains("Model call timed out after 2s (attempt 2 of 2). Not retried.", sent.Observer.LineTexts);
    }

    /// <summary>Another call with the key lowers the size before the send.</summary>
    /// <remarks>
    /// <para>Purpose: The transport applies what the key knows.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The server sees the lowered size, and the caller's body is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheKeysLearnedSizeIsAppliedBeforeTheSend()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, OkBody));
        var limits = new KeyLimits(TimeProvider.System);
        limits.NoteAffordableTokens(600);
        JsonObject body = Body();
        await SendAsync(server, Timings(), body, limits);
        Assert.Equal(600, (int)JsonNode.Parse(server.Requests[0].Body)!["max_tokens"]!);
        Assert.Equal(4000, (int)body["max_tokens"]!);
    }

    /// <summary>Cancelling during the body ends the call quickly.</summary>
    /// <remarks>
    /// <para>Purpose: Checks cancellation in a read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An operation cancelled exception and a cancelled attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingDuringTheBodyEndsQuickly()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { Pieces = ["{\"a\":"u8.ToArray()], StallAfterPieces = true });
        using var http = OpenRouterHttp.CreateClient();
        var transport = new ChatTransport(http, new Uri(server.Address, "chat/completions"), Timings());
        var observer = new RecordingModelCallObserver();
        using var cancel = new CancellationTokenSource();
        Task<ChatReply> call = transport.SendAsync(new ChatCall(Key, new KeyLimits(TimeProvider.System), Body(), "test", observer), cancel.Token);
        await server.WaitForRequestsAsync(1);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        Assert.Equal(ModelCallOutcome.Cancelled, observer.Attempts.Single().Outcome);
    }

    /// <summary>Cancelling during the retry delay ends the call at once.</summary>
    /// <remarks>
    /// <para>Purpose: Checks cancellation in the delay.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An exception, and the failed attempt recorded as not retried.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingDuringTheRetryDelayEndsAtOnce()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(408, "{}"));
        var delayStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ModelCallTimings timings = Timings() with
        {
            RetryDelay = () =>
            {
                delayStarted.TrySetResult();
                return TimeSpan.FromMinutes(1);
            },
        };
        using var http = OpenRouterHttp.CreateClient();
        var transport = new ChatTransport(http, new Uri(server.Address, "chat/completions"), timings);
        var observer = new RecordingModelCallObserver();
        using var cancel = new CancellationTokenSource();
        Task<ChatReply> call = transport.SendAsync(new ChatCall(Key, new KeyLimits(TimeProvider.System), Body(), "test", observer), cancel.Token);
        await delayStarted.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        ModelCallAttempt attempt = observer.Attempts.Single();
        Assert.Equal(ModelCallOutcome.Http, attempt.Outcome);
        Assert.False(attempt.IsRetried);
    }

    /// <summary>A cancelled token sends nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the start of a call.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An exception, no request and no attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledTokenSendsNothing()
    {
        await using var server = new ScriptedModelServer();
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        using var http = OpenRouterHttp.CreateClient();
        var transport = new ChatTransport(http, new Uri(server.Address, "chat/completions"), Timings());
        var observer = new RecordingModelCallObserver();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            transport.SendAsync(new ChatCall(Key, new KeyLimits(TimeProvider.System), Body(), "test", observer), cancel.Token));
        Assert.Empty(server.Requests);
        Assert.Empty(observer.Attempts);
    }

    /// <summary>A gzip reply is decoded.</summary>
    /// <remarks>
    /// <para>Purpose: Checks decompression.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The original text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AGzipReplyIsDecoded()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { Headers = [new("Content-Encoding", "gzip")], Pieces = [.. Gzip(OkBody).Chunk(10)] });
        Sent sent = await SendAsync(server, Timings());
        Assert.Equal(OkBody, sent.Reply.Body);
    }

    /// <summary>A damaged reply is a network error in every encoding that the client accepts.</summary>
    /// <remarks>
    /// <para>Purpose: Each decoder reports damage with its own exception, and none may reach the caller.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two network attempts and the network error text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("gzip")]
    [InlineData("deflate")]
    [InlineData("br")]
    public async Task ADamagedCompressedReplyIsANetworkError(string encoding)
    {
        await using var server = new ScriptedModelServer();
        var damaged = new ScriptedReply { Headers = [new("Content-Encoding", encoding)], Pieces = ["this is not compressed data at all"u8.ToArray()] };
        server.Enqueue(damaged);
        server.Enqueue(damaged);
        Sent sent = await SendAsync(server, Timings());
        Assert.Equal("Model call network error after 2 attempts.", sent.Reply.Error);
    }

    /// <summary>A character split between two pieces stays whole.</summary>
    /// <remarks>
    /// <para>Purpose: Decoding happens after the last piece.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The accented letter is intact.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACharacterSplitBetweenPiecesStaysWhole()
    {
        await using var server = new ScriptedModelServer();
        byte[] all = Encoding.UTF8.GetBytes("{\"x\":\"café\"}");
        int cut = Array.IndexOf(all, (byte)0xC3) + 1;
        server.Enqueue(new ScriptedReply { Pieces = [all[..cut], all[cut..]] });
        Sent sent = await SendAsync(server, Timings());
        Assert.Equal("{\"x\":\"café\"}", sent.Reply.Body);
    }

    /// <summary>A chat request carries the headers of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the headers on the wire.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The six headers, a plain JSON content type and the right path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARequestCarriesTheReferenceHeaders()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, OkBody));
        await SendAsync(server, Timings());
        CapturedRequest request = server.Requests.Single();
        Assert.Equal("POST", request.Method);
        Assert.Equal("/chat/completions", request.Path);
        Assert.Equal("application/json", request.Headers["Content-Type"]);
        Assert.Equal("Bearer test-key-not-real", request.Headers["Authorization"]);
        Assert.Equal("gzip, deflate, br, identity", request.Headers["Accept-Encoding"]);
        Assert.Equal("https://github.com/michael-kitchin/agent-wars", request.Headers["HTTP-Referer"]);
        Assert.Equal("Agent Wars", request.Headers["X-OpenRouter-Title"]);
        Assert.Equal("game", request.Headers["X-OpenRouter-Categories"]);
        Assert.False(request.Headers.ContainsKey("Cookie"));
    }

    /// <summary>Compresses a text with gzip.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a body as a compressing server sends it.</para>
    /// <para>When to use: In the compression tests.</para>
    /// <para>Expected outcome: The compressed UTF-8 bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static byte[] Gzip(string text)
    {
        using var output = new MemoryStream();
        using (var zip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            zip.Write(Encoding.UTF8.GetBytes(text));
        }

        return output.ToArray();
    }

    /// <summary>Checks that a cancel or a missed limit counts as itself when the connection reports it as an IO error.</summary>
    /// <remarks>
    /// <para>Purpose: The reference looks at its abort signal before the error, so a cancelled call is never recorded as a network error or retried.</para>
    /// <para>When to use: When the order of the checks in an attempt changes.</para>
    /// <para>Expected outcome: The cancelled call throws and is recorded as cancelled. The timed out call is recorded as a timeout. Each sends once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnIoErrorAfterACancelOrALimitIsNotANetworkError()
    {
        using var handler = new AbortedConnectionHandler();
        using var http = new HttpClient(handler);
        var observer = new RecordingModelCallObserver();
        var call = new ChatCall(Key, new KeyLimits(TimeProvider.System), Body(), "test", observer);
        var address = new Uri("http://127.0.0.1:1/chat/completions");
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ChatTransport(http, address, Timings()).SendAsync(call, cancel.Token));
        await new ChatTransport(http, address, Timings(requestMs: 100)).SendAsync(call, TestContext.Current.CancellationToken);
        Assert.Equal([ModelCallOutcome.Cancelled, ModelCallOutcome.Timeout], observer.Attempts.Select(a => a.Outcome));
    }

    /// <summary>A connection that waits until its request is aborted, and then fails with an IO error.</summary>
    /// <remarks>
    /// <para>Purpose: Reproduces an aborted socket that reports an error of its own before the cancellation is seen.</para>
    /// <para>When to use: By <see cref="AnIoErrorAfterACancelOrALimitIsNotANetworkError"/>.</para>
    /// <para>Expected outcome: Every send throws <see cref="IOException"/> once its token is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class AbortedConnectionHandler : HttpMessageHandler
    {
        /// <inheritdoc/>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ContinueWith(_ => { }, TaskScheduler.Default);
            throw new IOException("The connection was aborted.");
        }
    }
}
