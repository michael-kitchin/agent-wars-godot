using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Timelines;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Host.Tests.Replay;

/// <summary>Tests the list of steps of a match file and the record of which seat saw which beat.</summary>
/// <remarks>
/// <para>Purpose: Proves the order that a running host really writes, the count of a battle's steps and that a seat's list holds only the beats that it saw.</para>
/// <para>When to use: Run it after a change to the recorder, the sight record or the timeline.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class ReplayTimelineTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Reads the timeline of an open file for every side.</summary>
    private static Task<ImmutableArray<TimelineStep>> EverySideAsync(MatchDatabase database) =>
        database.ReadRecordsAsync(reader => ReplayTimeline.For(reader.FrameMarks(), ReplayViewer.EverySide, null), TestContext.Current.CancellationToken);

    /// <summary>A marker battle stands after its turn and a battle picked after Ready before the new turn.</summary>
    [Fact]
    public async Task AMarkerBattleComesAfterItsTurnAndAReadyBattleBeforeTheNext()
    {
        var settings = new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every);
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, store: database, prepare: opening =>
            BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, opening, settings, 1, 2), BattleScenes.OtherHex(maps.Map), 1, 2));
        await using TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        await client.SendAsync(new ReadyRequest(1, AgentWars.Core.Orders.OrderSet.Empty));
        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is not null);
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State is { Battle: null, TurnNumber: 2 });

        ImmutableArray<TimelineStep> steps = [];
        await harness.WaitUntilAsync(() => (steps = EverySideAsync(database).GetAwaiter().GetResult()).Any(step => step is { Turn: 2, IsBeat: false }));

        string shape = string.Join(' ', steps.Select(step => step.IsBeat ? $"{step.Turn}b" : $"{step.Turn}")).Replace("1b 1b", "1b", StringComparison.Ordinal);
        Assert.Equal("1 1b 2b 2", shape);
    }

    /// <summary>A battle that has played two beats and is open has three steps, the opening position included.</summary>
    [Fact]
    public async Task AnOpenBattleHasOneStepForEachBeatPlayedAndOneForTheNext()
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, store: database, prepare: opening =>
        {
            MatchState contested = BattleScenes.Contested(maps.Map, opening, ReplayHistory.Every, 1, 2);
            return BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State!;
        });
        await using TestClient client = await harness.ConnectSeatedClientAsync(1);
        BattleUpdate update = await client.WaitForAsync<BattleUpdate>(found => found.View is not null);
        for (int played = 0; played < 2; played++)
        {
            int beat = update.View!.Beat;
            await client.SendAsync(new BeatReadyRequest(beat, BeatOrders.None));
            update = await client.WaitForAsync<BattleUpdate>(found => found.View?.Beat == beat + 1);
        }

        ImmutableArray<TimelineStep> steps = [];
        await harness.WaitUntilAsync(() => (steps = EverySideAsync(database).GetAwaiter().GetResult()).Count(step => step.IsBeat) >= 3);

        Assert.Equal([1, 2, 3], steps.Where(step => step.IsBeat).Select(step => step.Beat));
    }

    /// <summary>A battle that was fought to its end adds one step for each beat it resolved, and the step after it carries its last beat.</summary>
    [Fact]
    public async Task ABattleFoughtToItsEndAddsOneStepForEachBeat()
    {
        var aiOnly = new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Off);
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 2, store: database, prepare: opening => BattleScenes.Contested(maps.Map, opening, aiOnly, 1, 2));
        await harness.Running;

        (ImmutableArray<TimelineStep> steps, int resolved, ReplayStep after) = await database.ReadRecordsAsync(reader =>
        {
            ImmutableArray<TimelineStep> all = ReplayTimeline.For(reader.FrameMarks(), ReplayViewer.EverySide, null);
            int beats = reader.EventsOfType(AgentWars.Host.Recording.RecordTypes.TacticalResolution).Count(entry => entry.Step.Turn == 2);
            return (all, beats, ReplaySteps.Build(reader, maps.Map, new TimelineStep(2, null, 0), ReplayViewer.EverySide, null));
        }, TestContext.Current.CancellationToken);

        Assert.NotEqual(0, resolved);
        Assert.Equal(Enumerable.Range(1, resolved), steps.Where(step => step is { Turn: 2, IsBeat: true }).Select(step => step.Beat));
        Assert.NotNull(after.BattleEnd);
        Assert.NotNull(after.BattleEnd!.EndReason);
        TimelineStep first = steps.First(step => step is { Turn: 2, IsBeat: true });
        ImmutableArray<bool> plays = await database.ReadRecordsAsync(
            reader => steps.Where(step => step.Turn == 2).Select(step => ReplaySteps.Build(reader, maps.Map, step, ReplayViewer.EverySide, null).PlaysTurn).ToImmutableArray(),
            TestContext.Current.CancellationToken);
        Assert.Equal(1, plays.Count(value => value));
        Assert.True(plays[0]);
        Assert.Equal(first, steps.First(step => step.Turn == 2));
    }

    /// <summary>A loaded match's record answers as the notes of the states that were written.</summary>
    [Fact]
    public async Task ALoadedMatchAnswersAsTheRunningMatchDid()
    {
        var history = new ReplayHistory(maps.Map);
        using var folder = new TemporaryFolder();
        string path = await history.WriteAsync(folder.Path, watcherLosesSight: true);
        MatchState opening = history.Opening();
        MatchState beat1 = history.Fighting(opening);
        MatchState beat2 = beat1 with { Battle = beat1.Battle! with { Beat = 2 }, Units = [.. beat1.Units.Where(unit => unit.Owner != Owner.Of(new SeatId(3)))] };
        var running = new BattleSightIndex(maps.Map);
        running.Note(beat1);
        running.Note(beat2);
        var loaded = new BattleSightIndex(maps.Map);

        int read = await loaded.FillAsync(new FileReadStore(path), opening, TestContext.Current.CancellationToken);

        Assert.Equal(2, read);
        string battle = beat1.Battle!.Id.Value;
        foreach (int seat in new[] { 1, 2, 3 })
        {
            foreach (int beat in new[] { 1, 2 })
            {
                var step = new TimelineStep(1, battle, beat);
                Assert.Equal(running.SawBeat(new SeatId(seat), step), loaded.SawBeat(new SeatId(seat), step));
            }
        }

        Assert.True(loaded.SawBeat(new SeatId(3), new TimelineStep(1, battle, 1)));
        Assert.False(loaded.SawBeat(new SeatId(3), new TimelineStep(1, battle, 2)));
    }

    /// <summary>A solo match whose person fought reads no frame, and a person who takes an AI seat over later has the beats that it saw.</summary>
    [Fact]
    public async Task AFrameIsReadOnlyForAPersonWhoDidNotFight()
    {
        var history = new ReplayHistory(maps.Map);
        using var folder = new TemporaryFolder();
        string path = await history.WriteAsync(folder.Path, seatCode: "HAA");
        var solo = new BattleSightIndex(maps.Map);
        var handed = new BattleSightIndex(maps.Map);
        string battle = history.Fighting(history.Opening("HAA")).Battle!.Id.Value;

        int soloRead = await solo.FillAsync(new FileReadStore(path), history.Opening("HAA"), TestContext.Current.CancellationToken);
        int handedRead = await handed.FillAsync(new FileReadStore(path), history.Opening("HAH"), TestContext.Current.CancellationToken);

        Assert.Equal(0, soloRead);
        Assert.Equal(2, handedRead);
        Assert.True(solo.SawBeat(new SeatId(1), new TimelineStep(1, battle, 2)));
        Assert.True(handed.SawBeat(new SeatId(3), new TimelineStep(1, battle, 2)));
    }

    /// <summary>A beat whose frame is damaged counts as not seen by a seat that did not fight.</summary>
    [Fact]
    public async Task ADamagedFrameCountsAsNotSeen()
    {
        var history = new ReplayHistory(maps.Map);
        using var folder = new TemporaryFolder();
        string path = await history.WriteAsync(folder.Path);
        string battle = history.Fighting(history.Opening()).Battle!.Id.Value;
        using (var connection = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE match_records SET payload = X'00' WHERE kind = 'frame' AND step_key = $1";
            command.Parameters.AddWithValue("$1", new StepKey(1, new BattleId(battle), 2).ToString());
            command.ExecuteNonQuery();
        }

        var index = new BattleSightIndex(maps.Map);

        await index.FillAsync(new FileReadStore(path), history.Opening(), TestContext.Current.CancellationToken);

        Assert.True(index.SawBeat(new SeatId(3), new TimelineStep(1, battle, 1)));
        Assert.False(index.SawBeat(new SeatId(3), new TimelineStep(1, battle, 2)));
        Assert.True(index.SawBeat(new SeatId(1), new TimelineStep(1, battle, 2)));
    }
}
