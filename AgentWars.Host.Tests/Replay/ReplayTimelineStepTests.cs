using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Timelines;
using AgentWars.Host.Replay;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Replay;

/// <summary>Tests what one step of the timeline carries for each viewer.</summary>
/// <remarks>
/// <para>Purpose: Proves the map of a turn with a marker battle, the turn's single playback, the battle's last beat and that a hidden step fails as an unknown one does.</para>
/// <para>When to use: Run it after a change to the replay steps.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class ReplayTimelineStepTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A watcher's seat, which sees the battle until its unit is gone.</summary>
    private static readonly ReplayViewer Watcher = ReplayViewer.Of(new SeatId(3));

    /// <summary>Writes the history, fills its sight record and runs a read on the file.</summary>
    private async Task<T> ReadAsync<T>(bool watcherLosesSight, Func<MatchRecordReader, BattleSightIndex, string, T> read, bool leftAtOnce = false)
    {
        var history = new ReplayHistory(maps.Map);
        using var folder = new TemporaryFolder();
        string path = await history.WriteAsync(folder.Path, watcherLosesSight, leftAtOnce: leftAtOnce);
        var sights = new BattleSightIndex(maps.Map);
        await sights.FillAsync(new FileReadStore(path), history.Opening(), TestContext.Current.CancellationToken);
        using MatchRecordReader reader = MatchRecordReader.Open(path);
        return read(reader, sights, history.Fighting(history.Opening()).Battle!.Id.Value);
    }

    /// <summary>The turn's step shows the map from before a marker battle, and the next turn's lead-in the map after it.</summary>
    [Fact]
    public async Task ATurnWithAMarkerBattleShowsTheMapFromBeforeIt()
    {
        (ReplayStep first, ReplayStep second) = await ReadAsync(false, (reader, sights, _) => (
            ReplaySteps.Build(reader, maps.Map, new TimelineStep(1, null, 0), ReplayViewer.EverySide, sights),
            ReplaySteps.Build(reader, maps.Map, new TimelineStep(2, null, 0), ReplayViewer.EverySide, sights)));

        Assert.True(first.View.OtherUnits.Length > second.ViewBefore!.OtherUnits.Length);
        Assert.False(first.PlaysTurn);
        Assert.True(second.PlaysTurn);
        Assert.Single(second.Sights);
        Assert.Null(first.Battle);
    }

    /// <summary>The step after a battle carries its last beat, and the sight lines are with the turn that plays.</summary>
    [Fact]
    public async Task TheStepAfterABattleCarriesItsLastBeat()
    {
        (ReplayStep beat, ReplayStep next) = await ReadAsync(false, (reader, sights, battle) => (
            ReplaySteps.Build(reader, maps.Map, new TimelineStep(1, battle, 2), Watcher, sights),
            ReplaySteps.Build(reader, maps.Map, new TimelineStep(2, null, 0), Watcher, sights)));

        Assert.NotNull(beat.Battle!.ViewBefore);
        Assert.NotNull(beat.Battle.Playback);
        Assert.Null(beat.BattleEnd);
        Assert.NotNull(next.BattleEnd);
        Assert.Empty(next.Sights);
    }

    /// <summary>The last beat of an ended battle carries its own end, for a timeline that stops there, and an earlier beat or a left battle does not.</summary>
    /// <param name="beat">The beat that is read.</param>
    /// <param name="leftAtOnce">Whether a player left before the last beat was resolved.</param>
    /// <param name="hasEnd">Whether the beat carries the end.</param>
    [Theory]
    [InlineData(2, false, true)]
    [InlineData(1, false, false)]
    [InlineData(2, true, false)]
    public async Task OnlyTheLastBeatOfAnEndedBattleCarriesItsOwnEnd(int beat, bool leftAtOnce, bool hasEnd)
    {
        ReplayStep step = await ReadAsync(
            false,
            (reader, sights, battle) => ReplaySteps.Build(reader, maps.Map, new TimelineStep(1, battle, beat), Watcher, sights),
            leftAtOnce);

        Assert.Equal(hasEnd, step.OwnBattleEnd is not null);
        Assert.Null(step.BattleEnd);
    }

    /// <summary>A battle that a player left before its last beat was resolved has no last beat to play.</summary>
    [Fact]
    public async Task ABattleLeftAtOnceHasNoEndToPlay()
    {
        ReplayStep next = await ReadAsync(
            false,
            (reader, sights, _) => ReplaySteps.Build(reader, maps.Map, new TimelineStep(2, null, 0), ReplayViewer.EverySide, sights),
            leftAtOnce: true);

        Assert.Null(next.BattleEnd);
    }

    /// <summary>A seat that lost sight during a battle has only the beats that it saw, no last beat to play, and a hidden step fails as an unknown one does.</summary>
    [Fact]
    public async Task ASeatThatLosesSightSeesOnlyTheBeatsItSaw()
    {
        (ImmutableArray<TimelineStep> own, ImmutableArray<TimelineStep> party, ReplayStep next, Exception hidden, Exception unknown) = await ReadAsync(true, (reader, sights, battle) => (
            ReplayTimeline.For(reader.FrameMarks(), Watcher, sights),
            ReplayTimeline.For(reader.FrameMarks(), ReplayViewer.Of(new SeatId(1)), sights),
            ReplaySteps.Build(reader, maps.Map, new TimelineStep(2, null, 0), Watcher, sights),
            Record.Exception(() => ReplaySteps.Build(reader, maps.Map, new TimelineStep(1, battle, 2), Watcher, sights))!,
            Record.Exception(() => ReplaySteps.Build(reader, maps.Map, new TimelineStep(1, battle, 7), Watcher, sights))!));

        Assert.Equal([1], own.Where(step => step.IsBeat).Select(step => step.Beat));
        Assert.Equal([1, 2], party.Where(step => step.IsBeat).Select(step => step.Beat));
        Assert.Null(next.BattleEnd);
        Assert.IsType<TimelineStepMissingException>(hidden);
        Assert.IsType<TimelineStepMissingException>(unknown);
        Assert.Equal(unknown.Message, hidden.Message);
    }
}
