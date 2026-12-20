using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests side names, fortification ticks and camera framing.</summary>
/// <remarks>
/// <para>Purpose: Ports of three small reference modules, each with the cases that the reference tests.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BoardHelpersTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public BoardHelpersTests(MapFixture maps) => _maps = maps;

    /// <summary>Names follow nickname, Human, home short name, then seat ID.</summary>
    /// <remarks>
    /// <para>Purpose: Every panel must name a seat the same way.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented order, and Neutral for the neutral owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideNamesFollowTheReferenceOrder()
    {
        GameMap map = _maps.Map("western_europe");
        HomeRegion home = map.Homes[0];
        SideCode code = new(SeatKind.Ai, 1);
        SeatSummary ai = new(new SeatId(1), SeatKind.Ai, code, home.Id, null, null, null);
        Assert.Equal(ShortSideName.Of(home.DisplayName), SideNames.Of(map, ai));
        Assert.Equal("Rex", SideNames.Of(map, ai with { Nickname = "  Rex " }));
        Assert.Equal("Human", SideNames.Of(map, ai with { Kind = SeatKind.Human }));
        Assert.Equal(ShortSideName.Of(home.DisplayName), SideNames.HomeOf(map, ai with { Kind = SeatKind.Human, Nickname = "Rex" }));
        Assert.Equal("seat1", SideNames.Of(map, ai with { HomeId = "missing" }));
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        Assert.Equal("Neutral", SideNames.Of(map, view, Owner.Neutral));
        Assert.Equal("Human", SideNames.Of(map, view, Owner.Of(new SeatId(1))));
    }

    /// <summary>The tick count follows the share of the intact city that is fortified.</summary>
    /// <remarks>
    /// <para>Purpose: One tick up to 25 percent, two to 50, three to 75 and four above.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0, 4, 0)]
    [InlineData(1, 4, 1)]
    [InlineData(2, 4, 2)]
    [InlineData(3, 4, 3)]
    [InlineData(4, 4, 4)]
    [InlineData(5, 4, 4)]
    [InlineData(1, 100, 1)]
    [InlineData(26, 100, 2)]
    [InlineData(76, 100, 4)]
    public void TicksFollowTheFortifiedShare(int fortified, int intact, int expected) =>
        Assert.Equal(expected, FortificationTicks.PerEdge(fortified, intact));

    /// <summary>A square has four edges and its ticks point inward.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the edge finder and the tick placement on a shape that is easy to reason about, with a repeated closing point and extra midpoints.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Four edges, and every tick starts on the boundary and ends nearer the middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TicksOfASquareRunInward()
    {
        PlanePoint[] ring =
        [
            new(0, 0), new(5, 0), new(10, 0), new(10, 10), new(5, 10), new(0, 10), new(0, 0),
        ];
        Assert.Equal(4, FortificationTicks.Edges(ring, 4).Length);
        var segments = FortificationTicks.Segments(ring, 4, 2, 1.0);
        Assert.Equal(8, segments.Length);
        PlanePoint middle = new(5, 5);
        foreach (TickSegment tick in segments)
        {
            double before = Math.Sqrt(Math.Pow(tick.From.X - middle.X, 2) + Math.Pow(tick.From.Y - middle.Y, 2));
            double after = Math.Sqrt(Math.Pow(tick.To.X - middle.X, 2) + Math.Pow(tick.To.Y - middle.Y, 2));
            Assert.True(after < before);
            Assert.Equal(1.0, Math.Sqrt(Math.Pow(tick.To.X - tick.From.X, 2) + Math.Pow(tick.To.Y - tick.From.Y, 2)), 6);
        }

        Assert.Empty(FortificationTicks.Segments(ring, 4, 0, 1.0));
        Assert.Empty(FortificationTicks.Edges([new PlanePoint(0, 0), new PlanePoint(1, 1)], 4));
    }

    /// <summary>A real hex gives six edges.</summary>
    /// <remarks>
    /// <para>Purpose: The ground layer feeds a projected hex ring, which must come out with six edges.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Six edges for a hexagon and five for a pentagon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARealHexHasSixEdges()
    {
        HexCell cell = _maps.Map("western_europe").Hexes.Keys.First();
        LatLng center = HexGrid.Center(cell);
        PlanePoint[] ring = [.. HexGrid.Boundary(cell).Select(point => new PlanePoint((WebMercator.AlignLongitude(point.Longitude, center.Longitude) - center.Longitude) * 100, (center.Latitude - point.Latitude) * 100))];
        Assert.Equal(6, FortificationTicks.Edges(ring, 6).Length);
    }

    /// <summary>Framing pads the narrow axis, clamps to the limit and refuses bad input.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of the reference's <c>unitFrameBox.test.ts</c>.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The padded box, the clamped box, and null for a bad panel or box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FramingPadsAndClamps()
    {
        var unit = new LatLngBox(10, 20, 12, 30);
        var limit = new LatLngBox(-60, -170, 60, 170);
        var steps = new HexSteps(1, 2);
        LatLngBox wide = MapFraming.UnitFrameBox(unit, steps, 100, 100, limit)!.Value;
        Assert.Equal(new LatLngBox(10, 17, 12, 33), wide);
        LatLngBox tall = MapFraming.UnitFrameBox(unit, steps, 1000, 10, limit)!.Value;
        Assert.Equal(new LatLngBox(8.5, 20, 13.5, 30), tall);
        Assert.Equal(new LatLngBox(10, 20, 12, 30), MapFraming.UnitFrameBox(unit, new HexSteps(0, 0), 100, 100, limit));
        Assert.Equal(new LatLngBox(10, 17, 12, 25), MapFraming.UnitFrameBox(unit, steps, 100, 100, new LatLngBox(-60, -170, 60, 25)));
        Assert.Null(MapFraming.UnitFrameBox(unit, steps, 0, 100, limit));
        Assert.Null(MapFraming.UnitFrameBox(unit with { South = double.NaN }, steps, 100, 100, limit));
        Assert.Null(MapFraming.UnitFrameBox(unit, steps, 100, 100, new LatLngBox(50, 50, 60, 60)));
    }

    /// <summary>A hex's steps and a set of hexes' box come from their centers.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the hex measures that framing needs.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Positive steps, and a box that holds every center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StepsAndBoxesComeFromCenters()
    {
        GameMap map = _maps.Map("western_europe");
        HexCell cell = map.Hexes.Keys.First();
        HexSteps steps = MapFraming.StepsOf(cell)!.Value;
        Assert.True(steps.Latitude > 0 && steps.Longitude > 0);
        LatLngBox box = MapFraming.BoxOf(map.Hexes.Keys.Take(20))!.Value;
        Assert.All(map.Hexes.Keys.Take(20), hex =>
        {
            LatLng center = HexGrid.Center(hex);
            Assert.InRange(center.Latitude, box.South, box.North);
        });
        Assert.Null(MapFraming.BoxOf([]));
    }

    /// <summary>A match opens toward the viewer's infantry and armor.</summary>
    /// <remarks>
    /// <para>Purpose: The opening camera goes one zoom closer toward ground units, else any unit, else nowhere.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Hexes of ground units, and none for every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpeningFocusIsTheGroundUnits()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        MapBoard board = MapBoard.Create(map, OpeningMatch.ViewOf(map, state, 1), new SeatId(1));
        var expected = state.Units.Where(unit => unit.Owner == Owner.Of(new SeatId(1)) && unit.Id.Type is AgentWars.Core.Units.UnitType.Infantry or AgentWars.Core.Units.UnitType.Armor).Select(unit => unit.Cell).Distinct().Order();
        Assert.Equal(expected, MapFraming.OpeningFocus(board));
        Assert.Empty(MapFraming.OpeningFocus(MapBoard.Create(map, AllSidesView.For(map, state), null)));
    }

    /// <summary>Automatic framing needs an observer, the checkbox, planning, no playback and a new turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>shouldApplyAutomaticUnitFrame</c>.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True only when every condition holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AutoFramingNeedsEveryCondition()
    {
        var gate = new AutoFrameGate(true, true, MatchPhase.Planning, false, 4, 3);
        Assert.True(MapFraming.ShouldAutoFrame(gate));
        Assert.False(MapFraming.ShouldAutoFrame(gate with { Observing = false }));
        Assert.False(MapFraming.ShouldAutoFrame(gate with { AutoAdvance = false }));
        Assert.False(MapFraming.ShouldAutoFrame(gate with { PlaybackRunning = true }));
        Assert.False(MapFraming.ShouldAutoFrame(gate with { FramedTurnNumber = 4 }));
        Assert.True(MapFraming.ShouldAutoFrame(gate with { FramedTurnNumber = null }));
    }
}
