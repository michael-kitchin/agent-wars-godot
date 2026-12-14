using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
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

    /// <summary>Gives the first units of two different hexes that can march on land.</summary>
    /// <remarks>
    /// <para>Purpose: The grouping of routes needs units that stand apart.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Two units on two hexes.</para>
    /// <para>Exceptions: Fails the test when the opening has fewer.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    private static (OwnUnit First, OwnUnit Second) TwoStacks(MatchView view)
    {
        OwnUnit[] ground = [.. view.Own.Units.Where(unit => unit.Id.Type is UnitType.Infantry or UnitType.Armor).GroupBy(unit => unit.Cell).Select(group => group.First()).Take(2)];
        Assert.Equal(2, ground.Length);
        return (ground[0], ground[1]);
    }

    /// <summary>Nothing is drawn for an empty selection, a missile or a unit's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows no preview for these.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The route is the empty one, also when a missile is selected with a unit that could march.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoSelectionMissilesAndTheOwnHexShowNothing()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit unit = view.Own.Units.First(candidate => candidate.Id.Type == UnitType.Infantry);
        var missile = unit.Id with { Type = UnitType.Missile };
        HexCell far = HexGrid.Disk(unit.Cell, 2).First(cell => cell != unit.Cell && map.Hexes.ContainsKey(cell));
        Assert.Equal(HoverRoute.None, HoverRoutes.For(map, planning, view.Seat, [], far));
        Assert.Equal(HoverRoute.None, HoverRoutes.For(map, planning, view.Seat, [missile], far));
        Assert.Equal(HoverRoute.None, HoverRoutes.For(map, planning, view.Seat, [unit.Id, missile], far));
        Assert.Equal(HoverRoute.None, HoverRoutes.For(map, planning, view.Seat, [unit.Id], unit.Cell));
    }

    /// <summary>Each hex with selected units gets its own route.</summary>
    /// <remarks>
    /// <para>Purpose: The preview shows every stack's way and not only the first unit's.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: For a hex that both stacks can march to, the lines start at both hexes and there is no X.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryStackGetsARoute()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        (OwnUnit first, OwnUnit second) = TwoStacks(view);
        HexCell target = map.Hexes.Keys
            .OrderBy(cell => cell.ToString(), StringComparer.Ordinal)
            .First(cell => cell != first.Cell && cell != second.Cell
                && new[] { first, second }.All(unit => HoverRoutes.For(map, planning, view.Seat, [unit.Id], cell).Lines.Length > 0));
        HoverRoute both = HoverRoutes.For(map, planning, view.Seat, [first.Id, second.Id], target);
        Assert.Null(both.InvalidAt);
        Assert.Contains(both.Lines, line => line.Hexes[0] == first.Cell);
        Assert.Contains(both.Lines, line => line.Hexes[0] == second.Cell);
    }

    /// <summary>A unit that already stands on the hovered hex does not turn the route of the others into an X.</summary>
    /// <remarks>
    /// <para>Purpose: A double-click there is accepted, so the preview must not say that it is refused.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The other stack's route alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitThatIsAlreadyThereDrawsNothingAndRefusesNothing()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        (OwnUnit first, OwnUnit second) = TwoStacks(view);
        HoverRoute alone = HoverRoutes.For(map, planning, view.Seat, [first.Id], second.Cell);
        Assert.NotEmpty(alone.Lines);
        HoverRoute both = HoverRoutes.For(map, planning, view.Seat, [first.Id, second.Id], second.Cell);
        Assert.Null(both.InvalidAt);
        Assert.Equal(alone.Lines.Length, both.Lines.Length);
        Assert.All(both.Lines, line => Assert.NotEqual(second.Cell, line.Hexes[0]));
    }

    /// <summary>A hex that one selected unit cannot be ordered to gets an X and no route.</summary>
    /// <remarks>
    /// <para>Purpose: One refusal refuses the whole order, so it turns the whole preview into the cross. Infantry can never march to open sea, and an air unit never moves together with a land unit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No lines and an X at the hovered hex, for one unit, for two and for a mixed selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusalGetsACrossAndNoRoute()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        (OwnUnit first, OwnUnit second) = TwoStacks(view);
        HexCell sea = map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Water).Select(hex => hex.Cell).OrderBy(cell => cell.ToString(), StringComparer.Ordinal).First(cell => HexGrid.Disk(cell, 1).All(near => map.Hexes.TryGetValue(near, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water));
        OwnUnit air = view.Own.Units.First(unit => unit.Id.Type == UnitType.Air);
        Assert.All(
            new HoverRoute[]
            {
                HoverRoutes.For(map, planning, view.Seat, [first.Id], sea),
                HoverRoutes.For(map, planning, view.Seat, [first.Id, second.Id], sea),
            },
            refused =>
            {
                Assert.Equal(sea, refused.InvalidAt);
                Assert.Empty(refused.Lines);
            });
        HoverRoute mixed = HoverRoutes.For(map, planning, view.Seat, [first.Id, air.Id], second.Cell);
        Assert.Equal(second.Cell, mixed.InvalidAt);
        Assert.Empty(mixed.Lines);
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
