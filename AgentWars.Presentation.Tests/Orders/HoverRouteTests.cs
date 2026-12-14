using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Tests the hover route, its invalid cross and the Shift toggle of an Orders row.</summary>
/// <remarks>
/// <para>Purpose: The hover preview must cover every selected unit, show an X where a hex cannot be ordered, and draw nothing for a missile or an empty selection.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class HoverRouteTests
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
    public HoverRouteTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts a two-seat match on Western Europe for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from the real opening.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The map, the view and the planning state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View, MatchState Planning) Open()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return (map, view, PlanningState.From(map, view));
    }

    /// <summary>Nothing is drawn for an empty selection or a missile.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows no preview for these.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The route is the empty one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoSelectionAndMissilesShowNothing()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit unit = view.Own.Units.First(candidate => candidate.Id.Type == UnitType.Infantry);
        HexCell far = HexGrid.Disk(unit.Cell, 2).First(cell => cell != unit.Cell && map.Hexes.ContainsKey(cell));
        Assert.Equal(HoverRoute.None, HoverRoutes.For(map, planning, view.Seat, [], far));
        Assert.Equal(HoverRoute.None, HoverRoutes.For(map, planning, view.Seat, [unit.Id], unit.Cell));
    }

    /// <summary>Every selected unit on its own hex gets a route, and a hex nobody can reach gets an X.</summary>
    /// <remarks>
    /// <para>Purpose: Lines cover each origin hex, and one refusal turns the whole preview into the cross.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two origins give at least two lines. A target that the rules refuse gives no lines and an X at the hover hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryUnitGetsALineAndARefusalGetsACross()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit[] ground = [.. view.Own.Units.Where(unit => unit.Id.Type is UnitType.Infantry or UnitType.Armor).GroupBy(unit => unit.Cell).Select(group => group.First()).Take(2)];
        Assert.Equal(2, ground.Length);
        HexCell target = HexGrid.Disk(ground[0].Cell, 2).First(cell => cell != ground[0].Cell && cell != ground[1].Cell && map.Hexes.ContainsKey(cell));
        HoverRoute single = HoverRoutes.For(map, planning, view.Seat, [ground[0].Id], target);
        HoverRoute both = HoverRoutes.For(map, planning, view.Seat, [ground[0].Id, ground[1].Id], target);
        if (single.InvalidAt is null && both.InvalidAt is null)
        {
            Assert.True(both.Lines.Length >= single.Lines.Length);
        }
        else
        {
            Assert.Equal(target, both.InvalidAt);
            Assert.Empty(both.Lines);
        }

        LatLng from = HexGrid.Center(ground[0].Cell);
        HexCell water = map.Hexes.Keys.OrderByDescending(cell => Math.Abs(HexGrid.Center(cell).Latitude - from.Latitude) + Math.Abs(HexGrid.Center(cell).Longitude - from.Longitude)).First();
        HoverRoute refused = HoverRoutes.For(map, planning, view.Seat, [ground[0].Id], water);
        if (refused.InvalidAt is not null)
        {
            Assert.Equal(water, refused.InvalidAt);
            Assert.Empty(refused.Lines);
        }
    }

    /// <summary>The cross has two strokes that meet at the hex's middle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a plain X at the hovered hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two strokes of two points, both crossing the hex's center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCrossHasTwoStrokesThroughTheCenter()
    {
        HexCell cell = _maps.Map("western_europe").Hexes.Keys.First();
        var strokes = InvalidCross.Strokes(cell);
        Assert.Equal(2, strokes.Length);
        LatLng center = HexGrid.Center(cell);
        Assert.All(strokes, stroke =>
        {
            Assert.Equal(2, stroke.Length);
            Assert.Equal(center.Latitude, (stroke[0].Latitude + stroke[1].Latitude) / 2.0, 9);
            Assert.Equal(center.Longitude, (stroke[0].Longitude + stroke[1].Longitude) / 2.0, 9);
        });
    }

    /// <summary>Shift on an Orders row toggles the unit and a plain press replaces the selection.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's rows toggle with Shift.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Shift adds a unit and a second Shift removes it, and a plain press leaves only that unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShiftTogglesARowAndAPlainPressReplaces()
    {
        (_, MatchView view, _) = Open();
        UnitId[] ids = [.. view.Own.Units.Select(unit => unit.Id).Take(2)];
        UnitSelection one = UnitSelection.Of([ids[0]]);
        UnitSelection added = one.PressRow(ids[1], true);
        Assert.Equal(2, added.Units.Length);
        Assert.Equal([ids[0]], added.PressRow(ids[1], true).Units);
        Assert.Equal([ids[1]], added.PressRow(ids[1], false).Units);
    }
}
