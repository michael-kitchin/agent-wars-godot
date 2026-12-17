using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Map;

/// <summary>Lays a set of hexes out on rows and columns.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>hexGridProjection.ts</c> and <c>localIjGridProjection.ts</c>, strategic mode. The first is the fallback when the second cannot place every hex from one origin.</para>
/// <para>When to use: By the map renderer, once for each patch.</para>
/// <para>Expected outcome: One slot for each hex, with no two hexes in one slot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapProjection
{
    /// <summary>The gap in latitude, in degrees, that starts a new row of the clustered layout.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's default threshold.</para>
    /// <para>When to use: By <see cref="ByLatitude"/>.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double ClusterThresholdDegrees = 4;

    /// <summary>Lays out a patch from local grid coordinates, falling back to latitude rows.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing tries the exact lattice first and uses the clustered layout only when the library cannot relate every hex to one origin.</para>
    /// <para>When to use: To draw one patch.</para>
    /// <para>Expected outcome: The grid of the patch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="patch">The hexes of one connected patch.</param>
    /// <param name="codes">The codes of the map.</param>
    public static MapGrid Project(IReadOnlyList<HexCell> patch, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(codes);
        GameLog.Debug("Projecting a patch of {0} hexes", patch.Count);
        return ByLocalIj(patch, codes) ?? ByLatitude(patch, codes);
    }

    /// <summary>Lays out a patch on the odd-row lattice of one origin.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>tryProjectLocalIjGrid</c>. Neighbors keep their real adjacency in the drawing.</para>
    /// <para>When to use: First choice of <see cref="Project"/>.</para>
    /// <para>Expected outcome: The grid, or null when a hex has no local coordinates from the origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="patch">The hexes of the patch.</param>
    /// <param name="codes">The codes of the map.</param>
    public static MapGrid? ByLocalIj(IReadOnlyList<HexCell> patch, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(codes);
        GameLog.Trace("Projecting {0} hexes on a local lattice", patch.Count);
        if (patch.Count == 0)
        {
            return new MapGrid([], 0, 0);
        }

        HexCell origin = PickOrigin(patch);
        List<(HexCell Cell, int Row, int Column, LatLng Center)> raw = [];
        foreach (HexCell cell in patch)
        {
            if (HexLines.ToLocalIj(origin, cell) is not { } local)
            {
                return null;
            }

            int row = local.J;
            int column = local.I + ((local.J - (local.J & 1)) / 2);
            raw.Add((cell, row, column, HexGrid.Center(cell)));
        }

        int minRow = raw.Min(item => item.Row);
        int minColumn = raw.Min(item => item.Column);
        ImmutableArray<MapGridCell> cells = [.. raw.Select(item => new MapGridCell(item.Cell, codes.Code(item.Cell), item.Row - minRow, item.Column - minColumn, item.Center.Latitude, item.Center.Longitude))];
        return new MapGrid(cells, raw.Max(item => item.Row) - minRow + 1, raw.Max(item => item.Column) - minColumn + 1);
    }

    /// <summary>Projects a whole battle footprint onto a local lattice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>projectTacticalFootprintToAsciiGrid</c>: rows and columns are shifted so the footprint's lowest row and column are 0.</para>
    /// <para>When to use: When a battle briefing shows every cell of the footprint.</para>
    /// <para>Expected outcome: The grid. A cell that has no local lattice position takes its place from its latitude and longitude, as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="footprint">Every cell of the battle map</param>
    /// <param name="code">Gives the code of a cell</param>
    public static MapGrid Footprint(IReadOnlyList<HexCell> footprint, Func<HexCell, string> code)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        ArgumentNullException.ThrowIfNull(code);
        GameLog.Debug("Projecting a battle footprint of {0} cells", footprint.Count);
        if (footprint.Count == 0)
        {
            return new MapGrid([], 0, 0);
        }

        List<(HexCell Cell, int Row, int Column, LatLng Center)> raw = Raw(footprint, PickOrigin(footprint));
        int minRow = raw.Min(item => item.Row);
        int minColumn = raw.Min(item => item.Column);
        return new MapGrid([.. raw.Select(item => new MapGridCell(item.Cell, code(item.Cell), item.Row - minRow, item.Column - minColumn, item.Center.Latitude, item.Center.Longitude))], raw.Max(item => item.Row) - minRow + 1, raw.Max(item => item.Column) - minColumn + 1);
    }

    /// <summary>Projects a window of a battle footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>projectTacticalMapWindow</c>. The window keeps its place on the footprint's lattice, so a first row that falls on an odd row of the footprint is drawn indented.</para>
    /// <para>When to use: When a battle briefing or get_map shows part of the footprint.</para>
    /// <para>Expected outcome: The grid. An empty window gives the whole footprint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="footprint">Every cell of the battle map</param>
    /// <param name="window">The cells to draw</param>
    /// <param name="code">Gives the code of a cell</param>
    public static MapGrid Window(IReadOnlyList<HexCell> footprint, IReadOnlyList<HexCell> window, Func<HexCell, string> code)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(code);
        GameLog.Debug("Projecting a window of {0} of {1} battle cells", window.Count, footprint.Count);
        if (window.Count == 0)
        {
            return Footprint(footprint, code);
        }

        HexCell origin = PickOrigin(footprint);
        int fullMinRow = Raw(footprint, origin).Min(item => item.Row);
        List<(HexCell Cell, int Row, int Column, LatLng Center)> cropped = Raw(window, origin);
        int windowMinRow = cropped.Min(item => item.Row);
        int windowMinColumn = cropped.Min(item => item.Column);
        bool indentFirstRow = (((windowMinRow - fullMinRow) % 2) + 2) % 2 == 1;
        ImmutableArray<MapGridCell> cells = [.. cropped.Select(item => new MapGridCell(item.Cell, code(item.Cell), item.Row - windowMinRow, item.Column - windowMinColumn, item.Center.Latitude, item.Center.Longitude))];
        return new MapGrid(cells, cropped.Max(item => item.Row) - windowMinRow + 1, cropped.Max(item => item.Column) - windowMinColumn + 1, indentFirstRow);
    }

    /// <summary>Places cells on the odd-row lattice of an origin.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>rawOddRPositions</c>.</para>
    /// <para>When to use: By the battle projections.</para>
    /// <para>Expected outcome: One entry for each cell. A cell with no lattice position is placed by its latitude and longitude in millionths of a degree, as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells</param>
    /// <param name="origin">The origin of the lattice</param>
    private static List<(HexCell Cell, int Row, int Column, LatLng Center)> Raw(IReadOnlyList<HexCell> cells, HexCell origin)
    {
        List<(HexCell Cell, int Row, int Column, LatLng Center)> raw = [];
        foreach (HexCell cell in cells)
        {
            LatLng center = HexGrid.Center(cell);
            if (HexLines.ToLocalIj(origin, cell) is { } local)
            {
                raw.Add((cell, local.J, local.I + ((local.J - (local.J & 1)) / 2), center));
            }
            else
            {
                raw.Add((cell, (int)ReferenceNumbers.Round(center.Latitude * 1e6), (int)ReferenceNumbers.Round(center.Longitude * 1e6), center));
            }
        }

        return raw;
    }

    /// <summary>Picks the origin whose local coordinates reach every hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>pickLocalIjOrigin</c>. It probes the first five and the middle five hexes in sorted order.</para>
    /// <para>When to use: By <see cref="ByLocalIj"/>.</para>
    /// <para>Expected outcome: The first probe that reaches every hex, or the first hex in sorted order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="patch">The hexes of the patch.</param>
    private static HexCell PickOrigin(IReadOnlyList<HexCell> patch)
    {
        ImmutableArray<HexCell> sorted = [.. patch.Order()];
        IEnumerable<HexCell> probe = sorted.Length <= 10
            ? sorted
            : sorted.Take(5).Concat(sorted.Skip(sorted.Length / 2).Take(5));
        foreach (HexCell origin in probe)
        {
            if (patch.All(cell => HexLines.ToLocalIj(origin, cell) is not null))
            {
                return origin;
            }
        }

        return sorted[0];
    }

    /// <summary>Lays out a patch in rows of similar latitude.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>projectToGrid</c>. Rows are the clusters of hexes within four degrees of the row's first, north first, and columns sort west to east around the patch's center.</para>
    /// <para>When to use: When the lattice layout is not possible.</para>
    /// <para>Expected outcome: The grid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="patch">The hexes of the patch.</param>
    /// <param name="codes">The codes of the map.</param>
    public static MapGrid ByLatitude(IReadOnlyList<HexCell> patch, MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(codes);
        GameLog.Trace("Projecting {0} hexes by latitude", patch.Count);
        List<(HexCell Cell, LatLng Center)> centers = [.. patch.Select(cell => (cell, HexGrid.Center(cell))).OrderByDescending(item => item.Item2.Latitude)];
        double centerLongitude = LongitudeCircle.CircularMean([.. centers.Select(item => item.Center.Longitude)]);
        List<List<(HexCell Cell, LatLng Center)>> rows = [];
        double? anchor = null;
        foreach ((HexCell Cell, LatLng Center) item in centers)
        {
            if (anchor is { } latitude && latitude - item.Center.Latitude <= ClusterThresholdDegrees)
            {
                rows[^1].Add(item);
                continue;
            }

            anchor = item.Center.Latitude;
            rows.Add([item]);
        }

        List<MapGridCell> cells = [];
        int maxColumn = 0;
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            List<(HexCell Cell, LatLng Center)> ordered = [.. rows[rowIndex].OrderBy(item => LongitudeCircle.WrapDelta(item.Center.Longitude - centerLongitude)).ThenBy(item => item.Cell)];
            for (int column = 0; column < ordered.Count; column++)
            {
                (HexCell cell, LatLng center) = ordered[column];
                cells.Add(new MapGridCell(cell, codes.Code(cell), rowIndex, column, center.Latitude, center.Longitude));
                maxColumn = Math.Max(maxColumn, column);
            }
        }

        return new MapGrid([.. cells], rows.Count, maxColumn + 1);
    }
}
