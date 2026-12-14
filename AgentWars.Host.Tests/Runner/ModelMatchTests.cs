using System.Collections.Concurrent;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Plays whole local matches with models that a server on this machine answers.</summary>
/// <remarks>
/// <para>Purpose: Proves that two AI seats led by models play a match through the real client, that no key or prompt reaches the log or the match file, that a match with no model names makes no request, and that a failing service still lets the match finish.</para>
/// <para>When to use: Runs with the host tests. No test reaches a real model.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ModelMatchTests : IDisposable
{
    private const string FakeKey = "test-key-not-real";

    private const string ModelList = """{"data":[]}""";

    private const string OrdersReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold the northern line quietly.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    private readonly Sink _sink = new();

    public ModelMatchTests() => GameLog.Configure(LogLevel.Trace, _sink);

    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    private static RunnerOptions Options(string kinds, string folder, ScriptedModelServer? server, string? models) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [.. kinds.Select(letter => letter == 'h' ? SeatKind.Human : SeatKind.Ai)],
        Turns = 3,
        Seed = 1,
        MapId = "western_europe",
        MatchesFolder = folder,
        LogLevel = LogLevel.Trace,
        Ai = models is null ? ModelOptions.Scripted : ModelOptions.Parse(new Dictionary<string, string> { ["--ai-models"] = models }, kinds.Count(letter => letter == 'a')),
        AiKey = models is null ? null : new AgentWars.Core.ModelCalls.ApiKey(FakeKey),
        ModelServiceAddress = server?.Address,
    };

    [Fact]
    public async Task TwoModelLedSeatsPlayAMatchAndNothingPrivateIsLoggedOrSaved()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, ModelList));
        for (int index = 0; index < 12; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, OrdersReply));
        }

        int turns = await MatchRunner.RunAsync(Options("haa", folder.Path, server, "scripted/one,scripted/two"), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        Assert.Contains(server.Requests, request => request.Path.EndsWith("chat/completions", StringComparison.Ordinal));
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal));
        Assert.All(_sink.Lines, line => Assert.DoesNotContain("Hold the northern line", line, StringComparison.Ordinal));
        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        byte[] bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(FakeKey, System.Text.Encoding.Latin1.GetString(bytes), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFailingServiceStillLetsTheMatchFinish()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(500, "down"));

        int turns = await MatchRunner.RunAsync(Options("ha", folder.Path, server, "scripted/one"), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
    }

    [Fact]
    public async Task AMatchWithNoModelMakesNoRequest()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();

        int turns = await MatchRunner.RunAsync(Options("haa", folder.Path, server, null), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task AMatchOfHumansOnlyMakesNoRequestEvenWithAKey()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        RunnerOptions options = Options("hh", folder.Path, server, null) with { AiKey = new AgentWars.Core.ModelCalls.ApiKey(FakeKey) };

        int turns = await MatchRunner.RunAsync(options, TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        Assert.Empty(server.Requests);
    }

    private sealed class Sink : ILogSink
    {
        private readonly ConcurrentQueue<string> _lines = new();

        public IReadOnlyList<string> Lines => [.. _lines];

        public void Write(LogLevel level, string line) => _lines.Enqueue(line);
    }
}
