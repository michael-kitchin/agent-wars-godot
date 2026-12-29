using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests what lies on the cells of a battle.</summary>
/// <remarks>
/// <para>Purpose: Proves the rules of the type.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleGroundTests
{
    /// <summary>Gives the battle with its first cells changed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each test set the features of the first cells.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A view whose first cells are the given ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells to put first.</param>
    private static BattleView With(params BattleCellView[] cells) =>
        BattleSamples.View(1) with { Cells = [.. cells, .. BattleSamples.View(1).Cells.Skip(cells.Length)] };

    /// <summary>Makes a plain cell of the sample battle.</summary>
    /// <remarks>
    /// <para>Purpose: A cell with the given terrain and no features.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The index of the sample cell.</param>
    /// <param name="terrain">The terrain.</param>
    private static BattleCellView Cell(int index, TerrainKind terrain = TerrainKind.Plains) =>
        new(BattleSamples.Cells[index], "A1", terrain, true, [], []);

    /// <summary>The frozen terrain gives the ground, and a cell outside the view is off the map.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFrozenTerrainGivesTheGroundAndOtherCellsAreOffTheMap()
    {
        BattleView view = With(Cell(0, TerrainKind.Mountain));
        HexCell outside = HexGrid.Disk(BattleSamples.Hex, 6).First(cell => !BattleSamples.Cells.Contains(cell));

        ImmutableArray<CellLook> looks = BattleGround.Looks(view, [BattleSamples.Cells[0], outside]);

        Assert.Equal(TerrainPalette.ColorOf(TerrainKind.Mountain), looks[0].Ground);
        Assert.Equal(TerrainKind.Mountain, looks[0].Terrain);
        Assert.True(looks[0].Explored);
        Assert.Equal(TerrainPalette.OffMap, looks[1].Ground);
        Assert.Null(looks[1].Terrain);
        Assert.False(looks[1].Explored);
        Assert.False(looks[0].HasBorder || looks[0].HasHome);
    }

    /// <summary>A margin cell is explored like a core cell.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarginCellIsExplored()
    {
        BattleView view = With(Cell(0) with { IsCore = false });

        Assert.True(BattleGround.Looks(view, [BattleSamples.Cells[0]])[0].Explored);
    }

    /// <summary>Rubble replaces the port marks and the city disk, a double port has both marks, and a named plain cell has a disk.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MarksFollowTheRulesOfTheWorldMap()
    {
        BattleView view = With(
            Cell(0) with { Airport = true, Seaport = true },
            Cell(1) with { Seaport = true },
            Cell(2) with { Urban = true, Rubble = true, Airport = true },
            Cell(3) with { Urban = true },
            Cell(4),
            Cell(5) with { Urban = true });
        HashSet<HexCell> named = [BattleSamples.Cells[3], BattleSamples.Cells[2]];

        ImmutableArray<InfraMark> marks = BattleGround.Infrastructure(view, named);

        Assert.Equal(
            [
                (BattleSamples.Cells[0], InfraKind.Airport),
                (BattleSamples.Cells[0], InfraKind.Seaport),
                (BattleSamples.Cells[1], InfraKind.Seaport),
                (BattleSamples.Cells[2], InfraKind.Rubble),
                (BattleSamples.Cells[3], InfraKind.City),
            ],
            marks.Select(mark => (mark.Cell, mark.Kind)).ToArray());
        Assert.All(marks, mark => Assert.Equal(BattleSamples.Hex, mark.Hex));
    }

    /// <summary>A fortified cell gets the highest wall in the color of its side, and Neutral is gray.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TicksUseTheColorOfTheFortifiedSide()
    {
        BattleView view = With(Cell(0) with { Fortified = BattleSamples.Lead }, Cell(1) with { Fortified = Owner.Neutral }, Cell(2));

        ImmutableArray<HexMarks> walls = BattleGround.Walls(view);

        Assert.Equal(2, walls.Length);
        Assert.Equal(BattleSamples.Cells[0], walls[0].Cell);
        Assert.Equal(FortificationOutline.MaxLevel, walls[0].FortificationLevel);
        Assert.Equal(SeatPalettes.Of(BattleSamples.Lead).Map, walls[0].WallColor);
        Assert.Equal(SeatPalettes.Neutral.Map, walls[1].WallColor);
    }

    /// <summary>Rubble pieces stand on the rubble cells that are neither named nor ports, and are lower than a block.</summary>
    /// <remarks>
    /// <para>Purpose: A battle shows its lost cities as pieces, the way the world map does, and leaves the disk where no piece stands.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the plain rubble cell gets a spot, and it is lower than the block on a standing cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleGetsPiecesExceptOnNamedAndPortCells()
    {
        BattleView view = With(
            Cell(0) with { Urban = true, Rubble = true },
            Cell(1) with { Urban = true, Rubble = true },
            Cell(2) with { Urban = true, Rubble = true, Airport = true },
            Cell(3) with { Urban = true });
        HashSet<HexCell> named = [BattleSamples.Cells[1]];
        MapSurface surface = FlatSurface();

        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> pieces = BattleGround.RubbleSpots(view, surface, named, new Dictionary<HexCell, HintLevel>());
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> blocks = BattleGround.UrbanSpots(view, surface, named, new Dictionary<HexCell, HintLevel>());

        Assert.Equal([BattleSamples.Cells[0]], pieces.Keys);
        Assert.Equal([BattleSamples.Cells[3]], blocks.Keys);
        Assert.True(pieces[BattleSamples.Cells[0]].Max(spot => spot.Scale) < blocks[BattleSamples.Cells[3]].Max(spot => spot.Scale));
    }

    /// <summary>A battle's blocks and heaps take their cell's level, and a cell with no level is low.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's city rises toward its middle as on the world map.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every high block stands above every medium and low one, and a high cell's heap is 1.25 times as tall as the same heap at medium.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleBlocksAndHeapsTakeTheirCellsLevel()
    {
        BattleView view = With(Cell(0) with { Urban = true }, Cell(3) with { Urban = true });
        var levels = new Dictionary<HexCell, HintLevel> { [BattleSamples.Cells[3]] = HintLevel.High };

        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> blocks = BattleGround.UrbanSpots(view, FlatSurface(), new HashSet<HexCell>(), levels);

        double medium = UrbanHeights.Block(HintLevel.Medium, 0.0, UrbanHeights.BattleTop);
        Assert.All(blocks[BattleSamples.Cells[3]], block => Assert.True(block.Scale * block.Height > medium && block.Width == HintKinds.StepOf(HintKind.Block, HintLevel.High).WidthShare));
        Assert.All(blocks[BattleSamples.Cells[0]], block => Assert.True(block.Scale * block.Height < medium && block.Width == HintKinds.StepOf(HintKind.Block, HintLevel.Low).WidthShare));

        BattleView fallen = With(Cell(0) with { Urban = true, Rubble = true });
        HintSpot HeapAt(HintLevel level) => BattleGround.RubbleSpots(fallen, FlatSurface(), new HashSet<HexCell>(), new Dictionary<HexCell, HintLevel> { [BattleSamples.Cells[0]] = level })[BattleSamples.Cells[0]][0];
        HintSpot high = HeapAt(HintLevel.High);
        HintSpot middle = HeapAt(HintLevel.Medium);
        Assert.Equal(1.25 * middle.Scale * middle.Height, high.Scale * high.Height, 9);
    }

    /// <summary>A city on a shore keeps only the blocks of its cluster that stand on land.</summary>
    /// <remarks>
    /// <para>Purpose: A cluster spreads beyond its cell's middle.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Some of the blocks, every one of them dry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleCityOnAShoreKeepsItsDryBlocks()
    {
        BattleView view = With(Cell(0) with { Urban = true });
        SurfaceFrame frame = FlatSurface().Frame;
        int shore = (int)Math.Floor(frame.TexelAt(HexGrid.Center(BattleSamples.Cells[0])).Column) + 3;
        MapSurface surface = GroundFactory.Surface(frame, (_, _) => 0.0, water: (column, _) => column >= shore);

        ImmutableArray<HintSpot> blocks = BattleGround.UrbanSpots(view, surface, new HashSet<HexCell>(), new Dictionary<HexCell, HintLevel>())[BattleSamples.Cells[0]];

        Assert.InRange(blocks.Length, 1, BattleCityCluster.Count - 1);
        Assert.All(blocks, block => Assert.True(HintPlacement.IsDry(surface, block.Point, block.Yaw, HintKinds.BlockWidth * HintKinds.BattleBlockScale * block.Width, HintKind.Block)));
    }

    /// <summary>Makes a flat surface about the sample battle whose texels are one world unit, so that cells are about ten apart.</summary>
    /// <returns>The frame.</returns>
    private static SurfaceFrame LocalFrame()
    {
        const double Texel = 0.002;
        var projection = new MillerProjection();
        PlanePoint center = projection.Project(HexGrid.Center(BattleSamples.Hex));
        return new SurfaceFrame
        {
            Projection = projection,
            West = center.X - (128 * Texel),
            North = center.Y + (128 * Texel),
            TexelSize = Texel,
            Columns = 256,
            Rows = 256,
            UnitsPerPlane = 1.0 / Texel,
            UnitsPerMeter = 0.5,
            Wraps = false,
        };
    }

    /// <summary>Makes land with one small round lake, well inside the surface.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="cell">The cell whose center the lake is measured from.</param>
    /// <param name="eastward">How far east of the center the lake lies, in texels.</param>
    /// <param name="radius">The lake's radius, in texels.</param>
    private static MapSurface Lake(SurfaceFrame frame, HexCell cell, double eastward, double radius)
    {
        TexelPoint middle = frame.TexelAt(HexGrid.Center(cell));
        return GroundFactory.Surface(frame, (_, _) => 0.0, water: (column, row) => Math.Sqrt(Math.Pow(column + 0.5 - middle.Column - eastward, 2) + Math.Pow(row + 0.5 - middle.Row, 2)) <= radius);
    }

    /// <summary>A city beside a lake keeps only the blocks of its cluster that stand on land.</summary>
    /// <remarks>
    /// <para>Purpose: A lake is water as the sea is.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Some of the blocks, every one of them dry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleCityBesideALakeKeepsItsDryBlocks()
    {
        BattleView view = With(Cell(0) with { Urban = true });
        MapSurface surface = Lake(LocalFrame(), BattleSamples.Cells[0], 4.0, 2.0);

        ImmutableArray<HintSpot> blocks = BattleGround.UrbanSpots(view, surface, new HashSet<HexCell>(), new Dictionary<HexCell, HintLevel>())[BattleSamples.Cells[0]];

        Assert.InRange(blocks.Length, 1, BattleCityCluster.Count - 1);
        Assert.All(blocks, block => Assert.True(HintPlacement.IsDry(surface, block.Point, block.Yaw, HintKinds.BlockWidth * HintKinds.BattleBlockScale * block.Width, HintKind.Block)));
    }

    /// <summary>A rubble cell in a lake gets no heap and no disk, unless it was a port.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble never lies on water, and a lost port keeps its mark although its view says neither airport nor seaport.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No heap, the cell among the wet cells, and not among them when it is a port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleInALakeHasNoHeapAndNoDiskUnlessItWasAPort()
    {
        BattleView view = With(Cell(0), Cell(1) with { Urban = true, Rubble = true });
        MapSurface surface = Lake(LocalFrame(), BattleSamples.Cells[1], 0.0, 3.0);

        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> heaps = BattleGround.RubbleSpots(view, surface, new HashSet<HexCell>(), new Dictionary<HexCell, HintLevel>());

        Assert.DoesNotContain(BattleSamples.Cells[1], heaps.Keys);
        Assert.Contains(BattleSamples.Cells[1], BattleGround.WetCells(view, surface, new HashSet<HexCell>()));
        Assert.DoesNotContain(BattleSamples.Cells[1], BattleGround.WetCells(view, surface, new HashSet<HexCell> { BattleSamples.Cells[1] }));
    }

    /// <summary>A cell whose terrain is water gets no block and no heap, and its disk is left out.</summary>
    /// <remarks>
    /// <para>Purpose: A battle paints such a cell as water even where the elevation mask says land.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No block, no heap, and the rubble cell is wet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWaterTerrainCellHoldsNothing()
    {
        BattleView view = With(Cell(0, TerrainKind.Water) with { Urban = true }, Cell(1, TerrainKind.Water) with { Urban = true, Rubble = true });
        MapSurface surface = FlatSurface();

        Assert.Empty(BattleGround.UrbanSpots(view, surface, new HashSet<HexCell>(), new Dictionary<HexCell, HintLevel>()));
        Assert.Empty(BattleGround.RubbleSpots(view, surface, new HashSet<HexCell>(), new Dictionary<HexCell, HintLevel>()));
        Assert.Contains(BattleSamples.Cells[1], BattleGround.WetCells(view, surface, new HashSet<HexCell>()));
    }

    /// <summary>Makes a flat, wrapping surface of the whole world.</summary>
    /// <returns>The surface.</returns>
    private static MapSurface FlatSurface() => GroundFactory.Surface(
        new SurfaceFrame
        {
            Projection = new MillerProjection(),
            West = -Math.PI,
            North = 1.5,
            TexelSize = 2.0 * Math.PI / 256.0,
            Columns = 256,
            Rows = 192,
            UnitsPerPlane = 256.0 / (2.0 * Math.PI),
            UnitsPerMeter = 0.5,
            Wraps = true,
        },
        (_, _) => 0.0);
}
