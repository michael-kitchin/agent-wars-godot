using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>One edge of a hex as a line seen from the hex's middle.</summary>
/// <remarks>
/// <para>Purpose: The border glow measures how far a pixel is from an edge of its hex.</para>
/// <para>When to use: Read from <see cref="CellEdgeTable.Edge"/>.</para>
/// <para>Expected outcome: A point p, in world units from the hex's middle, is <see cref="Distance"/> minus the dot product of the normal and p inside the line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="NormalX">The east part of the unit normal that points out of the hex.</param>
/// <param name="NormalZ">The south part of that normal.</param>
/// <param name="Distance">The line's distance from the hex's middle, in world units.</param>
/// <param name="Neighbor">The number of the cell across the edge, or -1 when that cell is not on the map.</param>
public readonly record struct CellEdge(double NormalX, double NormalZ, double Distance, int Neighbor);

/// <summary>The edges of every hex of a surface, for the shader that draws along them.</summary>
/// <remarks>
/// <para>Purpose: Cell numbers count from 1 in the order of the surface's cells, as the shader's cell textures do. Each hex has six edges, or five for a pentagon.</para>
/// <para>When to use: <see cref="Build"/> once for a map, then <see cref="Encode"/> for the texture and <see cref="Edge"/> for the game code.</para>
/// <para>Expected outcome: An immutable table.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CellEdgeTable
{
    /// <summary>The rows of the encoded texture, one for each edge a hex can have.</summary>
    public const int Rows = 6;

    /// <summary>The edges of each cell, in cell order.</summary>
    /// <remarks>
    /// <para>Purpose: The table's contents.</para>
    /// <para>When to use: Read through <see cref="Edge"/> and <see cref="EdgeCount"/>.</para>
    /// <para>Expected outcome: Six edges for a hex and five for a pentagon. Cell number n is at n - 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableArray<ImmutableArray<CellEdge>> _edges;

    /// <summary>Keeps a finished table.</summary>
    /// <remarks>
    /// <para>Purpose: Only <see cref="Build"/> makes one.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells in cell order.</param>
    /// <param name="edges">The edges of each of those cells.</param>
    private CellEdgeTable(ImmutableArray<HexCell> cells, ImmutableArray<ImmutableArray<CellEdge>> edges)
    {
        Cells = cells;
        _edges = edges;
    }

    /// <summary>The cells in cell order, so that cell number n is <c>Cells[n - 1]</c>.</summary>
    public ImmutableArray<HexCell> Cells { get; }

    /// <summary>Gives the edges of a cell.</summary>
    /// <param name="number">The cell's number, from 1.</param>
    public int EdgeCount(int number) => _edges[number - 1].Length;

    /// <summary>Gives one edge of a cell, in the order of <see cref="HexGrid.EdgesFrom"/>.</summary>
    /// <param name="number">The cell's number, from 1.</param>
    /// <param name="edge">The edge, from 0.</param>
    public CellEdge Edge(int number, int edge) => _edges[number - 1][edge];

    /// <summary>Works out the edges of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: A line runs from the first corner to the last of the edge's boundary. On a wrapping map both corners are brought to the middle's side of the world first, so a hex across the 180th meridian has a short edge.</para>
    /// <para>When to use: Once for a map.</para>
    /// <para>Expected outcome: The table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="cells">The cells in cell order.</param>
    public static CellEdgeTable Build(SurfaceFrame frame, ImmutableArray<HexCell> cells)
    {
        var numbers = new Dictionary<HexCell, int>(cells.Length);
        for (int index = 0; index < cells.Length; index++)
        {
            numbers[cells[index]] = index + 1;
        }

        var all = ImmutableArray.CreateBuilder<ImmutableArray<CellEdge>>(cells.Length);
        foreach (HexCell cell in cells)
        {
            WorldPoint middle = frame.WorldAt(HexGrid.Center(cell));
            all.Add([.. HexGrid.EdgesFrom(cell).Select(edge => LineOf(frame, middle, edge, numbers))]);
        }

        return new CellEdgeTable(cells, all.MoveToImmutable());
    }

    /// <summary>Gives the floats of the shader's <c>glow_edges</c> texture.</summary>
    /// <remarks>
    /// <para>Purpose: RGBA32F texels of the normal, the distance and a zero, with a column for each cell number, column 0 for the ground off the map, and <see cref="Rows"/> rows.</para>
    /// <para>When to use: When the texture is made.</para>
    /// <para>Expected outcome: <c>(Cells.Length + 1) * Rows * 4</c> floats, row after row. A missing sixth edge of a pentagon is all zeros.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float[] Encode()
    {
        int width = Cells.Length + 1;
        float[] table = new float[width * Rows * 4];
        for (int number = 1; number < width; number++)
        {
            for (int edge = 0; edge < EdgeCount(number); edge++)
            {
                CellEdge line = Edge(number, edge);
                int at = ((edge * width) + number) * 4;
                table[at] = (float)line.NormalX;
                table[at + 1] = (float)line.NormalZ;
                table[at + 2] = (float)line.Distance;
            }
        }

        return table;
    }

    /// <summary>Gives one edge as a line seen from the middle of its hex.</summary>
    /// <remarks>
    /// <para>Purpose: The shader needs a normal and a distance, and not two corners.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A unit normal that points out of the hex, with a distance of 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="middle">The middle of the hex in world units.</param>
    /// <param name="edge">The edge.</param>
    /// <param name="numbers">The number of each cell on the map.</param>
    private static CellEdge LineOf(SurfaceFrame frame, WorldPoint middle, HexEdge edge, Dictionary<HexCell, int> numbers)
    {
        ImmutableArray<LatLng> corners = HexGrid.EdgeBoundary(edge);
        (double ax, double az) = FromMiddle(frame, middle, corners[0]);
        (double bx, double bz) = FromMiddle(frame, middle, corners[^1]);
        double length = Math.Sqrt(((bx - ax) * (bx - ax)) + ((bz - az) * (bz - az)));
        double nx = (bz - az) / length;
        double nz = (ax - bx) / length;
        double distance = (nx * ax) + (nz * az);
        if (distance < 0.0)
        {
            (nx, nz, distance) = (-nx, -nz, -distance);
        }

        return new CellEdge(nx, nz, distance, numbers.GetValueOrDefault(HexGrid.EdgeCells(edge).Destination, -1));
    }

    /// <summary>Gives the place of a corner from the middle of its hex.</summary>
    /// <remarks>
    /// <para>Purpose: On a map that wraps, a corner can lie on the other side of the world from the middle.</para>
    /// <para>When to use: By <see cref="LineOf"/>.</para>
    /// <para>Expected outcome: World units east and south of the middle, by the short way round.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="middle">The middle of the hex in world units.</param>
    /// <param name="corner">The corner.</param>
    private static (double X, double Z) FromMiddle(SurfaceFrame frame, WorldPoint middle, LatLng corner)
    {
        WorldPoint at = frame.WorldAt(corner);
        double x = at.X - middle.X;
        if (frame.Wraps)
        {
            x -= Math.Round(x / frame.WorldWidth) * frame.WorldWidth;
        }

        return (x, at.Z - middle.Z);
    }
}
