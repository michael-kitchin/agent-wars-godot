using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests what the map draws for a view.</summary>
/// <remarks>
/// <para>Purpose: The board decides piles, marks, fog and last-seen markers, so a wrong rule shows on every screen.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MapBoardTests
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
    public MapBoardTests(MapFixture maps) => _maps = maps;

    /// <summary>Builds a unit in a view.</summary>
    /// <remarks>
    /// <para>Purpose: The tests place units by hand to check the order of a pile.</para>
    /// <para>When to use: By the pile tests.</para>
    /// <para>Expected outcome: A seen unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="type">The type.</param>
    /// <param name="ordinal">The number among its type.</param>
    /// <param name="cell">The hex.</param>
    private static SeenUnit Seen(Owner owner, UnitType type, int ordinal, HexCell cell) =>
        new(new UnitId(new SideCode(SeatKind.Ai, owner.Seat?.Number ?? 1), type, ordinal), owner, cell, ordinal) { OriginCode = "DE" };

    /// <summary>A pile is ordered by owner, type and number, with the viewer first.</summary>
    /// <remarks>
    /// <para>Purpose: The first unit of a pile is on top, and the callout lists the same order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Viewer, then seat 2, then Neutral; naval before air before armor before infantry before missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APileIsOrderedByOwnerTypeAndNumber()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), 3);
        HexCell cell = map.Hexes.Keys.First();
        Owner mine = Owner.Of(new SeatId(3));
        Owner other = Owner.Of(new SeatId(2));
        ImmutableArray<SeenUnit> seen =
        [
            Seen(Owner.Neutral, UnitType.Naval, 1, cell),
            Seen(other, UnitType.Infantry, 2, cell),
            Seen(other, UnitType.Infantry, 1, cell),
            Seen(mine, UnitType.Missile, 1, cell),
            Seen(mine, UnitType.Air, 1, cell),
        ];
        MapBoard board = MapBoard.Create(map, view with { OtherUnits = seen, Own = view.Own with { Units = [] } }, new SeatId(3));
        UnitPile pile = Assert.IsType<UnitPile>(board.PileAt(cell));
        Assert.Equal(
            [(3, UnitType.Air, 1), (3, UnitType.Missile, 1), (2, UnitType.Infantry, 1), (2, UnitType.Infantry, 2), (0, UnitType.Naval, 1)],
            pile.Units.Select(unit => (unit.Owner.Seat?.Number ?? 0, unit.Type, unit.DisplayOrder)));
        Assert.True(pile.IsMixed);
        Assert.Equal(5, pile.Count);
        Assert.Equal(UnitType.Air, pile.TopType);
    }

    /// <summary>A unit aboard a carrier has no coin but counts in the pile.</summary>
    /// <remarks>
    /// <para>Purpose: The badge counts every unit the viewer sees, and the top is a unit with a coin.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The count includes the passenger and the top is the carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAboardUnitIsListedButNotOnTop()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        OwnUnit first = view.Own.Units[0];
        var passenger = new OwnUnit(new UnitId(first.Id.Side, UnitType.Infantry, 99), first.Cell, 0, 0, false, first.Id);
        MapBoard board = MapBoard.Create(map, view with { Own = view.Own with { Units = [passenger, .. view.Own.Units] } }, new SeatId(1));
        UnitPile pile = Assert.IsType<UnitPile>(board.PileAt(first.Cell));
        Assert.Contains(pile.Units, unit => unit.Carrier == first.Id);
        Assert.Null(pile.Top.Carrier);
        Assert.True(pile.Count >= 2);
    }

    /// <summary>The opening view of a seat draws the seat's own units and explores around them.</summary>
    /// <remarks>
    /// <para>Purpose: With fog on, the viewer's own hexes are clear and far hexes are unexplored and have the neutral ground.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every own unit is in a pile, its hex is explored, and some hex is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FogHidesWhatTheSeatCannotSee()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), 1);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1));
        Assert.All(view.Own.Units, unit => Assert.NotNull(board.PileAt(unit.Cell)));
        Assert.All(view.Own.Units, unit => Assert.True(board.IsExplored(unit.Cell)));
        Assert.Contains(map.Hexes.Keys, cell => !board.IsExplored(cell));
        Assert.All(map.Hexes.Keys.Where(board.IsExplored), cell => Assert.Equal(TerrainPalette.ColorOf(map.Hexes[cell].Terrain), board.LookOf(cell, false).Ground));
        Assert.All(map.Hexes.Keys.Where(cell => !board.IsExplored(cell)), cell => Assert.Equal(TerrainPalette.Unexplored, board.LookOf(cell, false).Ground));
        Assert.All(board.Piles.SelectMany(pile => pile.Units).Where(unit => unit.Owner == Owner.Of(new SeatId(1))), unit => Assert.NotNull(unit.OriginCode));
    }

    /// <summary>Every side shows no fog and needs no seat.</summary>
    /// <remarks>
    /// <para>Purpose: An observer of every side must see every unit and never read the view's seat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All units are in piles, every hex is explored, and nothing is last seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySideShowsEveryUnitWithoutFog()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MapBoard board = MapBoard.Create(map, AllSidesView.For(map, state), null);
        Assert.Equal(state.Units.Length, board.Piles.Sum(pile => pile.Count));
        Assert.All(map.Hexes.Keys, cell => Assert.True(board.IsExplored(cell)));
        Assert.Empty(board.LastSeen);
        Assert.Null(board.Viewer);
    }

    /// <summary>Two boards of the same view look alike, and any visible change is told.</summary>
    /// <remarks>
    /// <para>Purpose: A replay does not draw a board that looks like the one on the map, so a missed change would stay off the map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal for a second board of the view. Different after a unit moves or is named a mercenary, a hex changes hands, damage, a fortification or the date.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BoardsLookAlikeOnlyWithoutAVisibleChange()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = AllSidesView.For(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai));
        MapBoard board = MapBoard.Create(map, view, null);
        SeenUnit unit = view.OtherUnits[0];
        HexCell elsewhere = map.Hexes.Keys.First(cell => cell != unit.Cell);
        StrategicHex city = map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0);
        MatchView[] changed =
        [
            view with { OtherUnits = [unit with { Cell = elsewhere }, .. view.OtherUnits.Skip(1)] },
            view with { OtherUnits = [.. view.OtherUnits.Skip(1)] },
            view with { Controllers = [view.Controllers[0] with { Owner = Owner.Neutral }, .. view.Controllers.Skip(1)] },
            view with { Controllers = [.. view.Controllers.Skip(1)] },
            view with { Damage = [new HexDamage(city.Cell, default)] },
            view with { Fortifications = [new HexFortification(city.Cell, 2)] },
            view with { TurnNumber = view.TurnNumber + 1 },
        ];
        Assert.True(board.LooksLike(MapBoard.Create(map, view, null)));
        Assert.All(changed, other => Assert.False(board.LooksLike(MapBoard.Create(map, other, null))));
        Assert.False(board.LooksLike(MapBoard.Create(map, view, null, mercenaries: new HashSet<UnitId> { unit.Id })));
    }

    /// <summary>A viewer that is not the view's seat is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Reading another seat's private data as one's own would be a leak.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMismatchedViewerIsRefused()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        Assert.Throws<ArgumentException>(() => MapBoard.Create(map, view, new SeatId(2)));
    }

    /// <summary>Human seats are unmirrored, and AI seats and Neutral are mirrored.</summary>
    /// <remarks>
    /// <para>Purpose: The symbols' facing depends on the owner's kind and not on who looks.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: False for the human seat, true for the AI seat and for Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyHumanSeatsAreUnmirrored()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1));
        Assert.False(board.IsMirrored(Owner.Of(new SeatId(1))));
        Assert.True(board.IsMirrored(Owner.Of(new SeatId(2))));
        Assert.True(board.IsMirrored(Owner.Neutral));
    }

    /// <summary>A last-seen marker fades with its age and goes after two turns.</summary>
    /// <remarks>
    /// <para>Purpose: 50 percent for one turn, 30 percent for two, nothing after that.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The opacity of each age.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALastSeenMarkerFadesWithAge()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai), 1);
        HexCell far = map.Hexes.Keys.First(cell => !view.HexSightings.Any(sighting => sighting.Cell == cell && sighting.IsVisible));
        var enemy = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Armor, 7);
        var intel = new UnitIntel(enemy, Owner.Of(new SeatId(2)), far, false, 1, 9);
        MatchView stale = view with { OtherUnits = [], UnitSightings = [intel] };
        Assert.Equal(0.5, Assert.Single(MapBoard.Create(map, stale with { TurnNumber = 2 }, new SeatId(1)).LastSeen).Opacity);
        Assert.Equal(0.3, Assert.Single(MapBoard.Create(map, stale with { TurnNumber = 3 }, new SeatId(1)).LastSeen).Opacity);
        Assert.Empty(MapBoard.Create(map, stale with { TurnNumber = 4 }, new SeatId(1)).LastSeen);
    }

    /// <summary>A sighting that is not current becomes a last-seen marker until its hex is seen.</summary>
    /// <remarks>
    /// <para>Purpose: A seen enemy stays on the map as a muted marker.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A marker at the hex, and none once the hex is visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASightingBecomesALastSeenMarkerUntilTheHexIsSeenAgain()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai), 1);
        HexCell far = map.Hexes.Keys.First(cell => !view.HexSightings.Any(sighting => sighting.Cell == cell && sighting.IsVisible));
        var enemy = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Armor, 7);
        var intel = new UnitIntel(enemy, Owner.Of(new SeatId(2)), far, false, 1, 5);
        MatchView stale = view with { OtherUnits = [], UnitSightings = [intel] };
        Assert.Equal(far, Assert.Single(MapBoard.Create(map, stale, new SeatId(1)).LastSeen).Cell);
        MatchView seen = stale with { HexSightings = [.. stale.HexSightings, new HexSighting(far, true, 2)] };
        Assert.Empty(MapBoard.Create(map, seen, new SeatId(1)).LastSeen);
    }

    /// <summary>A controlled hex has a border in its seat's color.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain's colors come straight from these looks.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A controlled hex has a border in the seat color, an uncontrolled one outside every home has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LooksGiveControlledHexesABorder()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1));
        HexControl held = view.Controllers.First(control => control.Owner.Seat == new SeatId(2));
        CellLook look = board.LookOf(held.Cell, true);
        Assert.Equal(SeatPalettes.Of(new SeatId(2)).Map, look.Side);
        Assert.True(look.HasBorder);
        Assert.True(look.Selected);
        HexCell free = map.Hexes.Keys.First(cell => view.Controllers.All(control => control.Cell != cell) && map.Homes.All(home => !home.Hexes.Contains(cell)));
        Assert.False(board.LookOf(free, false).HasBorder);
    }

    /// <summary>Marks list printed counts, damage and fortification levels.</summary>
    /// <remarks>
    /// <para>Purpose: The mark layer reads these for cities, airports, seaports and rubble.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Damage lowers the current count and sets rubble. Fortification counts give a level in the color of the hex's holder, or gray when it is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MarksCarryDamageAndFortification()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        StrategicHex city = map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 1);
        HexInfrastructure hit = city.Infrastructure with { UrbanCells = 0 };
        MatchView changed = view with { Damage = [new HexDamage(city.Cell, hit)], Fortifications = [new HexFortification(city.Cell, 1)] };
        MapBoard board = MapBoard.Create(map, changed, new SeatId(1));
        HexMarks marks = Assert.Single(board.Marks, mark => mark.Cell == city.Cell);
        Assert.True(marks.HasRubble);
        Assert.Equal(0, marks.Now.UrbanCells);
        Assert.Equal(city.Infrastructure, marks.Start);
        Assert.Equal(FortificationOutline.Level(1, city.Infrastructure.UrbanCells), marks.FortificationLevel);
        Assert.DoesNotContain(MapBoard.Create(map, view, new SeatId(1)).Marks, mark => mark.HasRubble);

        RgbColor TicksHeldBy(params HexControl[] held) =>
            Assert.Single(MapBoard.Create(map, changed with { Controllers = [.. held] }, new SeatId(1)).Marks, mark => mark.Cell == city.Cell).WallColor;
        Assert.Equal(SeatPalettes.Of(new SeatId(2)).Map, TicksHeldBy(new HexControl(city.Cell, Owner.Of(new SeatId(2)))));
        Assert.Equal(SeatPalettes.Neutral.Map, TicksHeldBy(new HexControl(city.Cell, Owner.Neutral)));
        Assert.Equal(RgbColor.FromHex("B0B0B0"), TicksHeldBy());
    }

    /// <summary>A global match with six seats gives each seat its own color and a correct board.</summary>
    /// <remarks>
    /// <para>Purpose: The six seat colors must reach the looks, and every seat's own units must be drawn from its view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Six different border colors, and each seat's piles hold its own units on top of the units of its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASixSeatGlobalMatchGivesEachSeatItsColor()
    {
        GameMap map = _maps.Map("global");
        MatchState state = OpeningMatch.Start(map, true, [SeatKind.Human, .. Enumerable.Repeat(SeatKind.Ai, 5)]);
        HashSet<RgbColor> colors = [];
        foreach (int number in Enumerable.Range(1, 6))
        {
            MatchView view = OpeningMatch.ViewOf(map, state, number);
            MapBoard board = MapBoard.Create(map, view, new SeatId(number));
            Assert.Equal(view.Own.Units.Length, board.Piles.SelectMany(pile => pile.Units).Count(unit => unit.Owner == Owner.Of(new SeatId(number))));
            HexCell home = view.Own.Units[0].Cell;
            colors.Add(SeatPalettes.Of(new SeatId(number)).Map);
            CellLook look = board.LookOf(map.Homes.First(region => region.Id == view.Seats.First(seat => seat.Id == view.Seat).HomeId).Hexes[0], false);
            Assert.Equal(SeatPalettes.Of(new SeatId(number)).Map, look.Side);
            Assert.NotNull(board.PileAt(home));
        }

        Assert.Equal(6, colors.Count);
    }
}
