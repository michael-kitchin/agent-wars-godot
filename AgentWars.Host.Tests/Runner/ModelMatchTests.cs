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
    /// <summary>A key that is not real.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests look for it in logs and files, to prove it never leaks.</para>
    /// <para>When to use: As the model key of a test match and as the text to search for.</para>
    /// <para>Expected outcome: The string <c>test-key-not-real</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real";

    /// <summary>The reply of the model list request.</summary>
    /// <remarks>
    /// <para>Purpose: The service is asked for its models before the first consultation, and the scripted server must answer.</para>
    /// <para>When to use: As the first reply a test queues.</para>
    /// <para>Expected outcome: A model list with no entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ModelList = """{"data":[]}""";

    /// <summary>A chat reply with a strategy and one row for a unit that does not exist.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the log and file checks a strategy and a unit name to search for, and gives the reader a refused row to count.</para>
    /// <para>When to use: As the reply that a test queues for each consultation.</para>
    /// <para>Expected outcome: A completion with the strategy <c>Hold the northern line quietly.</c>, and a usage record with cost and token counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OrdersReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold the northern line quietly.\",\"propaganda\":\"\",\"orders\":[{\"unitId\":\"made-up-unit\",\"action\":\"explicit_move\",\"destination\":\"ZZ\"}]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>The log lines the test run writes.</summary>
    /// <remarks>
    /// <para>Purpose: Collects what the match logs so a test can search it.</para>
    /// <para>When to use: Set up in the constructor, read after the match.</para>
    /// <para>Expected outcome: Every line logged at trace level or above while the test runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Sink _sink = new();

    /// <summary>Routes the game log into the sink at trace level.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every test look at what the match logs, including the finest lines.</para>
    /// <para>When to use: Runs before each test.</para>
    /// <para>Expected outcome: The log writes into the sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelMatchTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Puts the game log back to its default.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the sink from receiving lines of other tests.</para>
    /// <para>When to use: Runs after each test.</para>
    /// <para>Expected outcome: The log is at info level with no sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Builds the options of a three-turn local match on Western Europe.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the setup of the tests: the letters say which seats are human and which are AI, and the models say which AI seats have a model.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: Local options with a fixed seed, the folder for match files, and, when models are named, the models, the fake key and the server's address.</para>
    /// </remarks>
    /// <param name="kinds">One letter for each seat, h for human and anything else for AI.</param>
    /// <param name="folder">The folder that receives the match file.</param>
    /// <param name="server">The scripted model server, or none.</param>
    /// <param name="models">The comma separated models of the AI seats, or none for scripted seats.</param>
    /// <exception cref="FormatException">The models do not fit the number of AI seats.</exception>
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

    /// <summary>Two model-led seats play three turns, and no key, strategy or unit name from a reply is logged or saved.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the privacy of a model match end to end through the runner.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match ends after 3 turns, the server saw a chat request, no log line holds the key, the strategy or the made-up unit, the log counts one refused row for seat 2, and the match file does not hold the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
        Assert.All(_sink.Lines, line => Assert.DoesNotContain("made-up-unit", line, StringComparison.Ordinal));
        Assert.Contains(_sink.Lines, line => line.Contains("Rows of seat2 on turn 1: 1 refused (", StringComparison.Ordinal));
        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        byte[] bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(FakeKey, System.Text.Encoding.Latin1.GetString(bytes), StringComparison.Ordinal);
    }

    /// <summary>Two model-led seats talk, and the file of the match holds messages, stances and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the whole path with the real runner and a server on this machine: the talk call, the storing of what was said, and the file. Each reply holds the fields of a talk and of an orders reply, so it fits whichever call takes it. Nothing said is logged.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The match ends, the file holds lines from both AI seats to the human, a stance and a proposed agreement from each, and no log line holds a text of the replies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoModelLedSeatsTalkAndTheFileHoldsMessagesStancesAndAgreements()
    {
        using var folder = new TemporaryFolder();
        AgentWars.Core.Maps.GameMap map = AgentWars.Core.Maps.GameMapLoader.Load(PackFolder.Root(), "western_europe");
        string human = new AgentWars.Host.Sessions.HostedMatch(map, SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Ai), 1, new AgentWars.Core.Randomness.SeededRandomSources()).State.Seats[0].Code.ToString();
        string reply = "{\"provider\":\"Scripted\",\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":\"" +
            "{\\\"messages\\\":[{\\\"to\\\":\\\"" + human + "\\\",\\\"text\\\":\\\"Secret greeting of the model.\\\"}]," +
            "\\\"stances\\\":[{\\\"toward\\\":\\\"" + human + "\\\",\\\"stance\\\":\\\"cordial\\\",\\\"trust\\\":3,\\\"threat\\\":1,\\\"reason\\\":\\\"Secret reason.\\\"}]," +
            "\\\"agreements\\\":[{\\\"id\\\":0,\\\"with\\\":\\\"" + human + "\\\",\\\"kind\\\":\\\"non_aggression\\\",\\\"terms\\\":\\\"Secret terms.\\\",\\\"zone\\\":[],\\\"against\\\":\\\"none\\\",\\\"endTurn\\\":6,\\\"status\\\":\\\"proposed\\\",\\\"intent\\\":\\\"keep\\\",\\\"reason\\\":\\\"Secret pact reason.\\\"}]," +
            "\\\"strategy\\\":\\\"Hold quietly.\\\",\\\"propaganda\\\":\\\"\\\",\\\"orders\\\":[]}\"}}],\"usage\":{\"cost\":0.002,\"prompt_tokens\":150,\"completion_tokens\":20}}";
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, ModelList));
        for (int index = 0; index < 40; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, reply));
        }

        RunnerOptions options = Options("haa", folder.Path, server, null) with
        {
            Ai = ModelOptions.Parse(new Dictionary<string, string> { ["--ai-models"] = "scripted/one,scripted/two", ["--consult"] = "every-turn" }, 2),
            AiKey = new AgentWars.Core.ModelCalls.ApiKey(FakeKey),
        };

        int turns = await MatchRunner.RunAsync(options, TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        AgentWars.Core.Diplomacy.MatchDiplomacy held = AgentWars.Core.Storage.MatchStateReader.Read(file, map).Diplomacy;
        Assert.Contains(held.Messages, message => message.From.Number == 2 && message.Text == "Secret greeting of the model.");
        Assert.Contains(held.Messages, message => message.From.Number == 3 && message.Text == "Secret greeting of the model.");
        Assert.NotEmpty(held.Stances);
        Assert.NotEmpty(held.Agreements);
        Assert.All(_sink.Lines, line => Assert.DoesNotContain("Secret", line, StringComparison.Ordinal));
        Assert.Contains(_sink.Lines, line => line.Contains("Messages: AI messages on", StringComparison.Ordinal));
    }

    /// <summary>A service that answers with an error does not stop the match.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a failed consultation falls back to standing orders.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match still ends after 3 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailingServiceStillLetsTheMatchFinish()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(500, "down"));

        int turns = await MatchRunner.RunAsync(Options("ha", folder.Path, server, "scripted/one"), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
    }

    /// <summary>AI seats with no model named never call the service.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that scripted seats stay off the network.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match ends after 3 turns and the server saw no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMatchWithNoModelMakesNoRequest()
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();

        int turns = await MatchRunner.RunAsync(Options("haa", folder.Path, server, null), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        Assert.Empty(server.Requests);
    }

    /// <summary>A match with only human seats makes no request even when a key is set.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a key alone never starts a model call.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match ends after 3 turns and the server saw no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A log sink that keeps its lines.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read what the game log wrote.</para>
    /// <para>When to use: Registered with the game log in the constructor.</para>
    /// <para>Expected outcome: Holds each written line in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Sink : ILogSink
    {
        /// <summary>The lines written so far.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the lines safely because the match logs from several tasks.</para>
        /// <para>When to use: Written by <see cref="Write"/> and read by <see cref="Lines"/>.</para>
        /// <para>Expected outcome: Every line, in the order they arrived.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ConcurrentQueue<string> _lines = new();

        /// <summary>A copy of the lines written so far.</summary>
        /// <remarks>
        /// <para>Purpose: Lets the tests search the log after the match.</para>
        /// <para>When to use: After the match has finished.</para>
        /// <para>Expected outcome: A snapshot of the lines.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public IReadOnlyList<string> Lines => [.. _lines];

        /// <summary>Keeps one log line.</summary>
        /// <remarks>
        /// <para>Purpose: Implements the sink the game log writes to.</para>
        /// <para>When to use: Called by the game log for each line at or above its level.</para>
        /// <para>Expected outcome: The line is added to the queue and the level is ignored.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="level">The level of the line.</param>
        /// <param name="line">The text of the line.</param>
        public void Write(LogLevel level, string line) => _lines.Enqueue(line);
    }
}
