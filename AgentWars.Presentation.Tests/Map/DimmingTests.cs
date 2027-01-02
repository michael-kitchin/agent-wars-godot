using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests which hexes are drawn as explored and out of sight.</summary>
/// <remarks>
/// <para>Purpose: The dimming must follow the sightings of the view that is shown, and show no more and no less.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class DimmingTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public DimmingTests(MapFixture maps) => _maps = maps;

    /// <summary>The dimming is on with nothing saved, and its launch option word switches it off.</summary>
    [Fact]
    public void DimmingIsOnByDefaultAndCanBeSwitchedOff()
    {
        Assert.True(EffectSet.IsOn(LookEffect.Dimming, new HashSet<LookEffect>(), default));
        Assert.Equal([LookEffect.Dimming], MapLaunchOptions.Parse(["effects-off=dimming"]).EffectsOff);
    }

    /// <summary>With fog on, only an explored hex that is not visible is dimmed, for a seat and for an observer who picked it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyExploredHexesOutOfSightAreDimmed(bool observing)
    {
        (GameMap map, MatchView view, HexCell seen, HexCell remembered, HexCell unknown) = Sightings(fog: true);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1), observing);

        Assert.False(board.LookOf(seen, false).Dimmed);
        Assert.True(board.LookOf(remembered, false).Dimmed);
        Assert.False(board.LookOf(unknown, false).Dimmed);
        Assert.False(board.LookOf(unknown, false).Explored);
    }

    /// <summary>Without fog, and on a board of every side, nothing is dimmed.</summary>
    [Fact]
    public void NothingIsDimmedWithoutFogOrAViewer()
    {
        (GameMap map, MatchView fogged, _, _, _) = Sightings(fog: true);
        (_, MatchView clear, _, _, _) = Sightings(fog: false);

        Assert.DoesNotContain(map.Hexes.Keys, cell => MapBoard.Create(map, fogged, null, true).LookOf(cell, false).Dimmed);
        Assert.DoesNotContain(map.Hexes.Keys, cell => MapBoard.Create(map, clear, new SeatId(1)).LookOf(cell, false).Dimmed);
    }

    /// <summary>A Playback step of a seat dims from that step's own sightings, and a step of every side dims nothing.</summary>
    [Fact]
    public void APlaybackStepDimsByItsOwnSightings()
    {
        (GameMap map, MatchView view, HexCell seen, HexCell remembered, _) = Sightings(fog: true);
        var input = new ReplayFrameInput { Map = map, Step = new AgentWars.Core.Timelines.TimelineStep(1, null, 0), View = view, Viewer = new SeatId(1), Observing = false, Mercenaries = [] };

        ReplayFrame own = ReplayFrameBuilder.Build(input);
        ReplayFrame every = ReplayFrameBuilder.Build(input with { Viewer = null, Observing = true });

        Assert.True(own.Board.LookOf(remembered, false).Dimmed);
        Assert.False(own.Board.LookOf(seen, false).Dimmed);
        Assert.False(every.Board.LookOf(remembered, false).Dimmed);
    }

    /// <summary>A recording shows every side with no fog, also one that was played with fog on.</summary>
    [Fact]
    public void ARecordingPlayedWithFogDimsNothing()
    {
        GameMap map = _maps.Map("global");
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write("fog-on", folder.Path), CancellationToken.None);
        recording.CheckMap(map);
        RecordingTurn turn = recording.ReadTurn(1, map);

        ReplayFrame frame = ReplayFrameBuilder.Build(new ReplayFrameInput { Map = map, Step = new AgentWars.Core.Timelines.TimelineStep(turn.TurnNumber, null, 0), View = turn.View, Observing = true, Mercenaries = turn.Mercenaries });

        Assert.True(turn.View.Settings.FogOfWar);
        Assert.DoesNotContain(map.Hexes.Keys, cell => frame.Board.LookOf(cell, false).Dimmed);
    }

    /// <summary>A view of seat 1 with one hex in sight, one explored and out of sight and one unexplored.</summary>
    private (GameMap Map, MatchView View, HexCell Seen, HexCell Remembered, HexCell Unknown) Sightings(bool fog)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai), 1);
        HexCell[] cells = [.. map.Hexes.Keys.Take(3)];
        HexSighting[] sightings = [new(cells[0], true, 1), new(cells[1], false, 1)];
        return (map, view with { HexSightings = [.. sightings] }, cells[0], cells[1], cells[2]);
    }
}
