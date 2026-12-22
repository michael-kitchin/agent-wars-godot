using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Recording;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Recording;

/// <summary>Plays matches against real files and reads back what the recorder wrote.</summary>
/// <remarks>
/// <para>Purpose: Proves the frames and events of the strategic turns, across a stop and a load, and that an event bound to a seat holds only that seat's facts.</para>
/// <para>When to use: Run it after a change to the recorder, the keeper or the turn cycle.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class MatchRecordingTests
{
    /// <summary>Makes the options of a new console match. Each letter is a seat, h for a human and a for an AI.</summary>
    private static RunnerOptions New(string kinds, string folder, int turns) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [.. kinds.Select(letter => letter == 'h' ? SeatKind.Human : SeatKind.Ai)],
        Turns = turns,
        Seed = 1,
        MapId = "western_europe",
        MatchesFolder = folder,
        LogLevel = LogLevel.Info,
        Ai = ModelOptions.Scripted,
    };

    /// <summary>Makes the options that load the only match of a folder.</summary>
    private static RunnerOptions Load(string folder, int turns) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [],
        Turns = turns,
        Seed = 1,
        MatchesFolder = folder,
        LogLevel = LogLevel.Info,
        Load = new LoadOptions(Directory.GetFiles(folder, "*.sqlite").Single(), [], [], ImmutableDictionary<string, string>.Empty),
        EnvironmentReader = _ => null,
    };

    /// <summary>Opens the records of the only match of a folder.</summary>
    private static MatchRecordReader Open(string folder) => MatchRecordReader.Open(Directory.GetFiles(folder, "*.sqlite").Single());

    /// <summary>Lists the types of a turn's events.</summary>
    private static IEnumerable<string> TypesOf(MatchRecordReader reader, int turn) => reader.EventsOf(new StepKey(turn, null, 0)).Select(row => row.Type);

    /// <summary>A match of three turns has the frames s1 to s4 and each turn's events.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the first frame, the frame after each resolved turn and the events of a turn.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: Four steps, <c>match_started</c> at s1, and for each turn the orders of both seats, the resolution and both playbacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AThreeTurnMatchHasFramesOneToFourWithoutAGap()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("aa", folder.Path, 3), TestContext.Current.CancellationToken);

        using MatchRecordReader reader = Open(folder.Path);

        Assert.Equal(Enumerable.Range(1, 4).Select(turn => new StepKey(turn, null, 0)), reader.Steps);
        Assert.Contains(RecordTypes.MatchStarted, TypesOf(reader, 1));
        for (int turn = 1; turn <= 3; turn++)
        {
            string[] types = [.. TypesOf(reader, turn).Where(type => type != RecordTypes.MatchStarted)];
            Assert.Equal(2, types.Count(type => type == RecordTypes.OrdersCommitted));
            Assert.Equal(1, types.Count(type => type == RecordTypes.StrategicResolution));
            Assert.Equal(2, types.Count(type => type == RecordTypes.SeatPlayback));
        }

        Assert.DoesNotContain(RecordTypes.MatchEnded, Enumerable.Range(1, 4).SelectMany(turn => TypesOf(reader, turn)));
    }

    /// <summary>A stopped match loads and goes on with the next step, and nothing is resolved twice.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a load adds <c>match_loaded</c> to the open step, continues the numbering and records no turn again.</para>
    /// <para>When to use: Run it after a change to the load or the recorder.</para>
    /// <para>Expected outcome: Steps s1 to s5, one resolution for each of turns 1 to 4, and no <c>match_ended</c> after a run limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadGoesOnWithTheNextStepAndResolvesNothingTwice()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("haa", folder.Path, 2), TestContext.Current.CancellationToken);
        await MatchRunner.RunAsync(Load(folder.Path, 2), TestContext.Current.CancellationToken);

        using MatchRecordReader reader = Open(folder.Path);

        Assert.Equal(Enumerable.Range(1, 5).Select(turn => new StepKey(turn, null, 0)), reader.Steps);
        Assert.Contains(RecordTypes.MatchLoaded, TypesOf(reader, 3));
        int[] resolutions = [.. Enumerable.Range(1, 5).Select(turn => TypesOf(reader, turn).Count(type => type == RecordTypes.StrategicResolution))];
        Assert.Equal([1, 1, 1, 1, 0], resolutions);
        Assert.DoesNotContain(RecordTypes.MatchEnded, Enumerable.Range(1, 5).SelectMany(turn => TypesOf(reader, turn)));
    }

    /// <summary>An event bound to a seat holds only that seat's facts.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a seat's playback row carries that seat's report and that the all-sides resolution is bound to no seat.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: Every <c>seat_playback</c> report names the row's seat, and <c>strategic_resolution</c> has no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatBoundEventHoldsOnlyThatSeatsFacts()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New("aa", folder.Path, 2), TestContext.Current.CancellationToken);

        using MatchRecordReader reader = Open(folder.Path);
        RecordRow[] rows = [.. reader.EventsOf(new StepKey(1, null, 0))];

        Assert.All(rows.Where(row => row.Type == RecordTypes.StrategicResolution), row => Assert.Null(row.Seat));
        RecordRow[] playbacks = [.. rows.Where(row => row.Type == RecordTypes.SeatPlayback)];
        Assert.Equal(2, playbacks.Length);
        foreach (RecordRow row in playbacks)
        {
            SeatPlaybackFacts facts = reader.Payload<SeatPlaybackFacts>(row);
            Assert.Equal(row.Seat, facts.Report?.Seat);
        }

        RecordRow[] orders = [.. rows.Where(row => row.Type == RecordTypes.OrdersCommitted)];
        Assert.Equal([new SeatId(1), new SeatId(2)], orders.Select(row => row.Seat!.Value).Order());
        Assert.All(orders, row => Assert.NotNull(reader.Payload<OrderSet>(row)));
    }

    /// <summary>A match recorded to a store and one that ignores steps end in the same state.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the recorder only reads results, so it changes no draw.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: The same turn, control, credits and unit counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task RecordingChangesNoDraw()
    {
        var maps = new MapFixture();
        await using var recorded = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3);
        await using var ignored = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, store: new IgnoringStore());
        await recorded.WaitUntilAsync(() => recorded.Match.IsEnded);
        await ignored.WaitUntilAsync(() => ignored.Match.IsEnded);

        Assert.Equal(Signature(recorded.Match.State), Signature(ignored.Match.State));
        Assert.NotEmpty(((RecordingMatchStore)recorded.Store).Steps);
    }

    /// <summary>Writes the facts that a different draw would change.</summary>
    private static string Signature(AgentWars.Core.State.MatchState state) =>
        string.Join('|', state.TurnNumber, state.Control.Count, string.Join(',', state.Seats.Select(seat => seat.Credits)), state.Units.Length);

    /// <summary>A store that keeps nothing.</summary>
    private sealed class IgnoringStore : IMatchStore
    {
        /// <summary>Drops the step.</summary>
        public void Append(MatchStep recorded)
        {
        }

        /// <summary>Drops the state.</summary>
        public void Store(AgentWars.Core.State.MatchState state)
        {
        }

        /// <summary>Always has room.</summary>
        public Task WaitForRoomAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken) => Task.FromException<T>(new MatchStorageException("This store keeps no file."));
    }
}
