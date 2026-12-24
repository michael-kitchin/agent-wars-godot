using System.Text.Json.Nodes;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests of what the chat transport writes to the log.</summary>
/// <remarks>
/// <para>Purpose: A cancel is asked for by a closing program, a changed model or an ended battle, so it is no error.</para>
/// <para>When to use: Runs with the core tests, in the collection that shares the logger.</para>
/// <para>Expected outcome: One plain line for a cancelled call, and no error with a stack.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ChatTransportLogTests : IDisposable
{
    /// <summary>The lines the logger wrote.</summary>
    private readonly KeyStaysHiddenTests.CapturingSink _sink = new();

    /// <summary>Captures every log level for one test.</summary>
    public ChatTransportLogTests() => GameLog.Configure(LogLevel.Debug, _sink);

    /// <summary>Resets the logger, so the sink does not leak into other tests.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A cancelled call writes one plain line and no error.</summary>
    /// <remarks>
    /// <para>Purpose: The log of a player who closed the game during a consultation held an error with a long stack.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The line names the call as cancelled, and no line says the attempt ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledCallWritesOnePlainLine()
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(new ScriptedReply { Pieces = ["{\"a\":"u8.ToArray()], StallAfterPieces = true });
        using var http = OpenRouterHttp.CreateClient();
        var timings = new ModelCallTimings { Request = TimeSpan.FromMinutes(5), ReplyIdle = TimeSpan.FromMinutes(5), ReplyTotal = TimeSpan.FromMinutes(5), RetryDelay = () => TimeSpan.FromMilliseconds(10) };
        var transport = new ChatTransport(http, new Uri(server.Address, "chat/completions"), timings);
        var body = new JsonObject { ["model"] = "x/y", ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = "hi" }) };
        using var cancel = new CancellationTokenSource();
        Task<ChatReply> call = transport.SendAsync(new ChatCall(new ApiKey("test-key-not-real"), new KeyLimits(TimeProvider.System), body, "test", null), cancel.Token);
        await server.WaitForRequestsAsync(1);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);

        Assert.Contains(_sink.Lines, line => line.Contains("Chat call test: the attempt was cancelled", StringComparison.Ordinal));
        Assert.DoesNotContain(_sink.Lines, line => line.Contains("the attempt ended as", StringComparison.Ordinal));
    }
}
