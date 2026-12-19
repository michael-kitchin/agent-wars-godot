using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Plays matches in the console, stops them and loads them again.</summary>
/// <remarks>
/// <para>Purpose: Proves a loaded run goes on from the file, that seats change hands by the options, that stored models lead only with a usable key, and that the key and the nicknames reach no log line or file.</para>
/// <para>When to use: Run it after a change to the console's load.</para>
/// <para>Expected outcome: Each test passes. Models are played only against a server on this machine.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class LoadRunTests : IDisposable
{
    /// <summary>A made-up key for these tests only.</summary>
    private const string FakeKey = "test-key-not-real";

    /// <summary>An empty model list.</summary>
    private const string ModelList = """{"data":[]}""";

    private const string Reply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>Keeps the log lines of a test.</summary>
    private readonly Sink _sink = new();

    /// <summary>Starts capturing the log.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests read the lines of a load.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: Every level goes to the sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LoadRunTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Restores the log.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the shared logger as it was.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The default level and no sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Makes the options of a new console match. Each letter is a seat, h for a human and a for an AI.</summary>
    private static RunnerOptions New(string kinds, string folder, int turns, ScriptedModelServer? server = null, string? models = null) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [.. kinds.Select(letter => letter == 'h' ? SeatKind.Human : SeatKind.Ai)],
        Turns = turns,
        Seed = 1,
        MapId = "western_europe",
        MatchesFolder = folder,
        LogLevel = LogLevel.Trace,
        Ai = models is null ? ModelOptions.Scripted : ModelOptions.Parse(new Dictionary<string, string> { ["--ai-models"] = models }, kinds.Count(letter => letter == 'a')),
        AiKey = models is null ? null : new AgentWars.Core.ModelCalls.ApiKey(FakeKey),
        ModelServiceAddress = server?.Address,
    };

    /// <summary>Makes the options that load the only match of a folder, with a made-up environment.</summary>
    private static RunnerOptions Load(string folder, int turns, string[]? ai = null, string[]? human = null, ScriptedModelServer? server = null, string? key = null, string? models = null)
    {
        string file = Directory.GetFiles(folder, "*.sqlite").Single();
        Dictionary<string, string> values = models is null ? [] : new() { ["--ai-models"] = models };
        return new()
        {
            Mode = RunnerMode.Local,
            Seats = [],
            Turns = turns,
            Seed = 1,
            MatchesFolder = folder,
            LogLevel = LogLevel.Trace,
            Load = new LoadOptions(file, [.. (ai ?? []).Select(number => new SeatId(int.Parse(number, System.Globalization.CultureInfo.InvariantCulture)))], [.. (human ?? []).Select(number => new SeatId(int.Parse(number, System.Globalization.CultureInfo.InvariantCulture)))], values.ToImmutableDictionary(StringComparer.Ordinal)),
            EnvironmentReader = name => name == RunnerOptions.KeyVariable ? key : null,
            ModelServiceAddress = server?.Address,
        };
    }

    /// <summary>Gives the server a model list and enough replies for a short match.</summary>
    private static void Enqueue(ScriptedModelServer server)
    {
        server.Enqueue(ScriptedReply.Text(200, ModelList));
        for (int index = 0; index < 24; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, Reply));
        }
    }

    /// <summary>Says whether a request asked a model for a reply.</summary>
    private static bool Chat(CapturedRequest request) => request.Path.EndsWith("chat/completions", StringComparison.Ordinal);

    /// <summary>Reads the turn of the only match of a folder.</summary>
    private static int TurnOf(string folder) => MatchFileInspector.Inspect(Directory.GetFiles(folder, "*.sqlite").Single()).TurnNumber;

    /// <summary>A run that stopped at its limit loads and plays on from the file.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>local --turns 2</c>, then <c>--load</c> with <c>--turns 2</c> plays turns 3 and 4.</para>
    /// <para>When to use: Run it after a change to the load.</para>
    /// <para>Expected outcome: The file holds turn 3 after the first run and turn 5 after the second, and the second says that the match is not finished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStoppedRunLoadsAndPlaysTurnsThreeAndFour()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("haa", folder.Path, 2), TestContext.Current.CancellationToken);
        Assert.Equal(3, TurnOf(folder.Path));

        int turns = await MatchRunner.RunAsync(Load(folder.Path, 2), TestContext.Current.CancellationToken);

        Assert.Equal(4, turns);
        Assert.Equal(5, TurnOf(folder.Path));
        Assert.Contains(_sink.Lines, line => line.Contains("Loaded the match at turn 3", StringComparison.Ordinal));
        Assert.Contains(_sink.Lines, line => line.Contains("The match is not finished. --load continues it", StringComparison.Ordinal));
    }

    /// <summary>A seat is handed to the AI, and later given back.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>--ai-seats</c> and <c>--human-seats</c> on one file, and the log line that names the seat to give back.</para>
    /// <para>When to use: Run it after a change to the handover or the log lines.</para>
    /// <para>Expected outcome: Seat 1 is an AI seat after the first load and a human seat after the second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatIsHandedToTheAiAndGivenBack()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("haa", folder.Path, 1), TestContext.Current.CancellationToken);
        string file = Directory.GetFiles(folder.Path, "*.sqlite").Single();

        await MatchRunner.RunAsync(Load(folder.Path, 1, ai: ["1"]), TestContext.Current.CancellationToken);
        Assert.Equal(SeatKind.Ai, MatchFileInspector.Inspect(file).Seats[0].Kind);
        Assert.True(MatchFileInspector.Inspect(file).Seats[0].WasHuman);
        Assert.Contains(_sink.Lines, line => line.Contains("seat1 was played by a person before. --human-seats 1 gives it back", StringComparison.Ordinal));

        await MatchRunner.RunAsync(Load(folder.Path, 1, human: ["1"]), TestContext.Current.CancellationToken);
        Assert.Equal(SeatKind.Human, MatchFileInspector.Inspect(file).Seats[0].Kind);
        Assert.False(MatchFileInspector.Inspect(file).Seats[0].WasHuman);
    }

    /// <summary>A seat list that does not fit the file, and a model list of the wrong length, are refused with one sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the refusals that need the file: a seat that cannot change hands, and a count of models.</para>
    /// <para>When to use: Run it after a change to the load.</para>
    /// <para>Expected outcome: A <see cref="LoadRefusedException"/> for each, the file can still be loaded afterwards, and a refused load from another folder leaves no copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatCannotChangeHandsAndAWrongModelCountAreRefused()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("haa", folder.Path, 1), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<LoadRefusedException>(() => MatchRunner.RunAsync(Load(folder.Path, 1, ai: ["2"]), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<LoadRefusedException>(() => MatchRunner.RunAsync(Load(folder.Path, 1, human: ["2"]), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<LoadRefusedException>(() => MatchRunner.RunAsync(Load(folder.Path, 1, models: "a/b,c/d,e/f", key: FakeKey), TestContext.Current.CancellationToken));
        using var other = new TemporaryFolder();
        await Assert.ThrowsAsync<LoadRefusedException>(() => MatchRunner.RunAsync(Load(folder.Path, 1, models: "a/b,c/d,e/f", key: FakeKey) with { MatchesFolder = other.Path }, TestContext.Current.CancellationToken));
        Assert.Empty(Directory.GetFileSystemEntries(other.Path));

        Assert.Equal(1, await MatchRunner.RunAsync(Load(folder.Path, 1), TestContext.Current.CancellationToken) - 1);
    }

    /// <summary>A problem of the file ends the load with its sentence and no path.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a file that is not a match gives the file's sentence and nothing of its name.</para>
    /// <para>When to use: Run it after a change to the messages.</para>
    /// <para>Expected outcome: A <see cref="LoadRefusedException"/> with the sentence, and no log line or message holds the file's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileThatIsNotAMatchGivesItsSentenceAndNoPath()
    {
        using var folder = new TemporaryFolder();
        string other = Path.Combine(folder.Path, "private-marker-77c1.txt");
        await File.WriteAllTextAsync(other, "not a database", TestContext.Current.CancellationToken);
        RunnerOptions options = new() { Mode = RunnerMode.Local, Seats = [], Turns = 1, Seed = 1, MatchesFolder = folder.Path, LogLevel = LogLevel.Trace, Load = new LoadOptions(other, [], [], ImmutableDictionary<string, string>.Empty), EnvironmentReader = _ => null };

        LoadRefusedException refused = await Assert.ThrowsAsync<LoadRefusedException>(() => MatchRunner.RunAsync(options, TestContext.Current.CancellationToken));

        Assert.Equal(MatchFileMessages.For(MatchFileProblem.NotAMatchFile), refused.Message);
        Assert.DoesNotContain(_sink.Lines, line => line.Contains("private-marker-77c1", StringComparison.Ordinal));
    }

    /// <summary>A stored model leads its seat only with a usable key, and the key is nowhere.</summary>
    /// <remarks>
    /// <para>Purpose: Proves which seats call the model server after a load: a stored model with a key does, with no key, an empty key or an unusable key does not, and <c>--ai-models scripted</c> does not.</para>
    /// <para>When to use: Run it after a change to the load's key or model rules.</para>
    /// <para>Expected outcome: As described. The made-up key is in no log line and no file, and the unusable text is in no log line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStoredModelLeadsOnlyWithAUsableKeyAndTheKeyIsNowhere()
    {
        using var folder = new TemporaryFolder();
        await using (var first = new ScriptedModelServer())
        {
            Enqueue(first);
            await MatchRunner.RunAsync(New("haa", folder.Path, 1, first, "scripted/one,scripted/two"), TestContext.Current.CancellationToken);
        }

        Assert.Equal("scripted/one", MatchFileInspector.Inspect(Directory.GetFiles(folder.Path, "*.sqlite").Single()).Seats[1].ModelId);

        await using (var led = new ScriptedModelServer())
        {
            Enqueue(led);
            await MatchRunner.RunAsync(Load(folder.Path, 1, server: led, key: FakeKey), TestContext.Current.CancellationToken);
            Assert.Contains(led.Requests, Chat);
        }

        foreach ((string? key, string reason) in new (string?, string)[] { (null, "holds no key"), ("", "holds no key"), ("unusable-key-\u00e9", "holds no usable key") })
        {
            await using var idle = new ScriptedModelServer();
            Enqueue(idle);
            await MatchRunner.RunAsync(Load(folder.Path, 1, server: idle, key: key), TestContext.Current.CancellationToken);
            Assert.Empty(idle.Requests);
            Assert.Contains(_sink.Lines, line => line.Contains("scripted commander: the match names the model scripted/one", StringComparison.Ordinal) && line.Contains(reason, StringComparison.Ordinal));
            Assert.Equal("scripted/one", MatchFileInspector.Inspect(Directory.GetFiles(folder.Path, "*.sqlite").Single()).Seats[1].ModelId);
        }

        await using (var scripted = new ScriptedModelServer())
        {
            Enqueue(scripted);
            await MatchRunner.RunAsync(Load(folder.Path, 1, server: scripted, key: FakeKey, models: "scripted"), TestContext.Current.CancellationToken);
            Assert.Empty(scripted.Requests);
        }

        Assert.DoesNotContain(_sink.Lines, line => line.Contains(FakeKey, StringComparison.Ordinal) || line.Contains("unusable-key-\u00e9", StringComparison.Ordinal));
        byte[] bytes = await File.ReadAllBytesAsync(Directory.GetFiles(folder.Path, "*.sqlite").Single(), TestContext.Current.CancellationToken);
        Assert.DoesNotContain(FakeKey, System.Text.Encoding.Latin1.GetString(bytes), StringComparison.Ordinal);
    }

    /// <summary>A finished match logs its result and starts no session.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the finished path of the console.</para>
    /// <para>When to use: Run it after a change to the load.</para>
    /// <para>Expected outcome: The sentence is logged, no turn is played, and the file's bytes stay the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinishedMatchIsOnlyReported()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("aa", folder.Path, 1), TestContext.Current.CancellationToken);
        string file = Directory.GetFiles(folder.Path, "*.sqlite").Single();
        var (database, state) = await MatchDatabase.OpenAsync(file, PackFolders.Load(Load(folder.Path, 1), "western_europe"), TestContext.Current.CancellationToken);
        await using (database)
        {
            database.Store(state with { Phase = AgentWars.Core.State.MatchPhase.Ended, Result = new AgentWars.Core.Outcomes.MatchResult(AgentWars.Core.Outcomes.GameEndReason.TurnLimit, null) });
        }

        byte[] before = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);

        int turns = await MatchRunner.RunAsync(Load(folder.Path, 1), TestContext.Current.CancellationToken);

        Assert.Equal(-1, turns);
        Assert.Contains(_sink.Lines, line => line.Contains("The match is finished and cannot be played on", StringComparison.Ordinal));
        Assert.Equal(before, await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken));
    }

    /// <summary>A log that keeps its lines.</summary>
    private sealed class Sink : ILogSink
    {
        /// <summary>The lines.</summary>
        private readonly ConcurrentQueue<string> _lines = new();

        /// <summary>A copy of the lines so far.</summary>
        public IReadOnlyList<string> Lines => [.. _lines];

        /// <summary>Keeps a line.</summary>
        public void Write(LogLevel level, string line) => _lines.Enqueue(line);
    }
}
