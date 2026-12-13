using System.Collections.Immutable;
using AgentWars.Core.Logging;
using H3;
using H3.Algorithms;
using H3.Extensions;
using H3.Model;
using H3LatLng = H3.Model.LatLng;

namespace AgentWars.Core.Geometry;

/// <summary>Functions on cells and edges that answer the same as the reference's h3-js calls.</summary>
/// <remarks>
/// <para>Purpose: Wraps the pocketken.H3 library together with <see cref="HexLines"/>, and the two fix its four differences from h3-js. Only <c>AgentWars.Core/Geometry</c> may use an <c>H3</c> namespace, and a guardrail test checks it.</para>
/// <para>When to use: For centers, boundaries, parents, children, disks and edges of cells.</para>
/// <para>Expected outcome: Arrays keep the order h3-js gives them. Bad input throws, where the library would quietly return an invalid index.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexGrid
{
    /// <summary>The finest H3 resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds every resolution argument.</para>
    /// <para>When to use: When checking a resolution.</para>
    /// <para>Expected outcome: 15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxResolution = 15;

    /// <summary>The directions that the C library's disk fallback tries, in its order.</summary>
    /// <remarks>
    /// <para>Purpose: A disk that holds a pentagon is built by a search whose result order depends on the order of these directions, and that order decides ties in path searches, so it must match the C library.</para>
    /// <para>When to use: By <see cref="FillSlots"/> only.</para>
    /// <para>Expected outcome: The six directions in the C library's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Direction[] SearchDirections =
        [Direction.J, Direction.JK, Direction.K, Direction.IK, Direction.I, Direction.IJ];

    /// <summary>Finds the center of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>cellToLatLng</c>.</para>
    /// <para>When to use: When drawing or measuring from a cell's center.</para>
    /// <para>Expected outcome: The center in degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public static LatLng Center(HexCell cell)
    {
        GameLog.Trace("Center of {0}", cell);
        H3LatLng center = cell.Index.ToLatLng();
        return new LatLng(center.LatitudeDegrees, center.LongitudeDegrees);
    }

    /// <summary>Lists the corners of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>cellToBoundary</c>.</para>
    /// <para>When to use: When drawing the outline of a cell.</para>
    /// <para>Expected outcome: Five to ten vertices, in the library's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public static ImmutableArray<LatLng> Boundary(HexCell cell)
    {
        GameLog.Trace("Boundary of {0}", cell);
        return ToLatLngs(cell.Index.GetCellBoundaryVertices());
    }

    /// <summary>Finds the cell at a point.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>latLngToCell</c>.</para>
    /// <para>When to use: When mapping a coordinate to a strategic or tactical cell.</para>
    /// <para>Expected outcome: The cell that holds the point at the resolution.</para>
    /// </remarks>
    /// <param name="point">The point, in degrees.</param>
    /// <param name="resolution">The resolution, from 0 to 15.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside 0 to 15, or a coordinate is not finite.</exception>
    public static HexCell CellAt(LatLng point, int resolution)
    {
        GameLog.Trace("Cell at {0}, {1} at resolution {2}", point.Latitude, point.Longitude, resolution);
        CheckResolution(resolution);
        if (!double.IsFinite(point.Latitude) || !double.IsFinite(point.Longitude))
        {
            throw new ArgumentOutOfRangeException(nameof(point), "A coordinate must be finite.");
        }

        H3Index index = H3Index.FromLatLng(
            new H3LatLng(point.Latitude * Math.PI / 180, point.Longitude * Math.PI / 180), resolution);
        return index == H3Index.Invalid ? throw new ArgumentOutOfRangeException(nameof(point), "No cell holds this point.") : new HexCell(index);
    }

    /// <summary>Finds the cell's ancestor at a coarser resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>cellToParent</c>.</para>
    /// <para>When to use: When going from a tactical cell to its strategic cell.</para>
    /// <para>Expected outcome: The parent, or the cell itself at its own resolution.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="resolution">The parent resolution, from 0 to the cell's own.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside 0 to the cell's resolution.</exception>
    public static HexCell Parent(HexCell cell, int resolution)
    {
        GameLog.Trace("Parent of {0} at resolution {1}", cell, resolution);
        return ParentCell(cell, resolution);
    }

    /// <summary>Finds the cell's ancestor without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the map loader roll up hundreds of thousands of cells without one log line each. Same answer as <see cref="Parent"/>.</para>
    /// <para>When to use: Only from loops in geometry code and map loading.</para>
    /// <para>Expected outcome: The parent, or the cell itself at its own resolution.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="resolution">The parent resolution, from 0 to the cell's own.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside 0 to the cell's resolution.</exception>
    internal static HexCell ParentCell(HexCell cell, int resolution)
    {
        CheckResolution(resolution);
        return resolution > cell.Resolution
            ? throw new ArgumentOutOfRangeException(nameof(resolution), "A parent cannot be finer than the cell.")
            : new HexCell(cell.Index.GetParentForResolution(resolution));
    }

    /// <summary>Finds the child at the center of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>cellToCenterChild</c>.</para>
    /// <para>When to use: When going from a strategic cell to the tactical cell at its center.</para>
    /// <para>Expected outcome: The center child.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="resolution">The child resolution, from the cell's own to 15.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside the cell's resolution to 15.</exception>
    public static HexCell CenterChild(HexCell cell, int resolution)
    {
        GameLog.Trace("Center child of {0} at resolution {1}", cell, resolution);
        CheckChildResolution(cell, resolution);
        return new HexCell(cell.Index.GetChildCenterForResolution(resolution));
    }

    /// <summary>Lists all descendants of a cell at a finer resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>cellToChildren</c>.</para>
    /// <para>When to use: When listing the tactical cells of a strategic cell.</para>
    /// <para>Expected outcome: The children in the library's order. Three steps give 343 cells.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="resolution">The child resolution, from the cell's own to 15.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside the cell's resolution to 15.</exception>
    public static ImmutableArray<HexCell> Children(HexCell cell, int resolution)
    {
        GameLog.Trace("Children of {0} at resolution {1}", cell, resolution);
        CheckChildResolution(cell, resolution);
        return ToCells(cell.Index.GetChildrenForResolution(resolution));
    }

    /// <summary>Lists the cells within a number of steps of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>gridDisk</c>. The library gives the same cells but a different order in some disks that hold a pentagon, so this rebuilds the C library's order there.</para>
    /// <para>When to use: For neighbors and ranges at a single resolution.</para>
    /// <para>Expected outcome: The cells in h3-js's order, the origin included. The origin comes first unless the disk holds a pentagon, so find it by value and not by position.</para>
    /// </remarks>
    /// <param name="origin">The center cell.</param>
    /// <param name="distance">The number of steps, zero or more.</param>
    /// <exception cref="ArgumentOutOfRangeException">The distance is negative.</exception>
    public static ImmutableArray<HexCell> Disk(HexCell origin, int distance)
    {
        GameLog.Trace("Disk of {0} steps around {1}", distance, origin);
        return DiskCells(origin, distance);
    }

    /// <summary>Lists every resolution 0 cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>getRes0Cells</c>.</para>
    /// <para>When to use: When building the list of all cells of a map.</para>
    /// <para>Expected outcome: The 122 base cells, in the library's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<HexCell> ResolutionZeroCells()
    {
        GameLog.Trace("Resolution zero cells");
        return ToCells(H3Index.GetRes0Cells());
    }

    /// <summary>Lists the twelve pentagons of a resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>getPentagons</c>.</para>
    /// <para>When to use: When a rule or a test needs the cells that have five neighbors.</para>
    /// <para>Expected outcome: Twelve cells, in the library's order.</para>
    /// </remarks>
    /// <param name="resolution">The resolution, from 0 to 15.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside 0 to 15.</exception>
    public static ImmutableArray<HexCell> Pentagons(int resolution)
    {
        GameLog.Trace("Pentagons at resolution {0}", resolution);
        CheckResolution(resolution);
        return ToCells(H3Index.GetPentagons(resolution));
    }

    /// <summary>Lists the directed edges that leave a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>originToDirectedEdges</c>. A pentagon has only five edges, and the library returns an empty entry for the missing one, which this leaves out.</para>
    /// <para>When to use: When walking the borders of a cell.</para>
    /// <para>Expected outcome: Six edges, or five for a pentagon, in the library's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The cell the edges leave.</param>
    public static ImmutableArray<HexEdge> EdgesFrom(HexCell origin)
    {
        GameLog.Trace("Edges from {0}", origin);
        return [.. origin.Index.OriginToDirectedEdges().Where(edge => edge != H3Index.Invalid).Select(edge => new HexEdge(edge))];
    }

    /// <summary>Finds the two cells an edge joins.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>directedEdgeToCells</c>.</para>
    /// <para>When to use: When an edge needs its ends.</para>
    /// <para>Expected outcome: The origin and the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edge">The edge.</param>
    public static (HexCell Origin, HexCell Destination) EdgeCells(HexEdge edge)
    {
        GameLog.Trace("Cells of edge {0}", edge);
        H3Index index = new(edge.Value);
        return (new HexCell(index.GetDirectedEdgeOrigin()), new HexCell(index.GetDirectedEdgeDestination()));
    }

    /// <summary>Lists the corners of the line an edge draws.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>directedEdgeToBoundary</c>.</para>
    /// <para>When to use: When drawing a border between two cells.</para>
    /// <para>Expected outcome: Two or more vertices, in the library's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edge">The edge.</param>
    public static ImmutableArray<LatLng> EdgeBoundary(HexEdge edge)
    {
        GameLog.Trace("Boundary of edge {0}", edge);
        return ToLatLngs(new H3Index(edge.Value).GetDirectedEdgeBoundaryVertices());
    }

    /// <summary>Lists the cells of a disk without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the distance search call the disk thousands of times without one log line each. Same answer as <see cref="Disk"/>.</para>
    /// <para>When to use: Only from geometry code and movement code that loops.</para>
    /// <para>Expected outcome: The cells in h3-js's order, as <see cref="Disk"/> returns them.</para>
    /// </remarks>
    /// <param name="origin">The center cell.</param>
    /// <param name="distance">The number of steps, zero or more.</param>
    /// <exception cref="ArgumentOutOfRangeException">The distance is negative.</exception>
    internal static ImmutableArray<HexCell> DiskCells(HexCell origin, int distance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distance);
        H3Index[] cells = [.. origin.Index.GridDiskDistances(distance).Select(ringCell => ringCell.Index)];
        if (!Array.Exists(cells, cell => cell.IsPentagon))
        {
            return ToCells(cells);
        }

        var slots = new H3Index[Rings.MaxGridDiskSize(distance)];
        FillSlots(origin.Index, 0, distance, slots, new int[slots.Length]);
        return ToCells(slots.Where(slot => slot != H3Index.Invalid));
    }

    /// <summary>Fills the slots of the C library's hash table for a disk that holds a pentagon.</summary>
    /// <remarks>
    /// <para>Purpose: Repeats the C library's fallback, which stores cells in a table and returns its slots in order, so the order matches h3-js.</para>
    /// <para>When to use: By <see cref="DiskCells"/> only.</para>
    /// <para>Expected outcome: The slots hold every cell within the distance, each once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell being visited.</param>
    /// <param name="depth">The steps from the origin to this cell.</param>
    /// <param name="maxDepth">The largest depth to visit.</param>
    /// <param name="slots">The table of cells.</param>
    /// <param name="depths">The depth at which each slot's cell was stored.</param>
    private static void FillSlots(H3Index cell, int depth, int maxDepth, H3Index[] slots, int[] depths)
    {
        int slot = (int)((ulong)cell % (ulong)slots.Length);
        while (slots[slot] != H3Index.Invalid && slots[slot] != cell)
        {
            slot = (slot + 1) % slots.Length;
        }

        if (slots[slot] == cell && depths[slot] <= depth)
        {
            return;
        }

        slots[slot] = cell;
        depths[slot] = depth;
        if (depth >= maxDepth)
        {
            return;
        }

        foreach (Direction direction in SearchDirections)
        {
            (H3Index neighbor, _) = cell.GetDirectNeighbour(direction, 0);
            if (neighbor != H3Index.Invalid)
            {
                FillSlots(neighbor, depth + 1, maxDepth, slots, depths);
            }
        }
    }

    /// <summary>Checks that a resolution is one H3 has.</summary>
    /// <remarks>
    /// <para>Purpose: h3-js throws for a bad resolution, and the library quietly returns an invalid index, so this restores the throw.</para>
    /// <para>When to use: First in every method that takes a resolution.</para>
    /// <para>Expected outcome: Returns for 0 to 15.</para>
    /// </remarks>
    /// <param name="resolution">The resolution to check.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside 0 to 15.</exception>
    private static void CheckResolution(int resolution)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(resolution);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(resolution, MaxResolution);
    }

    /// <summary>Checks a child resolution against its cell.</summary>
    /// <remarks>
    /// <para>Purpose: A child cannot be coarser than its parent.</para>
    /// <para>When to use: In the child methods.</para>
    /// <para>Expected outcome: Returns when the resolution is the cell's own or finer, up to 15.</para>
    /// </remarks>
    /// <param name="cell">The parent cell.</param>
    /// <param name="resolution">The child resolution.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside the cell's resolution to 15.</exception>
    private static void CheckChildResolution(HexCell cell, int resolution)
    {
        CheckResolution(resolution);
        ArgumentOutOfRangeException.ThrowIfLessThan(resolution, cell.Resolution);
    }

    /// <summary>Wraps library indexes as cells.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the conversion in one place.</para>
    /// <para>When to use: When the library returned valid cell indexes.</para>
    /// <para>Expected outcome: Cells in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="indexes">The indexes.</param>
    private static ImmutableArray<HexCell> ToCells(IEnumerable<H3Index> indexes) =>
        [.. indexes.Select(index => new HexCell(index))];

    /// <summary>Converts library vertices to degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the library's coordinate type from leaking out.</para>
    /// <para>When to use: For boundaries.</para>
    /// <para>Expected outcome: Points in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="vertices">The library vertices.</param>
    private static ImmutableArray<LatLng> ToLatLngs(IEnumerable<H3LatLng> vertices) =>
        [.. vertices.Select(vertex => new LatLng(vertex.LatitudeDegrees, vertex.LongitudeDegrees))];
}
