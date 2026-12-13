using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Logging;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Proves that a key repeated by a server reaches no log, line or error.</summary>
/// <remarks>
/// <para>Purpose: Guards the rule that a key is never written anywhere. The shared logger is process-wide, so the class runs in the logger collection.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every captured text is free of the key, and the logger is reset after each test.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class KeyStaysHiddenTests : IDisposable
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    private const string FakeKey = "test-key-not-real";

    /// <summary>Everything that the logger wrote.</summary>
    private readonly CapturingSink _sink = new();

    /// <summary>Captures all log levels.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a test with a logger that records everything.</para>
    /// <para>When to use: xUnit makes one for each test.</para>
    /// <para>Expected outcome: The logger writes to the sink at trace level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public KeyStaysHiddenTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Resets the logger.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the sink from leaking into other tests.</para>
    /// <para>When to use: xUnit calls it after each test.</para>
    /// <para>Expected outcome: The logger writes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>The repeated key does not reach the transport's outputs.</summary>
    /// <remarks><para>Purpose: Covers the error text, the lines, the body and the log.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: No text holds the key.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public async Task ARepeatedKeyIsHiddenFromTheTransportOutputs()
    {
        await using var server = new ScriptedModelServer();
        string raw = JsonSerializer.Serialize(new { message = $"bad {FakeKey}" });
        string error = JsonSerializer.Serialize(new { error = new { message = $"Provider returned error {FakeKey}", metadata = new { raw } } });
        server.Enqueue(ScriptedReply.Text(400, error));
        using HttpClient http = OpenRouterHttp.CreateClient();
        var transport = new ChatTransport(http, new Uri(server.Address, "chat/completions"), new ModelCallTimings());
        var observer = new RecordingModelCallObserver();
        var body = new JsonObject { ["max_tokens"] = 100 };
        ChatReply reply = await transport.SendAsync(new ChatCall(new ApiKey(FakeKey), new KeyLimits(TimeProvider.System), body, "test", observer), TestContext.Current.CancellationToken);

        Assert.DoesNotContain(FakeKey, reply.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeKey, reply.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(observer.LineTexts, l => l.Contains(FakeKey, StringComparison.Ordinal));
        Assert.DoesNotContain(_sink.Lines, l => l.Contains(FakeKey, StringComparison.Ordinal));
        Assert.NotEmpty(_sink.Lines);
    }

    /// <summary>A sink that keeps every line.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test search the log.</para>
    /// <para>When to use: Pass it to <see cref="GameLog.Configure"/>.</para>
    /// <para>Expected outcome: Lines in <see cref="Lines"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal sealed class CapturingSink : ILogSink
    {
        /// <summary>The captured lines.</summary>
        private readonly ConcurrentQueue<string> _lines = new();

        /// <summary>The lines in order.</summary>
        public IReadOnlyList<string> Lines => [.. _lines];

        /// <summary>Keeps a line.</summary>
        /// <remarks>
        /// <para>Contract: Thread-safe.</para>
        /// <para>When to use: Called by the logger.</para>
        /// <para>Expected outcome: The line is kept.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="level">The level.</param>
        /// <param name="line">The text.</param>
        public void Write(LogLevel level, string line) => _lines.Enqueue(line);
    }
}
