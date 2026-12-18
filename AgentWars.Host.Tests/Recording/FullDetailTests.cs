using System.Collections.Concurrent;
using System.Text.Json;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Recording;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Recording;

/// <summary>Plays model-led seats with full detail on, against a fake model and a made-up key.</summary>
/// <remarks>
/// <para>Purpose: Proves a full-detail file holds the exchanges and the draws, that the key is nowhere in it or in a log line, and that the draws play back.</para>
/// <para>When to use: Run it after a change to the exchange builder, the recorder or the random sources.</para>
/// <para>Expected outcome: Each test passes. Only made-up text and a made-up key are used.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
[Collection("SharedLogger")]
public sealed class FullDetailTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    // The plus sign is written as \u002B in JSON, so the plain and the escaped forms differ.
    /// <summary>A made-up key for these tests only.</summary>
    private const string Key = "made+up/key-4477";

    /// <summary>The made-up key as JSON writes it.</summary>
    private const string Escaped = "made\\u002Bup/key-4477";

    /// <summary>Keeps the log lines of a test.</summary>
    private readonly Sink _sink = new();

    /// <inheritdoc />
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Writes every recorded payload as one text.</summary>
    private static string Everything(RecordingMatchStore store) =>
        string.Concat(store.Steps.SelectMany(step => step.Records).Select(record => JsonSerializer.Serialize(record.Payload, record.Payload.GetType(), ViewJson.Options)));

    /// <summary>Lists the records of one type.</summary>
    private static IEnumerable<MatchRecord> Of(RecordingMatchStore store, string type) =>
        store.Steps.SelectMany(step => step.Records).Where(record => record.Type == type);

    /// <summary>Readies the first turn for each client.</summary>
    private static async Task ReadyBothAsync(params TestClient[] clients)
    {
        foreach (TestClient client in clients)
        {
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }
    }

    /// <summary>Plays the first turn with a model-led third seat, and leaves the session running.</summary>
    private async Task<ModelSessionHarness> PlayAsync(FakeModelCalls calls, FullDetail? detail)
    {
        GameLog.Configure(LogLevel.Trace, _sink);
        var harness = new ModelSessionHarness(maps.Map, "HHA", calls, new ModelSessionSetup { Detail = detail, Key = Key });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);
        await ReadyBothAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);
        return harness;
    }

    /// <summary>Makes a model that repeats the key in both of its forms.</summary>
    private static FakeModelCalls Leaking() => new((_, _, _) => Task.FromResult(FakeModelCalls.Text(
        $$"""{"strategy":"Fine.","propaganda":"","orders":[],"note":"The key {{Key}} and {{Escaped}} again"}""")));

    /// <summary>Both events are present, and the key is in no payload, even when the reply repeats it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the exchanges and the draws are kept and the key is taken out in its plain and its escaped form.</para>
    /// <para>When to use: Run it after a change to the exchange builder.</para>
    /// <para>Expected outcome: At least one exchange and one draws event, the key's placeholder in the exchange, and neither form of the key anywhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ExchangesAndDrawsAreKeptAndTheKeyIsNot()
    {
        await using ModelSessionHarness harness = await PlayAsync(Leaking(), FullDetail.When(true));

        string exchange = JsonSerializer.Serialize(Of(harness.Store, RecordTypes.ConsultationExchange).First().Payload, ViewJson.Options);
        string everything = Everything(harness.Store);

        Assert.NotEmpty(Of(harness.Store, RecordTypes.RandomDraws));
        Assert.Contains(ApiKey.Placeholder, exchange, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(Escaped, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(JsonEncodedText.Encode(Key).ToString(), everything, StringComparison.Ordinal);
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(Key, line, StringComparison.Ordinal));
        Assert.All(_sink.Lines, line => Assert.DoesNotContain("and made", line, StringComparison.Ordinal));
    }

    /// <summary>A tool call's arguments that repeat the key are redacted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves JSON inside a string is walked, because a tool call's arguments are a JSON text in a string.</para>
    /// <para>When to use: Run it after a change to the exchange builder.</para>
    /// <para>Expected outcome: The key is in no payload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AToolCallsArgumentsAreRedactedToo()
    {
        var calls = new FakeModelCalls((index, _, _) => Task.FromResult(index == 0
            ? FakeModelCalls.Tool("set_build_queue", $$"""{"hex":"{{Key}}","unitType":"{{Escaped}}","count":1}""")
            : FakeModelCalls.Text("""{"strategy":"x","propaganda":"","orders":[]}""")));

        await using ModelSessionHarness harness = await PlayAsync(calls, FullDetail.When(true));

        string everything = Everything(harness.Store);
        Assert.NotEmpty(Of(harness.Store, RecordTypes.ConsultationExchange));
        Assert.DoesNotContain(Key, everything, StringComparison.Ordinal);
        Assert.DoesNotContain(Escaped, everything, StringComparison.Ordinal);
    }

    /// <summary>A failed call keeps its status and neither its body nor the key.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a provider's words, which may repeat the key, are not kept.</para>
    /// <para>When to use: Run it after a change to the exchange builder.</para>
    /// <para>Expected outcome: An exchange with status 401, no reply, and no key anywhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedCallKeepsItsStatusAndNotItsBody()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(ChatResult.Failure($"the key {Key} was refused for ACCOUNT-31", 401)));

        await using ModelSessionHarness harness = await PlayAsync(calls, FullDetail.When(true));

        ConsultationExchangeFacts facts = Assert.IsType<ConsultationExchangeFacts>(Of(harness.Store, RecordTypes.ConsultationExchange).First().Payload);
        string everything = Everything(harness.Store);
        Assert.Equal(401, facts.HttpStatus);
        Assert.Null(facts.Reply);
        Assert.DoesNotContain(Key, everything, StringComparison.Ordinal);
        Assert.DoesNotContain("ACCOUNT-31", everything, StringComparison.Ordinal);
    }

    /// <summary>With the switch off, nothing is wrapped and neither event is written.</summary>
    /// <remarks>
    /// <para>Purpose: Proves full detail is off by default.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: No exchange and no draws event, but the summaries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WithTheSwitchOffNothingIsKept()
    {
        await using ModelSessionHarness harness = await PlayAsync(Leaking(), null);

        Assert.Empty(Of(harness.Store, RecordTypes.ConsultationExchange));
        Assert.Empty(Of(harness.Store, RecordTypes.RandomDraws));
        Assert.NotEmpty(Of(harness.Store, RecordTypes.Consultation));
        Assert.False(((MatchStartedFacts)Of(harness.Store, RecordTypes.MatchStarted).First().Payload).FullDetail);
    }

    /// <summary>The key is in neither the bytes of the file nor its decompressed records, nor in a copy.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the written file, and a copy made while the match runs, hold no key.</para>
    /// <para>When to use: Run it after a change to the exchange builder or the payload packing.</para>
    /// <para>Expected outcome: Neither form of the key in the bytes or in any decompressed payload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheKeyIsNotInTheFileOrItsCopy()
    {
        await using ModelSessionHarness harness = await PlayAsync(Leaking(), FullDetail.When(true));
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        foreach (MatchStep step in harness.Store.Steps)
        {
            database.Append(step);
        }

        string copy = Path.Combine(folder.Path, "copy.sqlite");
        await database.SaveCopyAsync(copy, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        foreach (string file in new[] { database.FilePath, copy })
        {
            byte[] bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
            string raw = System.Text.Encoding.Latin1.GetString(bytes);
            Assert.DoesNotContain(Key, raw, StringComparison.Ordinal);
            Assert.DoesNotContain(Escaped, raw, StringComparison.Ordinal);
            using MatchRecordReader reader = MatchRecordReader.Open(file);
            int exchanges = 0;
            foreach (StepKey step in reader.Steps)
            {
                foreach (RecordRow row in reader.EventsOf(step))
                {
                    string text = reader.Payload<JsonElement>(row).GetRawText();
                    Assert.DoesNotContain(Key, text, StringComparison.Ordinal);
                    Assert.DoesNotContain(Escaped, text, StringComparison.Ordinal);
                    exchanges += row.Type == RecordTypes.ConsultationExchange ? 1 : 0;
                }
            }

            Assert.True(exchanges >= 1);
        }
    }

    /// <summary>No automatic save of a full-detail match holds the key.</summary>
    /// <remarks>
    /// <para>Purpose: The automatic saves are copies of the match file, so the full-detail switch must not put the key in them either.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: At least one automatic save, and none holds the made-up key, in its bytes or its records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheKeyIsInNoAutomaticSave()
    {
        await using ModelSessionHarness harness = await PlayAsync(Leaking(), FullDetail.When(true));
        using var folder = new TemporaryFolder();
        var saves = new AutosaveFolder(folder.Path);
        await using (MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken, saves))
        {
            foreach (MatchStep step in harness.Store.Steps)
            {
                database.Append(step);
                await database.FlushAsync(TestContext.Current.CancellationToken);
            }
        }

        string[] files = Directory.GetFiles(saves.Path);
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            string raw = System.Text.Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken));
            Assert.DoesNotContain(Key, raw, StringComparison.Ordinal);
            Assert.DoesNotContain(Escaped, raw, StringComparison.Ordinal);
            using MatchRecordReader reader = MatchRecordReader.Open(file);
            foreach (StepKey step in reader.Steps)
            {
                foreach (RecordRow row in reader.EventsOf(step))
                {
                    Assert.DoesNotContain(Key, reader.Payload<JsonElement>(row).GetRawText(), StringComparison.Ordinal);
                }
            }
        }
    }

    /// <summary>Recorded draws, played back, resolve the same turn to the same state.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the recorded draws are in the shape of a random draw log and are enough to repeat a turn.</para>
    /// <para>When to use: Run it after a change to the recording random sources.</para>
    /// <para>Expected outcome: The replay uses up the log and the two states are the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecordedDrawsPlayBackToTheSameState()
    {
        var recording = new RecordingRandomSources(new SeededRandomSources());
        AgentWars.Core.Seats.SeatList seats = SessionTestHarness.SeatsFor("HHA");
        var match = new HostedMatch(maps.Map, seats, 1, recording);
        Dictionary<SeatId, OrderSet> empty = seats.Seats.ToDictionary(seat => seat.Id, _ => OrderSet.Empty);
        match.Resolve(empty);
        RandomDrawsFacts facts = recording.Take() ?? throw new InvalidOperationException("Nothing was recorded.");

        var replay = new ReplayRandomSources(RandomDrawLog.Parse(JsonSerializer.Serialize(facts, ViewJson.Options)));
        var again = new HostedMatch(maps.Map, seats, 1, replay);
        again.Resolve(empty);

        replay.AssertFinished();
        Assert.NotEmpty(facts.Streams);
        Assert.Equal(JsonSerializer.Serialize(match.State.Units, ViewJson.Options), JsonSerializer.Serialize(again.State.Units, ViewJson.Options));
        Assert.Equal(match.State.TurnNumber, again.State.TurnNumber);
        Assert.Null(recording.Take());
    }

    /// <summary>A stream that was opened in an earlier step is listed again when it draws later.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the draws of a step refer to streams of the same step.</para>
    /// <para>When to use: Run it after a change to <see cref="RecordingRandomSources.Take"/>.</para>
    /// <para>Expected outcome: The second batch lists the old stream with the draw numbered 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOlderStreamThatDrawsLaterIsListedAgain()
    {
        var recording = new RecordingRandomSources(new SeededRandomSources());
        IRandomSource old = recording.Open(new RandomSequence(RandomPurpose.Doctrine, 5));
        old.NextDouble();
        Assert.NotNull(recording.Take());
        old.NextDouble();

        RandomDrawsFacts second = recording.Take() ?? throw new InvalidOperationException("Nothing was recorded.");

        Assert.Single(second.Streams);
        Assert.Equal("doctrine", second.Streams[0].Purpose);
        Assert.Equal(0, second.Draws[0][0]);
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
