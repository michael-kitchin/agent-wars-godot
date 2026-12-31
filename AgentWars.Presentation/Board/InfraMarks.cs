using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Finds the infrastructure marks of a board.</summary>
/// <remarks>
/// <para>Purpose: The normal view draws an airplane or an anchor on each explored hex that has an airport or a seaport. The close view draws them on their own cells, a yellow disk on each other cell that has a city name, and rubble where infrastructure was lost. Fortification walls are not part of this.</para>
/// <para>When to use: When a view is shown, and when the layer is built again.</para>
/// <para>Expected outcome: Plain values that the layer turns into nodes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class InfraMarks
{
    /// <summary>Lists the hexes that get an airplane or an anchor in the normal view.</summary>
    /// <remarks>
    /// <para>Purpose: Only explored hexes show glyphs, and they show the printed infrastructure, as the reference does.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: One entry for each explored hex with an airport or a seaport.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public static ImmutableArray<StrategicInfra> Strategic(MapBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        return
        [
            .. board.Marks
                .Where(marks => (marks.Start.Airports > 0 || marks.Start.Seaports > 0) && board.IsExplored(marks.Cell))
                .Select(marks => new StrategicInfra(marks.Cell, marks.Start.Airports > 0, marks.Start.Seaports > 0)),
        ];
    }

    /// <summary>Lists the marks of the close view.</summary>
    /// <remarks>
    /// <para>Purpose: An airport or seaport cell gets its glyph. A cell with a city name and neither gets the yellow disk, urban or not, as the reference draws it from the name alone. Lost infrastructure shows as rubble on the first cells of its kind, in cell order, because the view says how many were lost and not which.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: Marks for the cells of explored hexes that have infrastructure or a named city.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public static ImmutableArray<InfraMark> Close(MapBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        ImmutableArray<InfraMark>.Builder marks = ImmutableArray.CreateBuilder<InfraMark>();
        // Explored hexes that have marks, plus those that hold a named cell, which may have no infrastructure at all.
        Dictionary<HexCell, HexMarks> marksOf = board.Marks.ToDictionary(item => item.Cell);
        int strategic = board.Map.Profile.Resolutions.Strategic;
        HashSet<HexCell> named = [.. board.Map.CityNames.Keys.Select(cell => HexGrid.Parent(cell, strategic))];
        foreach (StrategicHex strategicHex in board.Map.Hexes.Values)
        {
            if (!board.IsExplored(strategicHex.Cell) || (!marksOf.ContainsKey(strategicHex.Cell) && !named.Contains(strategicHex.Cell)))
            {
                continue;
            }

            AddHex(board, strategicHex, marksOf.GetValueOrDefault(strategicHex.Cell), marks);
        }

        return marks.ToImmutable();
    }

    /// <summary>Lists the cells of a hex that lost their city, airport or seaport, with each cell's terrain.</summary>
    /// <remarks>
    /// <para>Purpose: The smoke over a lost cell that shows no heap follows the same rule as the rubble mark.</para>
    /// <para>When to use: For a hex with rubble and no heaps.</para>
    /// <para>Expected outcome: One entry for each rubble mark of the hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board or marks.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="hex">The hex's marks.</param>
    public static ImmutableArray<(HexCell Cell, TerrainKind Terrain)> LostCells(MapBoard board, HexMarks hex)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(hex);
        ImmutableArray<InfraMark>.Builder marks = ImmutableArray.CreateBuilder<InfraMark>();
        AddHex(board, board.Map.Hexes[hex.Cell], hex, marks);
        return [.. marks.Where(mark => mark.Kind == InfraKind.Rubble).Select(mark => (mark.Cell, board.Map.TacticalCells[mark.Cell].Terrain))];
    }

    /// <summary>Adds the marks of one hex.</summary>
    /// <param name="board">The board.</param>
    /// <param name="strategicHex">The hex.</param>
    /// <param name="found">Its infrastructure now and at the start, or null when it has none marked.</param>
    /// <param name="marks">Receives the marks.</param>
    private static void AddHex(MapBoard board, StrategicHex strategicHex, HexMarks? found, ImmutableArray<InfraMark>.Builder marks)
    {
        HexInfrastructure start = found?.Start ?? strategicHex.Infrastructure;
        HexInfrastructure now = found?.Now ?? start;
        int lostCities = start.UrbanCells - now.UrbanCells;
        int lostAirports = start.Airports - now.Airports;
        int lostSeaports = start.Seaports - now.Seaports;
        foreach (HexCell cell in board.Map.Profile.Resolutions.TacticalChildrenOf(strategicHex.Cell).Order())
        {
            if (!board.Map.TacticalCells.TryGetValue(cell, out TacticalCell tactical))
            {
                continue;
            }

            if (tactical.IsAirport || tactical.IsSeaport)
            {
                bool lost = (tactical.IsAirport && lostAirports-- > 0) || (tactical.IsSeaport && !tactical.IsAirport && lostSeaports-- > 0);
                marks.Add(new InfraMark(strategicHex.Cell, cell, lost ? InfraKind.Rubble : tactical.IsAirport ? InfraKind.Airport : InfraKind.Seaport));
                if (tactical.IsAirport && tactical.IsSeaport && !lost)
                {
                    marks.Add(new InfraMark(strategicHex.Cell, cell, InfraKind.Seaport));
                }
            }
            else
            {
                // Rubble is counted over the urban cells in cell order, named or not. A named cell that is not urban still gets its disk.
                bool rubble = tactical.IsUrban && lostCities-- > 0;
                if (rubble || board.Map.CityNames.ContainsKey(cell))
                {
                    marks.Add(new InfraMark(strategicHex.Cell, cell, rubble ? InfraKind.Rubble : InfraKind.City));
                }
            }
        }
    }

    /// <summary>Says whether a cell is water, so that no rubble lies on it.</summary>
    /// <remarks>
    /// <para>Purpose: The one wet-cell test of the rubble disks and of what stands on a cell.</para>
    /// <para>When to use: When the wet cells of a map or of a battle are listed.</para>
    /// <para>Expected outcome: True when the cell's center lies on water (<see cref="HintPlacement.IsWaterAt"/>) or its terrain is water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="cell">The tactical cell.</param>
    /// <param name="terrain">The cell's terrain.</param>
    public static bool IsWet(MapSurface surface, HexCell cell, TerrainKind terrain) =>
        terrain == TerrainKind.Water || HintPlacement.IsWaterAt(surface, surface.Frame.WorldAt(HexGrid.Center(cell)));

    /// <summary>Lists the cells of a map that are water and whose rubble disk is left out.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble never lies on water. It does not depend on the urban blocks, which do not exist while their effect is off, and the disks show on every lost cell then. An airport or seaport cell is not listed, so a lost port keeps its mark.</para>
    /// <para>When to use: By the infrastructure layer, once for a map and its surface.</para>
    /// <para>Expected outcome: The urban cells that are neither airports nor seaports and are wet (<see cref="IsWet"/>).</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or surface.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="surface">The surface, for water.</param>
    public static IReadOnlySet<HexCell> WetCells(GameMap map, MapSurface surface)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(surface);
        return map.TacticalCells
            .Where(pair => pair.Value.IsUrban && !pair.Value.IsAirport && !pair.Value.IsSeaport && IsWet(surface, pair.Key, pair.Value.Terrain))
            .Select(pair => pair.Key)
            .ToHashSet();
    }

    /// <summary>How far above the ground under it a lost city's disk lies, in world units.</summary>
    public const double RubbleDiskLift = 0.02;

    /// <summary>Gives the height of a lost city's disk.</summary>
    /// <remarks>
    /// <para>Purpose: A disk that floats is seen north of its cell by a tilted camera, so a disk on a coast cell lay over the sea. It therefore lies on the ground, at the highest point under it, so that a slope does not bury it.</para>
    /// <para>When to use: When a rubble mark's disk is placed.</para>
    /// <para>Expected outcome: <see cref="RubbleDiskLift"/> above the highest ground at the disk's middle and four points of its rim.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null function.</para>
    /// </remarks>
    /// <param name="heightAt">The height of the ground at a world X and Z.</param>
    /// <param name="center">The disk's middle.</param>
    /// <param name="radius">The disk's radius.</param>
    public static double RubbleDiskHeight(Func<double, double, double> heightAt, WorldPoint center, double radius)
    {
        ArgumentNullException.ThrowIfNull(heightAt);
        double highest = heightAt(center.X, center.Z);
        foreach ((double x, double z) in new[] { (radius, 0.0), (-radius, 0.0), (0.0, radius), (0.0, -radius) })
        {
            highest = Math.Max(highest, heightAt(center.X + x, center.Z + z));
        }

        return highest + RubbleDiskLift;
    }

    /// <summary>Gives the close marks that are drawn.</summary>
    /// <remarks>
    /// <para>Purpose: No rubble disk lies on water, and a cell with 3D pieces of rubble needs no disk under them. Airports, seaports and cities are never left out.</para>
    /// <para>When to use: When the close marks are drawn.</para>
    /// <para>Expected outcome: The marks, less each rubble mark whose cell is in <paramref name="wet"/>, or in <paramref name="pieces"/> when <paramref name="piecesLeftOut"/> is true.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null set.</para>
    /// </remarks>
    /// <param name="marks">The close marks.</param>
    /// <param name="pieces">The cells that carry a piece.</param>
    /// <param name="piecesLeftOut">Whether the pieces show, so their disks are left out.</param>
    /// <param name="wet">The water cells, which hold no port.</param>
    public static ImmutableArray<InfraMark> Drawn(ImmutableArray<InfraMark> marks, IReadOnlySet<HexCell> pieces, bool piecesLeftOut, IReadOnlySet<HexCell> wet)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(wet);
        return [.. marks.Where(mark => mark.Kind != InfraKind.Rubble || (!wet.Contains(mark.Cell) && !(piecesLeftOut && pieces.Contains(mark.Cell))))];
    }
}
