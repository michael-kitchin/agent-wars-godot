using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the requests for the playback timeline and its steps that a session answers.</summary>
/// <remarks>
/// <para>Purpose: Proves that a seat gets its own timeline, that a hidden step and an unknown one are refused alike, and that a loaded match knows what each seat saw before it serves anyone.</para>
/// <para>When to use: Run it after a change to the replay requests, the sight record or the timeline.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class ReplayTimelineRequestTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Counts the reads of a store, and can hold them until a test lets them go.</summary>
    private sealed class CountedReads(IMatchStore inner, bool gated = false) : IMatchStore
    {
        /// <summary>Completed when the reads may go on.</summary>
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completed when the first read is asked for.</summary>
        private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>How many reads were asked for.</summary>
        private int _reads;

        /// <summary>How many reads were asked for.</summary>
        public int Reads => Volatile.Read(ref _reads);

        /// <summary>Completes when the first read was asked for.</summary>
        public Task Asked => _asked.Task;

        /// <summary>Lets every read go on.</summary>
        public void Open() => _gate.TrySetResult();

        /// <inheritdoc />
        public void Store(MatchState state) => inner.Store(state);

        /// <inheritdoc />
        public void Append(MatchStep recorded) => inner.Append(recorded);

        /// <inheritdoc />
        public Task WaitForRoomAsync(CancellationToken cancellationToken) => inner.WaitForRoomAsync(cancellationToken);

        /// <inheritdoc />
        public async Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _reads);
            _asked.TrySetResult();
            if (gated)
            {
                await _gate.Task.WaitAsync(cancellationToken);
            }

            return await inner.ReadRecordsAsync(read, cancellationToken);
        }
    }

    /// <summary>Makes a state with an open battle between seats 1 and 2.</summary>
    private MatchState Fighting(MatchState opening)
    {
        MatchState contested = BattleScenes.Contested(maps.Map, opening, ReplayHistory.Every, 1, 2);
        return BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
    }

    /// <summary>Asks for a client's timeline until it holds a step that passes.</summary>
    private static async Task<ImmutableArray<TimelineStep>> TimelineAsync(TestClient client, int firstRequest, Func<TimelineStep, bool> wanted)
    {
        for (int request = firstRequest; ; request++)
        {
            await client.SendAsync(new ReplayTimelineRequest(request));
            ReplayTimelineUpdate answer = await client.WaitForAsync<ReplayTimelineUpdate>(update => update.Request == request);
            Assert.Null(answer.Refusal);
            Assert.False(answer.Failed);
            ImmutableArray<TimelineStep> steps = TimelineRuns.Unpack(answer.Runs);
            if (steps.Any(wanted))
            {
                return steps;
            }

            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Asks for one step and gives the answer.</summary>
    private static async Task<ReplayStepUpdate> StepAsync(TestClient client, int request, TimelineStep step)
    {
        await client.SendAsync(new ReplayStepRequest(request, step));
        return await client.WaitForAsync<ReplayStepUpdate>(update => update.Request == request);
    }

    /// <summary>A party gets its timeline and a beat with its board, and the battle can still be stepped into after it ended.</summary>
    [Fact]
    public async Task APartyGetsItsTimelineAndABeatAlsoAfterTheBattleEnded()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: database, prepare: Fighting);
        await using TestClient host = await harness.ConnectSeatedClientAsync(1);
        await host.WaitForAsync<BattleUpdate>(update => update.View is not null);
        ImmutableArray<TimelineStep> open = await TimelineAsync(host, 1, step => step.IsBeat);

        await host.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        ReplayStepUpdate beat = await StepAsync(host, 50, open.First(step => step.IsBeat));

        Assert.Null(beat.Refusal);
        Assert.NotNull(beat.View);
        Assert.NotNull(beat.Battle);
        Assert.Equal(1, beat.Battle.View.Beat);
    }

    /// <summary>A seat that cannot see a battle is told nothing of it: its beat and a step that never was are refused alike, after the same reads.</summary>
    [Fact]
    public async Task ASeatThatCannotSeeABattleGetsNothingOfItAndTheSameRefusalAndReads()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        var counted = new CountedReads(database);
        await using var harness = new SessionTestHarness(maps.Map, "HAH", store: counted, prepare: opening => BattleScenes.Contested(maps.Map, opening, ReplayHistory.Every, 1, 2));
        await using TestClient fighter = await harness.ConnectSeatedClientAsync(1);
        await using TestClient watcher = await harness.ConnectSeatedClientAsync(3);
        await fighter.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        string battle = (await fighter.WaitForAsync<BattleUpdate>(update => update.View is not null)).View!.Id;
        var beat = new TimelineStep(1, battle, 1);
        await TimelineAsync(fighter, 100, step => step.IsBeat);

        int before = counted.Reads;
        ImmutableArray<TimelineStep> own = await TimelineAsync(watcher, 200, _ => true);
        int afterWatcher = counted.Reads;
        await TimelineAsync(fighter, 300, _ => true);
        int afterFighter = counted.Reads;
        ReplayStepUpdate hidden = await StepAsync(watcher, 400, beat);
        int afterHidden = counted.Reads;
        ReplayStepUpdate unknown = await StepAsync(watcher, 401, beat with { Beat = 40 });
        int afterUnknown = counted.Reads;
        ReplayStepUpdate unnamed = await StepAsync(watcher, 402, new TimelineStep(1, string.Empty, 1));
        ReplayStepUpdate huge = await StepAsync(watcher, 403, new TimelineStep(1, new string('x', 100_000), 1));
        ReplayStepUpdate turn = await StepAsync(watcher, 404, new TimelineStep(1, null, 0));

        Assert.DoesNotContain(own, step => step.IsBeat);
        Assert.Equal(1, afterWatcher - before);
        Assert.Equal(1, afterFighter - afterWatcher);
        Assert.Equal(afterUnknown - afterHidden, afterHidden - afterFighter);
        Assert.Equal("This step is not in your side's history.", hidden.Refusal);
        Assert.All(new[] { unknown, unnamed, huge }, answer => Assert.Equal(hidden.Refusal, answer.Refusal));
        Assert.Null(turn.Refusal);
        Assert.NotNull(turn.View);
    }

    /// <summary>A loaded match reads what its people saw of earlier beats before it serves any of them.</summary>
    [Fact]
    public async Task ALoadedMatchServesNobodyBeforeItKnowsWhatWasSeen()
    {
        var history = new ReplayHistory(maps.Map);
        using var folder = new TemporaryFolder();
        string path = await history.WriteAsync(folder.Path);
        var gated = new CountedReads(new FileReadStore(path), gated: true);
        await using var harness = new SessionTestHarness(maps.Map, "HHH", store: gated, loaded: history.Opening(), isLoaded: true);
        await using TestClient watcher = await harness.ConnectClientAsync();
        await watcher.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await gated.Asked.WaitAsync(harness.Token);
        bool servedEarly = !watcher.Received.IsEmpty;

        gated.Open();
        ImmutableArray<TimelineStep> own = await TimelineAsync(watcher, 1, _ => true);

        Assert.False(servedEarly);
        Assert.Equal([1, 2], own.Where(step => step.IsBeat).Select(step => step.Beat));
    }

    /// <summary>A second request while the first is read is told to wait.</summary>
    [Fact]
    public async Task ASecondTimelineRequestWhileTheFirstIsReadIsToldToWait()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        var gated = new CountedReads(database, gated: true);
        await using var harness = new SessionTestHarness(maps.Map, "HA", store: gated);
        await using TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ReplayTimelineRequest(1));
        await client.SendAsync(new ReplayTimelineRequest(2));
        ReplayTimelineUpdate refused = await client.WaitForAsync<ReplayTimelineUpdate>(update => update.Request == 2);
        gated.Open();
        ReplayTimelineUpdate served = await client.WaitForAsync<ReplayTimelineUpdate>(update => update.Request == 1);

        Assert.Equal("Wait for the step that is loading.", refused.Refusal);
        Assert.Null(served.Refusal);
    }

    /// <summary>A history with more steps or runs than one list can name is refused with its own sentence and never cut.</summary>
    [Fact]
    public void AHistoryOverTheLimitsIsRefused()
    {
        var request = new ReplayTimelineRequest(1);
        ImmutableArray<TimelineStep> turns = [.. Enumerable.Range(1, 100_001).Select(turn => new TimelineStep(turn, null, 0))];
        ImmutableArray<TimelineStep> broken = [.. Enumerable.Range(1, 10_001).Select(beat => new TimelineStep(1, "b", beat * 2))];

        var whole = Assert.IsType<ReplayTimelineUpdate>(ReplayRequests.TimelineUpdate(request, turns[..100_000]));

        Assert.Equal(100_000, Assert.Single(whole.Runs).Count);
        foreach (ImmutableArray<TimelineStep> history in new[] { turns, broken })
        {
            var refused = Assert.IsType<ReplayTimelineUpdate>(ReplayRequests.TimelineUpdate(request, history));
            Assert.Equal("This match's history is too long to replay.", refused.Refusal);
            Assert.Empty(refused.Runs);
        }
    }

    /// <summary>A beat that is too large loses its reports, then its battle's end, then its lead-in.</summary>
    [Fact]
    public void AnAnswerOverTheLineLimitLosesItsPartsInOrder()
    {
        MatchState state = Fighting(new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("AA"), 1, new SeededRandomSources()).State);
        MatchView view = AllSidesView.For(maps.Map, state);
        BattleView board = BattleViews.For(maps.Map, state, null)!.View!;
        var seat = new SeatId(1);
        var step = new ReplayStepUpdate(1, new TimelineStep(1, board.Id, 1), view)
        {
            ViewBefore = view,
            PlaysTurn = true,
            Battle = new BattlePart(board, null, null),
            BattleEnd = new BattleEndPart(board, new BeatPlayback(), null),
            OwnBattleEnd = new BattleEndPart(board, new BeatPlayback(), null),
            Reports = [new TurnReport(seat, new ProductionReport(seat, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], [])],
        };
        int Size(HostMessage message) => MessageCodec.Encode(message).Length;
        ReplayStepUpdate noReports = step with { Reports = [] };
        ReplayStepUpdate noEnd = noReports with { BattleEnd = null, OwnBattleEnd = null };
        ReplayStepUpdate noLead = noEnd with { ViewBefore = null, PlaysTurn = false };

        Assert.Same(step, ReplayRequests.Fitting(step, Size(step)));
        Assert.Equal(Size(noReports), Size(ReplayRequests.Fitting(step, Size(noReports))!));
        Assert.Equal(Size(noEnd), Size(ReplayRequests.Fitting(step, Size(noEnd))!));
        Assert.Equal(Size(noLead), Size(ReplayRequests.Fitting(step, Size(noLead))!));
        Assert.Null(ReplayRequests.Fitting(step, Size(noLead) - 1));
    }
}
