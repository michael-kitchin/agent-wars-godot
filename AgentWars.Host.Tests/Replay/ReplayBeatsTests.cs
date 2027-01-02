using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Timelines;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Replay;

/// <summary>Tests the beat steps that a replay builds from a battle that a session played into a match file.</summary>
/// <remarks>
/// <para>Purpose: Proves the beat numbering, that a beat is cut by the battle's own sight rule, and that a beat that was not recorded is refused.</para>
/// <para>When to use: Run it after a change to the recorder, the battle views or the replay steps.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class ReplayBeatsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Makes a state with an open battle between seats 1 and 2.</summary>
    private MatchState Fighting(MatchState opening)
    {
        HexCell hex = BattleScenes.Hex(maps.Map);
        MatchState contested = BattleScenes.Contested(maps.Map, opening, Every, 1, 2);
        return BattleSession.Start(maps.Map, contested, hex, new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
    }

    /// <summary>Plays a battle for two beats into a match file and reads what a test asks of it.</summary>
    private async Task<T> AfterTwoBeatsAsync<T>(Func<MatchRecordReader, BattleId, T> read)
    {
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, store: database, prepare: Fighting);
        await using TestClient host = await harness.ConnectSeatedClientAsync(1);
        BattleUpdate first = await host.WaitForAsync<BattleUpdate>(update => update.View is not null);
        BattleId battle = new(first.View!.Id);
        await host.SendAsync(new BeatReadyRequest(first.View.Beat, BeatOrders.None));
        BattleUpdate second = await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == first.View.Beat + 1);
        await host.SendAsync(new BeatReadyRequest(second.View!.Beat, BeatOrders.None));
        BattleUpdate third = await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == second.View.Beat + 1);
        await harness.WaitUntilAsync(() => database.ReadRecordsAsync(reader => reader.BattleSteps(battle).Length, TestContext.Current.CancellationToken).GetAwaiter().GetResult() >= third.View!.Beat);
        return await database.ReadRecordsAsync(reader => read(reader, battle), TestContext.Current.CancellationToken);
    }

    /// <summary>The timeline names each beat of a battle, and every beat after the first carries the one before it and its playback.</summary>
    /// <remarks>
    /// <para>Purpose: Proves what a past beat plays from.</para>
    /// <para>When to use: Run it after a change to the replay steps.</para>
    /// <para>Expected outcome: Beats 1 to 3, with nothing to play on the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoPlayedBeatsListThreeAndTheLastCarriesItsPlayback()
    {
        (ImmutableArray<int> beats, ReplayStep first, ReplayStep last) = await AfterTwoBeatsAsync((reader, battle) =>
        {
            ImmutableArray<TimelineStep> listed = [.. ReplayTimeline.For(reader.FrameMarks(), ReplayViewer.EverySide, new BattleSightIndex(maps.Map)).Where(step => step.IsBeat)];
            return (listed.Select(step => step.Beat).ToImmutableArray(), ReplaySteps.Build(reader, maps.Map, listed[0], ReplayViewer.EverySide, new BattleSightIndex(maps.Map)), ReplaySteps.Build(reader, maps.Map, listed[^1], ReplayViewer.EverySide, new BattleSightIndex(maps.Map)));
        });

        Assert.Equal([1, 2, 3], beats);
        Assert.NotNull(first.Battle);
        Assert.Null(first.Battle.ViewBefore);
        Assert.Null(first.Battle.Playback);
        Assert.NotNull(last.Battle);
        Assert.NotNull(last.Battle.ViewBefore);
        Assert.NotNull(last.Battle.Playback);
        Assert.Equal(3, last.Step.Beat);
    }

    /// <summary>A party's beat is cut by the battle's own sight rule, and a seat that saw nothing of it gets no such step.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that playback never shows more of a beat than the battle did.</para>
    /// <para>When to use: Run it after a change to the replay steps.</para>
    /// <para>Expected outcome: The party's view equals the projection of the stored frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABeatIsCutByTheBattlesSightRuleForEachViewer()
    {
        var cut = await AfterTwoBeatsAsync((reader, battle) =>
        {
            StepKey key = reader.BattleSteps(battle)[^1];
            var named = new TimelineStep(key.Turn, battle.Value, key.Beat);
            MatchState frame = reader.FrameAt(key, maps.Map);
            var sights = new BattleSightIndex(maps.Map);
            sights.Note(frame);
            return (Frame: frame, Own: ReplaySteps.Build(reader, maps.Map, named, ReplayViewer.Of(new SeatId(1)), sights), All: ReplaySteps.Build(reader, maps.Map, named, ReplayViewer.EverySide, new BattleSightIndex(maps.Map)));
        });

        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(BattleViews.For(maps.Map, cut.Frame, new SeatId(1))!.View), System.Text.Json.JsonSerializer.Serialize(cut.Own.Battle!.View));
        Assert.Null(BattleViews.For(maps.Map, cut.Frame, new SeatId(3))!.View);
        Assert.NotNull(cut.All.Battle);
    }

    /// <summary>A beat that was not recorded is refused without a path in the message.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a made-up beat gives nothing.</para>
    /// <para>When to use: Run it after a change to the replay steps.</para>
    /// <para>Expected outcome: A <see cref="TimelineStepMissingException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABeatThatWasNotRecordedThrows()
    {
        TimelineStepMissingException refused = await AfterTwoBeatsAsync((reader, battle) =>
            Assert.Throws<TimelineStepMissingException>(() => ReplaySteps.Build(reader, maps.Map, new TimelineStep(1, battle.Value, 40), ReplayViewer.EverySide, new BattleSightIndex(maps.Map))));

        Assert.DoesNotContain("sqlite", refused.Message, StringComparison.OrdinalIgnoreCase);
    }
}
