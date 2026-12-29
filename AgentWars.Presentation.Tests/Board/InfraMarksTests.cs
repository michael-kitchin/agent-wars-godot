using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the airport, seaport and city marks.</summary>
/// <remarks>
/// <para>Purpose: The marks follow the reference: glyphs only on explored hexes, no counts, and the close view on cells.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class InfraMarksTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public InfraMarksTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a board of seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: A real opening board, with or without fog, with optional damage.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="fog">Whether fog is on.</param>
    /// <param name="damage">The damage rows.</param>
    private static MapBoard BoardOf(GameMap map, bool fog, params HexDamage[] damage)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Damage = [.. damage] }, new SeatId(1));
    }

    /// <summary>Every hex with an airport or a seaport gets its glyphs when nothing is hidden, and nothing else does.</summary>
    /// <remarks>
    /// <para>Purpose: No counts and no city mark in the normal view.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The set equals the hexes with printed airports or seaports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNormalViewHasGlyphsForAirportsAndSeaportsOnly()
    {
        GameMap map = _maps.Map("western_europe");
        ImmutableArray<StrategicInfra> glyphs = InfraMarks.Strategic(BoardOf(map, false));

        Assert.Equal(map.Hexes.Values.Count(hex => hex.Infrastructure.Airports > 0 || hex.Infrastructure.Seaports > 0), glyphs.Length);
        Assert.All(glyphs, glyph => Assert.Equal(map.Hexes[glyph.Cell].Infrastructure.Airports > 0, glyph.Airport));
        Assert.Contains(glyphs, glyph => glyph.Airport && glyph.Seaport);
    }

    /// <summary>A hex that the seat has not explored gets no glyph.</summary>
    /// <remarks>
    /// <para>Purpose: Glyphs would give away what fog hides.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Fewer glyphs with fog on, and none outside the explored hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnexploredHexesGetNoGlyph()
    {
        GameMap map = _maps.Map("western_europe");
        MapBoard foggy = BoardOf(map, true);

        ImmutableArray<StrategicInfra> glyphs = InfraMarks.Strategic(foggy);

        Assert.All(glyphs, glyph => Assert.True(foggy.IsExplored(glyph.Cell)));
        Assert.True(glyphs.Length < InfraMarks.Strategic(BoardOf(map, false)).Length);
    }

    /// <summary>The close view puts glyphs on their cells, a disk on other city cells, and rubble on lost ones.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's close view.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Airport cells carry airplanes, and one lost airport makes one rubble mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCloseViewMarksCellsAndShowsRubbleForWhatWasLost()
    {
        GameMap map = _maps.Map("western_europe");
        StrategicHex airportHex = map.Hexes.Values.First(hex => hex.Infrastructure.Airports > 0);
        HexInfrastructure after = airportHex.Infrastructure with { Airports = airportHex.Infrastructure.Airports - 1 };

        ImmutableArray<InfraMark> whole = InfraMarks.Close(BoardOf(map, false));
        ImmutableArray<InfraMark> hit = InfraMarks.Close(BoardOf(map, false, new HexDamage(airportHex.Cell, after)));

        Assert.Contains(whole, mark => mark.Kind == InfraKind.Airport && map.TacticalCells[mark.Cell].IsAirport);
        Assert.DoesNotContain(whole, mark => mark.Kind == InfraKind.Rubble);
        Assert.Equal(1, hit.Count(mark => mark.Kind == InfraKind.Rubble && mark.Hex == airportHex.Cell));
        Assert.DoesNotContain(whole, mark => mark.Kind == InfraKind.City && (map.TacticalCells[mark.Cell].IsAirport || map.TacticalCells[mark.Cell].IsSeaport));
    }

    /// <summary>The name alone decides where a yellow disk goes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a disk on every named cell that has neither an airport nor a seaport. A named cell that is not urban gets one, also in a hex without any infrastructure, and an urban cell with no name gets none.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The disks are exactly the named cells of explored hexes that carry no airport or seaport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNameAloneDecidesTheYellowDisk()
    {
        GameMap map = _maps.Map("western_europe");
        MapBoard board = BoardOf(map, false);

        HashSet<HexCell> disks = [.. InfraMarks.Close(board).Where(mark => mark.Kind == InfraKind.City).Select(mark => mark.Cell)];
        HashSet<HexCell> expected = [.. map.CityNames.Keys.Where(cell => map.TacticalCells.ContainsKey(cell) && !map.TacticalCells[cell].IsAirport && !map.TacticalCells[cell].IsSeaport && map.Hexes.ContainsKey(HexGrid.Parent(cell, map.Profile.Resolutions.Strategic)) && board.IsExplored(HexGrid.Parent(cell, map.Profile.Resolutions.Strategic)))];

        Assert.Equal(expected, disks);
        Assert.Contains(disks, cell => !map.TacticalCells[cell].IsUrban);
        Assert.Contains(disks, cell => map.Hexes[HexGrid.Parent(cell, map.Profile.Resolutions.Strategic)].Infrastructure is { Airports: 0, Seaports: 0, UrbanCells: 0 });
    }

    /// <summary>A lost city shows rubble and no disk, and unexplored ground shows neither.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble keeps its rule of counting the lost urban cells in cell order, and fog hides disks.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One lost city makes one rubble mark, on a cell that has no disk, and a foggy board has fewer disks, all in explored hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostCityShowsRubbleAndFogHidesDisks()
    {
        GameMap map = _maps.Map("western_europe");
        StrategicHex cityHex = map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0);
        HexInfrastructure after = cityHex.Infrastructure with { UrbanCells = cityHex.Infrastructure.UrbanCells - 1 };

        ImmutableArray<InfraMark> hit = InfraMarks.Close(BoardOf(map, false, new HexDamage(cityHex.Cell, after)));
        MapBoard foggy = BoardOf(map, true);
        ImmutableArray<InfraMark> hidden = InfraMarks.Close(foggy);

        InfraMark rubble = Assert.Single(hit, mark => mark.Kind == InfraKind.Rubble && mark.Hex == cityHex.Cell);
        Assert.DoesNotContain(hit, mark => mark.Cell == rubble.Cell && mark.Kind == InfraKind.City);
        Assert.All(hidden, mark => Assert.True(foggy.IsExplored(mark.Hex)));
        Assert.True(hidden.Count(mark => mark.Kind == InfraKind.City) < InfraMarks.Close(BoardOf(map, false)).Count(mark => mark.Kind == InfraKind.City));
    }

    /// <summary>The glyph layout has the reference's offsets, with glyphs a quarter smaller than the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: A lone airplane is 16.5 percent of the span (the reference's 22, a quarter smaller at the owner's request) times the square root of 1.2, lifted 14 percent of the span. A pair sits a tenth of the span apart.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The offsets of <c>terrainInfrastructureOverlay.ts</c>, and its sizes times 0.75.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GlyphsHaveTheReferenceSizes()
    {
        GlyphPlace solo = InfraGlyphs.Layout(100.0, true, false, false)[0];
        ImmutableArray<GlyphPlace> pair = InfraGlyphs.Layout(100.0, true, true, false);
        GlyphPlace close = InfraGlyphs.Layout(100.0, false, true, true)[0];

        Assert.Equal(16.5 * Math.Sqrt(1.2), solo.Size, 6);
        Assert.Equal(14.0, solo.Up, 6);
        Assert.Equal(-10.0, pair[0].Right, 6);
        Assert.Equal(24.0, pair[0].Up, 6);
        Assert.Equal(16.5, pair[0].Size, 6);
        Assert.Equal(10.0, pair[1].Right, 6);
        Assert.Equal(4.0, pair[1].Up, 6);
        Assert.Equal(16.5 * 1.03 * 1.2, close.Size, 6);
        Assert.Equal(0.0, close.Up);
    }

    /// <summary>The close view has hysteresis and a lower threshold on a map that cannot zoom in that far.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 80 and 70 percent are kept where they can be reached.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A regional map switches near 90 percent of its largest fill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCloseViewSwitchesWithHysteresis()
    {
        var global = new CloseViewGate();
        var regional = new CloseViewGate();

        Assert.False(global.Update(0.79, 1.78));
        Assert.True(global.Update(0.8, 1.78));
        Assert.True(global.Update(0.71, 1.78));
        Assert.False(global.Update(0.7, 1.78));
        Assert.False(regional.Update(0.38, 0.43));
        Assert.True(regional.Update(0.39, 0.43));
        Assert.True(regional.Update(0.35, 0.43));
        Assert.False(regional.Update(0.33, 0.43));
    }

    /// <summary>The world map's wet cells are wet urban cells and never ports.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble never lies on water, and a lost port keeps its mark, on a map that has lakes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At least one cell, every one wet, urban and no airport or seaport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWetCellsAreWetUrbanCellsAndNeverPorts()
    {
        GameMap map = _maps.Map("libya_egypt_sudan");
        MapSurface surface = _maps.MillerSurface("libya_egypt_sudan");

        IReadOnlySet<HexCell> wet = InfraMarks.WetCells(map, surface);

        Assert.NotEmpty(wet);
        Assert.All(wet, cell =>
        {
            TacticalCell tactical = map.TacticalCells[cell];
            Assert.True(tactical.IsUrban && !tactical.IsAirport && !tactical.IsSeaport);
            Assert.True(InfraMarks.IsWet(surface, cell, tactical.Terrain));
        });
    }

    /// <summary>Makes a rubble, a second rubble, a city and an airport mark.</summary>
    /// <param name="cells">Receives the four cells.</param>
    private static ImmutableArray<InfraMark> FourMarks(out HexCell[] cells)
    {
        HexCell hex = HexCell.Parse("831f9dfffffffff");
        HexCell[] found = [.. HexGrid.Disk(hex, 1).Take(4)];
        cells = found;
        return
        [
            new(hex, found[0], InfraKind.Rubble),
            new(hex, found[1], InfraKind.Rubble),
            new(hex, found[2], InfraKind.City),
            new(hex, found[3], InfraKind.Airport),
        ];
    }

    /// <summary>A rubble disk under a piece is left out only while the pieces show.</summary>
    /// <remarks>
    /// <para>Purpose: A cell with 3D rubble needs no disk, while a cell that has none, a city and a port keep theirs.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The disk of the piece cell is gone only with the switch on, and the others stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheDisksUnderAShownPieceAreLeftOut()
    {
        ImmutableArray<InfraMark> marks = FourMarks(out HexCell[] cells);
        var pieces = new HashSet<HexCell> { cells[0], cells[2] };

        Assert.Equal([marks[1], marks[2], marks[3]], InfraMarks.Drawn(marks, pieces, true, new HashSet<HexCell>()));
        Assert.Equal(marks, InfraMarks.Drawn(marks, pieces, false, new HashSet<HexCell>()));
    }

    /// <summary>A rubble disk on a water cell is left out whatever the switch says, and other marks stay.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble never lies on water, and a city or a port keeps its mark. A lost port's rubble mark stays because no wet set holds a port.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the wet rubble mark is gone, with either switch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piecesShow">Whether the pieces show.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARubbleDiskOnWaterIsLeftOut(bool piecesShow)
    {
        ImmutableArray<InfraMark> marks = FourMarks(out HexCell[] cells);
        var wet = new HashSet<HexCell> { cells[0], cells[2], cells[3] };

        Assert.Equal([marks[1], marks[2], marks[3]], InfraMarks.Drawn(marks, new HashSet<HexCell>(), piecesShow, wet));
    }

    /// <summary>A rubble disk lies on the ground, so a tilted camera sees it on its own cell and not over water behind it, and a slope does not bury it.</summary>
    [Fact]
    public void TheRubbleDiskLiesOnTheGround()
    {
        var center = new WorldPoint(10.0, 20.0);

        Assert.Equal(3.0 + InfraMarks.RubbleDiskLift, InfraMarks.RubbleDiskHeight((_, _) => 3.0, center, 0.1), 9);
        Assert.InRange(InfraMarks.RubbleDiskLift, 0.0, 0.05);
        // The ground rises northward, and the disk clears its highest edge.
        Assert.Equal(20.1 + InfraMarks.RubbleDiskLift, InfraMarks.RubbleDiskHeight((_, z) => z, center, 0.1), 9);
    }
}
