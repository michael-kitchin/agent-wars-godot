using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Views;
using AgentWars.Host.Recording;
using AgentWars.Host.Replay;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Replay;

/// <summary>Tests the steps that a replay builds from the records of a played match.</summary>
/// <remarks>
/// <para>Purpose: Proves that a step is cut to its viewer, that a seat keeps its own fog and playback, and that a turn that was not recorded is refused.</para>
/// <para>When to use: Run it after a change to the recorder, the projection or the replay steps.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayStepsTests(ReplayStepsTests.PlayedFile played, MapFixture maps) : IClassFixture<ReplayStepsTests.PlayedFile>, IClassFixture<MapFixture>
{
    /// <summary>Plays a short match of two scripted seats with fog of war once for every test of the class.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a file with frames and events, so none of them has to play.</para>
    /// <para>When to use: As the class fixture.</para>
    /// <para>Expected outcome: A closed file with the frames of turns 1 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public sealed class PlayedFile : IAsyncLifetime
    {
        /// <summary>Holds the folder of the match.</summary>
        private readonly TemporaryFolder _folder = new();

        /// <summary>Gets the path of the match file.</summary>
        public string Path { get; private set; } = string.Empty;

        /// <summary>Plays the match.</summary>
        public async ValueTask InitializeAsync()
        {
            var options = new RunnerOptions
            {
                Mode = RunnerMode.Local,
                Seats = [SeatKind.Ai, SeatKind.Ai],
                Turns = 3,
                Seed = 1,
                MapId = "western_europe",
                MatchesFolder = _folder.Path,
                LogLevel = LogLevel.Info,
                Ai = ModelOptions.Scripted,
            };
            await MatchRunner.RunAsync(options, CancellationToken.None);
            Path = Directory.GetFiles(_folder.Path, "*.sqlite").Single();
        }

        /// <summary>Deletes the folder.</summary>
        public ValueTask DisposeAsync()
        {
            _folder.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>The map of the match.</summary>
    private readonly AgentWars.Core.Maps.GameMap _map = maps.Map;

    /// <summary>A seat's step shows less than the step of every side, and its playback is its own record.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the fog of a seat's replay and that every side's step shows all.</para>
    /// <para>When to use: Run it after a change to the projection.</para>
    /// <para>Expected outcome: The seat sees fewer units than every side on some turn, and its playback equals the stored one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatStepKeepsItsFogAndItsOwnPlayback()
    {
        using MatchRecordReader reader = MatchRecordReader.Open(played.Path);
        var seat = new SeatId(1);

        ReplayStep own = ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(3, null, 0), ReplayViewer.Of(seat), new BattleSightIndex(_map));
        ReplayStep all = ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(3, null, 0), ReplayViewer.EverySide, new BattleSightIndex(_map));
        ReplayStep ended = ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(3, null, 0), ReplayViewer.Of(seat), new BattleSightIndex(_map), true);

        var theirs = own.View.OtherUnits.Select(unit => unit.Id).Where(id => id.Type != AgentWars.Core.Units.UnitType.Missile).ToHashSet();
        Assert.All(own.Births.Where(birth => theirs.Contains(birth.Unit)), birth => Assert.Null(birth.Service));
        Assert.All(ended.Births.Where(birth => theirs.Contains(birth.Unit)), birth => Assert.NotNull(birth.Service));

        int ownCount = own.View.Own.Units.Length + own.View.OtherUnits.Length;
        int allCount = all.View.OtherUnits.Length;
        Assert.True(ownCount < allCount, $"The seat sees {ownCount} units and every side {allCount}.");
        RecordRow row = reader.EventsOf(new StepKey(2, null, 0)).Single(record => record.Type == RecordTypes.SeatPlayback && record.Seat == seat);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(reader.Payload<SeatPlaybackFacts>(row).Playback), System.Text.Json.JsonSerializer.Serialize(own.Playback));
        Assert.Empty(own.Sights);
    }

    /// <summary>A step of every side carries every seat's report of the turn, and a seat's step carries none.</summary>
    /// <remarks>
    /// <para>Purpose: Proves where an observer's update comes from, and that no seat reads another's report.</para>
    /// <para>When to use: Run it after a change to the replay steps.</para>
    /// <para>Expected outcome: Two reports for every side on turn 2, none for a seat and none on the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAnEverySideStepCarriesEveryReport()
    {
        using MatchRecordReader reader = MatchRecordReader.Open(played.Path);

        ReplayStep all = ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(2, null, 0), ReplayViewer.EverySide, new BattleSightIndex(_map));

        Assert.Equal([new SeatId(1), new SeatId(2)], all.Reports.Select(report => report.Seat));
        Assert.Empty(ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(2, null, 0), ReplayViewer.Of(new SeatId(1)), new BattleSightIndex(_map)).Reports);
        Assert.Empty(ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(1, null, 0), ReplayViewer.EverySide, new BattleSightIndex(_map)).Reports);
    }

    /// <summary>The first turn has no view before it, and a later turn has one.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the view before.</para>
    /// <para>When to use: Run it after a change to the step.</para>
    /// <para>Expected outcome: Null on turn 1, a view on turn 2, and a playback for turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstTurnHasNoViewBefore()
    {
        using MatchRecordReader reader = MatchRecordReader.Open(played.Path);

        ReplayStep first = ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(1, null, 0), ReplayViewer.EverySide, new BattleSightIndex(_map));
        ReplayStep second = ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(2, null, 0), ReplayViewer.EverySide, new BattleSightIndex(_map));

        Assert.Null(first.ViewBefore);
        Assert.Null(first.Playback);
        Assert.NotNull(second.ViewBefore);
        Assert.NotNull(second.Playback);
        Assert.Equal(2, second.Turn);
    }

    /// <summary>A turn that is not recorded is refused without a path in the message.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a bad turn is refused as a step that is not there.</para>
    /// <para>When to use: Run it after a change to the step.</para>
    /// <para>Expected outcome: A <see cref="TimelineStepMissingException"/> that does not hold the file's path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnThatWasNotRecordedThrows()
    {
        using MatchRecordReader reader = MatchRecordReader.Open(played.Path);

        TimelineStepMissingException refused = Assert.Throws<TimelineStepMissingException>(() => ReplaySteps.Build(reader, _map, new AgentWars.Core.Timelines.TimelineStep(99, null, 0), ReplayViewer.EverySide, new BattleSightIndex(_map)));

        Assert.DoesNotContain(played.Path, refused.Message, StringComparison.Ordinal);
    }
}
