namespace AgentWars.Presentation.Surface;

/// <summary>The grid of vertices that draws a frame's ground.</summary>
/// <remarks>
/// <para>Purpose: Both the ground on the CPU and the mesh in Godot take their numbers from here, so a click and a coin agree with what is drawn. The columns are the smaller of 2,048 and the frame's columns, rounded down to a multiple of 16. The rows keep the grid cells as square as possible, also in a multiple of 16. The mesh is split into 16 by 16 chunks.</para>
/// <para>When to use: When laying out a mesh, and when reading a drawn ground.</para>
/// <para>Expected outcome: An immutable description of the grid.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SurfaceMesh
{
    /// <summary>The most mesh columns.</summary>
    /// <remarks>
    /// <para>Purpose: A plain grid of this size was fast enough on the target card.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: 2,048.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxColumns = 2048;

    /// <summary>The chunks along each side.</summary>
    /// <remarks>
    /// <para>Purpose: Each chunk is its own mesh, so the camera can cull it.</para>
    /// <para>When to use: When splitting the mesh.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Chunks = 16;

    /// <summary>Works out the grid of a frame.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rule above.</para>
    /// <para>When to use: Once for each frame.</para>
    /// <para>Expected outcome: Mesh columns and rows that are multiples of 16, at least 16 each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    public SurfaceMesh(SurfaceFrame frame)
    {
        Columns = Math.Max(Chunks, Math.Min(MaxColumns, frame.Columns) / Chunks * Chunks);
        double squareRows = Columns * (double)frame.Rows / frame.Columns;
        Rows = Math.Max(Chunks, (int)Math.Round(squareRows / Chunks) * Chunks);
        WorldWidth = frame.WorldWidth;
        WorldDepth = frame.WorldDepth;
    }

    /// <summary>The grid cells across.</summary>
    /// <remarks>
    /// <para>Purpose: The vertices across are one more.</para>
    /// <para>When to use: When indexing vertices.</para>
    /// <para>Expected outcome: A multiple of 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Columns { get; }

    /// <summary>The grid cells down.</summary>
    /// <remarks>
    /// <para>Purpose: The vertices down are one more.</para>
    /// <para>When to use: When indexing vertices.</para>
    /// <para>Expected outcome: A multiple of 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Rows { get; }

    /// <summary>The ground's width in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Places vertices.</para>
    /// <para>When to use: When converting a vertex to a world position.</para>
    /// <para>Expected outcome: The frame's world width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double WorldWidth { get; }

    /// <summary>The ground's depth in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Places vertices.</para>
    /// <para>When to use: When converting a vertex to a world position.</para>
    /// <para>Expected outcome: The frame's world depth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double WorldDepth { get; }

    /// <summary>The vertices across.</summary>
    /// <remarks>
    /// <para>Purpose: The stride of the vertex array.</para>
    /// <para>When to use: When indexing vertices.</para>
    /// <para>Expected outcome: <see cref="Columns"/> plus 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int VertexColumns => Columns + 1;

    /// <summary>The vertices down.</summary>
    /// <remarks>
    /// <para>Purpose: The rows of the vertex array.</para>
    /// <para>When to use: When indexing vertices.</para>
    /// <para>Expected outcome: <see cref="Rows"/> plus 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int VertexRows => Rows + 1;

    /// <summary>Gives the world X of a vertex column.</summary>
    /// <remarks>
    /// <para>Purpose: World X runs east from the west edge of the ground, with 0 at its middle.</para>
    /// <para>When to use: When placing a vertex or finding a cell.</para>
    /// <para>Expected outcome: Negative at the west edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="vertexColumn">The vertex column, from 0 to <see cref="Columns"/>.</param>
    public double XAt(double vertexColumn) => ((vertexColumn / Columns) - 0.5) * WorldWidth;

    /// <summary>Gives the world Z of a vertex row.</summary>
    /// <remarks>
    /// <para>Purpose: World Z runs south from the north edge of the ground, with 0 at its middle.</para>
    /// <para>When to use: When placing a vertex or finding a cell.</para>
    /// <para>Expected outcome: Negative at the north edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="vertexRow">The vertex row, from 0 to <see cref="Rows"/>.</param>
    public double ZAt(double vertexRow) => ((vertexRow / Rows) - 0.5) * WorldDepth;

    /// <summary>Gives the six vertex indexes of the two triangles of a grid cell.</summary>
    /// <remarks>
    /// <para>Purpose: Every grid cell is split along the same diagonal, from its north-east corner to its south-west corner. The triangles are north-west, north-east, south-west and north-east, south-east, south-west, which are clockwise seen from above, the front face in Godot. The CPU ground uses the same split.</para>
    /// <para>When to use: When building an index buffer.</para>
    /// <para>Expected outcome: Six indexes into a vertex array that is <see cref="VertexColumns"/> wide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cellColumn">The grid cell column.</param>
    /// <param name="cellRow">The grid cell row.</param>
    public (int, int, int, int, int, int) TriangleIndices(int cellColumn, int cellRow) => Triangles((cellRow * VertexColumns) + cellColumn, VertexColumns);

    /// <summary>Gives the six vertex indexes of a grid cell from its north-west vertex and the row stride.</summary>
    /// <remarks>
    /// <para>Purpose: The split rule for any vertex array, such as the one of a single chunk of the mesh, whose stride is smaller than the whole mesh's.</para>
    /// <para>When to use: When a chunk builds its own index buffer.</para>
    /// <para>Expected outcome: The same triangles as <see cref="TriangleIndices"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="northWest">The index of the cell's north-west vertex.</param>
    /// <param name="stride">The number of vertices in a row of the array.</param>
    public static (int, int, int, int, int, int) Triangles(int northWest, int stride)
    {
        int northEast = northWest + 1;
        int southWest = northWest + stride;
        int southEast = southWest + 1;
        return (northWest, northEast, southWest, northEast, southEast, southWest);
    }
}
