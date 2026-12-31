using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Battles;

/// <summary>What lies on the cells of a battle, as plain data.</summary>
/// <remarks>
/// <para>Purpose: Turns a <see cref="BattleView"/> into cell looks, infrastructure marks, fortification walls and urban block spots, so that the battle scene draws them with the layers of the world map and holds no rule. A battle has no fog on the ground, so every cell of the view is explored, the margin included.</para>
/// <para>When to use: When a battle opens, and when a view of it shows a changed cell.</para>
/// <para>Expected outcome: Rows that equal the world map's, from the terrain that the battle froze and not from the map's own.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleGround
{
    /// <summary>Gives the look of one cell of ground.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that turns a terrain into a look, so that the map proof and the battle agree.</para>
    /// <para>When to use: For each cell of a battle surface.</para>
    /// <para>Expected outcome: The terrain's color and material, or the off-map color when there is no terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The cell's terrain, or null for a cell off the map.</param>
    /// <param name="explored">Whether the cell is drawn without fog.</param>
    /// <param name="selected">Whether the cell is selected.</param>
    public static CellLook Look(TerrainKind? terrain, bool explored, bool selected) =>
        new() { Ground = terrain is { } kind ? TerrainPalette.ColorOf(kind) : TerrainPalette.OffMap, Side = default, HasBorder = false, Explored = explored, Selected = selected, Terrain = terrain };

    /// <summary>Gives a look for each cell of the surface.</summary>
    /// <remarks>
    /// <para>Purpose: Ground from the terrain that the view froze. Cells that the view does not hold are off the map, with no border and no home tint.</para>
    /// <para>When to use: When the battle scene loads.</para>
    /// <para>Expected outcome: One look for each cell, in the same order.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the view is null.</para>
    /// </remarks>
    /// <param name="view">The battle.</param>
    /// <param name="cells">The cells of the surface.</param>
    public static ImmutableArray<CellLook> Looks(BattleView view, ImmutableArray<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(view);
        Dictionary<HexCell, TerrainKind> terrain = view.Cells.ToDictionary(cell => cell.Cell, cell => cell.Terrain);
        return [.. cells.Select(cell => terrain.TryGetValue(cell, out TerrainKind kind) ? Look(kind, true, false) : Look(null, false, false))];
    }

    /// <summary>Gives the airports, seaports, rubble and city disks of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The same marks as <see cref="InfraMarks.Close"/>: rubble replaces whatever stood there, a cell that is both airport and seaport has both marks, and a named cell that is not rubble has a city disk.</para>
    /// <para>When to use: When the battle opens and when a view changes a cell.</para>
    /// <para>Expected outcome: Marks in the view's cell order.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="view">The battle.</param>
    /// <param name="named">The cells that have a place name.</param>
    public static ImmutableArray<InfraMark> Infrastructure(BattleView view, IReadOnlySet<HexCell> named)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(named);
        ImmutableArray<InfraMark>.Builder marks = ImmutableArray.CreateBuilder<InfraMark>();
        foreach (BattleCellView cell in view.Cells)
        {
            if (cell.Rubble)
            {
                marks.Add(new InfraMark(view.Hex, cell.Cell, InfraKind.Rubble));
                continue;
            }

            if (cell.Airport)
            {
                marks.Add(new InfraMark(view.Hex, cell.Cell, InfraKind.Airport));
            }

            if (cell.Seaport)
            {
                marks.Add(new InfraMark(view.Hex, cell.Cell, InfraKind.Seaport));
            }

            if (!cell.Airport && !cell.Seaport && named.Contains(cell.Cell))
            {
                marks.Add(new InfraMark(view.Hex, cell.Cell, InfraKind.City));
            }
        }

        return marks.ToImmutable();
    }

    /// <summary>Gives the fortification walls of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A fortified cell has a wall of the highest level in the map color of the side that fortified it.</para>
    /// <para>When to use: When the battle opens and when a view changes a cell.</para>
    /// <para>Expected outcome: One row for each fortified cell, which holds no infrastructure counts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the view is null.</para>
    /// </remarks>
    /// <param name="view">The battle.</param>
    public static ImmutableArray<HexMarks> Walls(BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return
        [
            .. view.Cells
                .Where(cell => cell.Fortified is not null)
                .Select(cell => new HexMarks(cell.Cell, default, default, 1, FortificationOutline.MaxLevel, SeatPalettes.Of(cell.Fortified!.Value).Map)),
        ];
    }

    /// <summary>Places the urban blocks of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Urban cells that are not rubble, not ports and not named stand as a cluster of small blocks in the squares of the battle's streets (<see cref="BattleCityCluster"/>), none over water.</para>
    /// <para>When to use: When the battle opens and when a view changes a cell.</para>
    /// <para>Expected outcome: The blocks of each urban cell that has a spot, by cell.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="view">The battle.</param>
    /// <param name="surface">The surface that the blocks stand on.</param>
    /// <param name="named">The cells that have a place name.</param>
    /// <param name="levels">The level of each urban cell of the whole map (<see cref="TerrainLevels.OfUrban"/>).</param>
    public static ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> UrbanSpots(BattleView view, MapSurface surface, IReadOnlySet<HexCell> named, IReadOnlyDictionary<HexCell, HintLevel> levels)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(named);
        ArgumentNullException.ThrowIfNull(levels);
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>>.Builder spots = ImmutableDictionary.CreateBuilder<HexCell, ImmutableArray<HintSpot>>();
        StreetLattice grid = StreetLattice.ForBattle(surface.Frame, view);
        foreach (BattleCellView cell in view.Cells.Where(item => item.Urban && !item.Rubble && !item.Airport && !item.Seaport && item.Terrain != TerrainKind.Water))
        {
            HintLevel level = levels.GetValueOrDefault(cell.Cell);
            if (!named.Contains(cell.Cell) && BattleCityCluster.Squares(surface, grid, cell.Cell, level) is { IsEmpty: false } squares)
            {
                spots[cell.Cell] = BattleCityCluster.Blocks(grid, cell.Cell, level, squares);
            }
        }

        return spots.ToImmutable();
    }

    /// <summary>Places a piece of rubble on each cell of a battle that lies in rubble.</summary>
    /// <remarks>
    /// <para>Purpose: A cell that lost its city shows broken pieces where it showed a block, as the world map does. A named cell keeps its disk and gets no piece, and so do an airport and a seaport, as for blocks.</para>
    /// <para>When to use: When a view arrives, beside <see cref="UrbanSpots"/>.</para>
    /// <para>Expected outcome: A cluster of pieces for each rubble cell that gets one, placed as the blocks are, at a heap's height with the step of the cell's level.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="surface">The surface that the pieces stand on.</param>
    /// <param name="named">The cells that have a city name.</param>
    /// <param name="levels">The level of each urban cell of the whole map (<see cref="TerrainLevels.OfUrban"/>).</param>
    public static ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> RubbleSpots(BattleView view, MapSurface surface, IReadOnlySet<HexCell> named, IReadOnlyDictionary<HexCell, HintLevel> levels)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(named);
        ArgumentNullException.ThrowIfNull(levels);
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>>.Builder spots = ImmutableDictionary.CreateBuilder<HexCell, ImmutableArray<HintSpot>>();
        StreetLattice grid = StreetLattice.ForBattle(surface.Frame, view);
        foreach (BattleCellView cell in view.Cells.Where(item => item.Rubble && !item.Airport && !item.Seaport && item.Terrain != TerrainKind.Water))
        {
            HintLevel level = levels.GetValueOrDefault(cell.Cell);
            if (!named.Contains(cell.Cell) && BattleCityCluster.Squares(surface, grid, cell.Cell, level) is { IsEmpty: false } squares)
            {
                spots[cell.Cell] = BattleCityCluster.Heaps(grid, cell.Cell, level, squares);
            }
        }

        return spots.ToImmutable();
    }

    /// <summary>Builds the streets of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The streets cover the squares where a block, or its heap, may stand, on every cell that holds or held a city, so about nine in ten of them hold one.</para>
    /// <para>When to use: When a battle's map is built.</para>
    /// <para>Expected outcome: One patch, or null when the battle has no square where a block may stand. Water, airports, seaports and named cells have none.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="view">The battle.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="named">The cells that have a city name.</param>
    /// <param name="levels">The level of each urban cell of the whole map.</param>
    public static StreetPatch? Streets(BattleView view, MapSurface surface, IReadOnlySet<HexCell> named, IReadOnlyDictionary<HexCell, HintLevel> levels)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(named);
        ArgumentNullException.ThrowIfNull(levels);
        StreetLattice grid = StreetLattice.ForBattle(surface.Frame, view);
        List<WorldPoint> buildable = [];
        foreach (BattleCellView cell in view.Cells.Where(item => (item.Urban || item.Rubble) && !item.Airport && !item.Seaport && item.Terrain != TerrainKind.Water && !named.Contains(item.Cell)).OrderBy(item => item.Cell))
        {
            BattleCityCluster.Squares(surface, grid, cell.Cell, levels.GetValueOrDefault(cell.Cell), buildable);
        }

        double cellSpacing = grid.Spacing / StreetSizes.BattleSpacingShare;
        return StreetGrid.Patch(grid, view.Hex, buildable, cellSpacing);
    }

    /// <summary>Lists the rubble cells of a battle that are water, whose rubble disk is left out.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble never lies on water. The view cannot say that a lost port was a port, because it reads the current features, so the ports come from the map's start data.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: The rubble cells that are not in <paramref name="ports"/> and are wet (<see cref="InfraMarks.IsWet"/>).</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="view">The battle.</param>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="ports">The cells that are airports or seaports at the start of the map.</param>
    public static IReadOnlySet<HexCell> WetCells(BattleView view, MapSurface surface, IReadOnlySet<HexCell> ports)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(ports);
        return view.Cells
            .Where(cell => cell.Rubble && !ports.Contains(cell.Cell) && InfraMarks.IsWet(surface, cell.Cell, cell.Terrain))
            .Select(cell => cell.Cell)
            .ToHashSet();
    }
}
