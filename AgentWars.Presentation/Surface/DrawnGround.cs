namespace AgentWars.Presentation.Surface;

/// <summary>The ground exactly as the mesh draws it, on the CPU.</summary>
/// <remarks>
/// <para>Purpose: The drawn ground is the mesh, not the heightmap. The mesh has fewer vertices than the heightmap has texels, so between vertices the screen shows flat triangles. Picking and token heights use these triangles, so a click or a coin never comes apart from what the player sees. A vertex height is read from the stored heights with bilinear filtering at its texture coordinate, the way the graphics card does it: the texel position is <c>u * columns - 0.5</c>, wrapped or clamped.</para>
/// <para>When to use: Build one for each surface, and change the exaggeration with <see cref="WithExaggeration"/>, which shares the meters.</para>
/// <para>Expected outcome: Heights in world units at any world position. Every grid cell is split along the diagonal from its north-east to its south-west corner, as <see cref="SurfaceMesh"/> says.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DrawnGround
{
    /// <summary>The height of each vertex in meters, row by row.</summary>
    /// <remarks>
    /// <para>Purpose: Shared between exaggerations, so that changing the scale does not read the surface again.</para>
    /// <para>When to use: By every height query.</para>
    /// <para>Expected outcome: <see cref="SurfaceMesh.VertexColumns"/> times <see cref="SurfaceMesh.VertexRows"/> values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly float[] _meters;

    /// <summary>The world units for one meter, after exaggeration.</summary>
    /// <remarks>
    /// <para>Purpose: Turns meters into world heights.</para>
    /// <para>When to use: By every height query.</para>
    /// <para>Expected outcome: Units per meter times the exaggeration.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _scale;

    /// <summary>The lowest and highest vertex, in meters.</summary>
    /// <remarks>
    /// <para>Purpose: The box that rays and the camera need.</para>
    /// <para>When to use: By <see cref="MinHeight"/> and <see cref="MaxHeight"/>.</para>
    /// <para>Expected outcome: Two numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly (float Low, float High) _range;

    /// <summary>Reads every vertex of the mesh from the surface.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the ground at one exaggeration, in parallel by row.</para>
    /// <para>When to use: When a surface is built or loaded.</para>
    /// <para>Expected outcome: A ground ready for queries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="exaggeration">The relief factor.</param>
    public DrawnGround(MapSurface surface, double exaggeration)
    {
        Surface = surface;
        Mesh = new SurfaceMesh(surface.Frame);
        Exaggeration = exaggeration;
        _scale = surface.Frame.UnitsPerMeter * exaggeration;
        _meters = new float[Mesh.VertexColumns * Mesh.VertexRows];
        Parallel.For(0, Mesh.VertexRows, row =>
        {
            for (int column = 0; column < Mesh.VertexColumns; column++)
            {
                _meters[(row * Mesh.VertexColumns) + column] = (float)VertexMeters(surface, Mesh, column, row);
            }
        });
        _range = (_meters.Min(), _meters.Max());
    }

    /// <summary>Shares the meters of another ground at a new exaggeration.</summary>
    /// <remarks>
    /// <para>Purpose: Changes only the scale.</para>
    /// <para>When to use: By <see cref="WithExaggeration"/>.</para>
    /// <para>Expected outcome: A ground that shares the array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The ground to copy.</param>
    /// <param name="exaggeration">The new factor.</param>
    private DrawnGround(DrawnGround source, double exaggeration)
    {
        Surface = source.Surface;
        Mesh = source.Mesh;
        Exaggeration = exaggeration;
        _scale = source.Surface.Frame.UnitsPerMeter * exaggeration;
        _meters = source._meters;
        _range = source._range;
    }

    /// <summary>The surface that the ground was read from.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the frame and the cells.</para>
    /// <para>When to use: By the picker and token placement.</para>
    /// <para>Expected outcome: The surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapSurface Surface { get; }

    /// <summary>The grid of the mesh.</summary>
    /// <remarks>
    /// <para>Purpose: Gives vertex positions.</para>
    /// <para>When to use: By queries and by the Godot mesh.</para>
    /// <para>Expected outcome: The mesh of the surface's frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SurfaceMesh Mesh { get; }

    /// <summary>The relief factor of this ground.</summary>
    /// <remarks>
    /// <para>Purpose: Scales every height.</para>
    /// <para>When to use: For display and tests.</para>
    /// <para>Expected outcome: The factor given at construction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Exaggeration { get; }

    /// <summary>The lowest vertex in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds rays and chunks.</para>
    /// <para>When to use: When boxing the ground.</para>
    /// <para>Expected outcome: Negative below sea level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MinHeight => _range.Low * _scale;

    /// <summary>The highest vertex in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds rays and chunks.</para>
    /// <para>When to use: When boxing the ground.</para>
    /// <para>Expected outcome: The tallest peak, scaled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MaxHeight => _range.High * _scale;

    /// <summary>Gives the same ground at another exaggeration.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the meters and changes only the scale.</para>
    /// <para>When to use: When the player changes the relief setting.</para>
    /// <para>Expected outcome: A new ground that shares its array with this one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exaggeration">The new factor.</param>
    public DrawnGround WithExaggeration(double exaggeration) => new(this, exaggeration);

    /// <summary>Gives the height of one vertex in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the vertex array.</para>
    /// <para>When to use: By queries, rays and the Godot mesh.</para>
    /// <para>Expected outcome: The height, scaled and exaggerated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The vertex column. A column of a wrapping ground may be outside 0 to the mesh columns and wraps.</param>
    /// <param name="row">The vertex row, which is clamped.</param>
    public double VertexHeight(int column, int row)
    {
        int wrappedColumn = Surface.Frame.Wraps ? (((column % Mesh.Columns) + Mesh.Columns) % Mesh.Columns) : Math.Clamp(column, 0, Mesh.Columns);
        int clampedRow = Math.Clamp(row, 0, Mesh.Rows);
        return _meters[(clampedRow * Mesh.VertexColumns) + wrappedColumn] * _scale;
    }

    /// <summary>Gives the lowest and highest vertex in a block of the mesh.</summary>
    /// <remarks>
    /// <para>Purpose: The raised height range of a chunk, for its culling box.</para>
    /// <para>When to use: When a chunk sets its custom box, and again after the exaggeration changes.</para>
    /// <para>Expected outcome: Heights in world units, with the low value no greater than the high one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="firstColumn">The first vertex column.</param>
    /// <param name="lastColumn">The last vertex column, included.</param>
    /// <param name="firstRow">The first vertex row.</param>
    /// <param name="lastRow">The last vertex row, included.</param>
    public (double Low, double High) HeightRange(int firstColumn, int lastColumn, int firstRow, int lastRow)
    {
        float low = float.MaxValue;
        float high = float.MinValue;
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                float meters = _meters[(row * Mesh.VertexColumns) + column];
                low = Math.Min(low, meters);
                high = Math.Max(high, meters);
            }
        }

        return (low * _scale, high * _scale);
    }

    /// <summary>Gives the height of the drawn triangles at a world position.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the grid cell and the triangle of its diagonal split, and interpolates. A wrapping ground accepts any X. Beyond another ground's edge, the nearest edge is used.</para>
    /// <para>When to use: For tokens, trees and routes.</para>
    /// <para>Expected outcome: The height in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world X.</param>
    /// <param name="z">The world Z.</param>
    public double HeightAt(double x, double z)
    {
        double gx = ((x / Mesh.WorldWidth) + 0.5) * Mesh.Columns;
        double gz = Math.Clamp(((z / Mesh.WorldDepth) + 0.5) * Mesh.Rows, 0.0, Mesh.Rows);
        if (!Surface.Frame.Wraps)
        {
            gx = Math.Clamp(gx, 0.0, Mesh.Columns);
        }

        int column = (int)Math.Floor(gx);
        int row = Math.Min((int)Math.Floor(gz), Mesh.Rows - 1);
        if (!Surface.Frame.Wraps)
        {
            column = Math.Min(column, Mesh.Columns - 1);
        }

        double fx = gx - column;
        double fz = gz - row;
        double northWest = VertexHeight(column, row);
        double northEast = VertexHeight(column + 1, row);
        double southWest = VertexHeight(column, row + 1);
        if (fx + fz <= 1.0)
        {
            return northWest + (fx * (northEast - northWest)) + (fz * (southWest - northWest));
        }

        double southEast = VertexHeight(column + 1, row + 1);
        return southEast + ((1.0 - fx) * (southWest - southEast)) + ((1.0 - fz) * (northEast - southEast));
    }

    /// <summary>Gives the highest ground within a circle.</summary>
    /// <remarks>
    /// <para>Purpose: A sample piece of the map proof hovers above the highest ground under it, so that relief cannot hide it. This is the highest vertex inside the circle, or <see cref="HeightAt"/> the center when that is higher.</para>
    /// <para>When to use: For the proof's sample pieces.</para>
    /// <para>Expected outcome: The height in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world X of the circle's center.</param>
    /// <param name="z">The world Z of the circle's center.</param>
    /// <param name="radius">The radius in world units.</param>
    public double HighestWithin(double x, double z, double radius)
    {
        double best = HeightAt(x, z);
        double cellWidth = Mesh.WorldWidth / Mesh.Columns;
        double cellDepth = Mesh.WorldDepth / Mesh.Rows;
        double gx = ((x / Mesh.WorldWidth) + 0.5) * Mesh.Columns;
        double gz = ((z / Mesh.WorldDepth) + 0.5) * Mesh.Rows;
        int firstColumn = (int)Math.Ceiling(gx - (radius / cellWidth));
        int lastColumn = (int)Math.Floor(gx + (radius / cellWidth));
        int firstRow = Math.Max((int)Math.Ceiling(gz - (radius / cellDepth)), 0);
        int lastRow = Math.Min((int)Math.Floor(gz + (radius / cellDepth)), Mesh.Rows);
        for (int row = firstRow; row <= lastRow; row++)
        {
            double dz = (row - gz) * cellDepth;
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                double dx = (column - gx) * cellWidth;
                if ((dx * dx) + (dz * dz) <= radius * radius)
                {
                    best = Math.Max(best, VertexHeight(column, row));
                }
            }
        }

        return best;
    }

    /// <summary>Reads one vertex's meters with bilinear filtering at its texture coordinate.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the vertex shader: the texel position is <c>u * columns - 0.5</c>, wrapped in X on a wrapping frame and clamped otherwise, and always clamped in Y.</para>
    /// <para>When to use: While reading the mesh.</para>
    /// <para>Expected outcome: Meters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="mesh">The mesh.</param>
    /// <param name="vertexColumn">The vertex column.</param>
    /// <param name="vertexRow">The vertex row.</param>
    private static double VertexMeters(MapSurface surface, SurfaceMesh mesh, int vertexColumn, int vertexRow)
    {
        SurfaceFrame frame = surface.Frame;
        double tx = ((double)vertexColumn / mesh.Columns * frame.Columns) - 0.5;
        double ty = ((double)vertexRow / mesh.Rows * frame.Rows) - 0.5;
        int x0 = (int)Math.Floor(tx);
        int y0 = (int)Math.Floor(ty);
        double fx = tx - x0;
        double fy = ty - y0;
        double top = Mix(Texel(surface, x0, y0), Texel(surface, x0 + 1, y0), fx);
        double bottom = Mix(Texel(surface, x0, y0 + 1), Texel(surface, x0 + 1, y0 + 1), fx);
        return Mix(top, bottom, fy) - MapSurface.HeightOffset;
    }

    /// <summary>Gives one stored height with wrapping or clamping.</summary>
    /// <remarks>
    /// <para>Purpose: The edge rule of the sampler.</para>
    /// <para>When to use: By <see cref="VertexMeters"/>.</para>
    /// <para>Expected outcome: The stored value, meters plus the offset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="column">The texel column, which may be outside the frame.</param>
    /// <param name="row">The texel row, which may be outside the frame.</param>
    private static double Texel(MapSurface surface, int column, int row)
    {
        SurfaceFrame frame = surface.Frame;
        int wrapped = frame.Wraps ? ((column % frame.Columns) + frame.Columns) % frame.Columns : Math.Clamp(column, 0, frame.Columns - 1);
        return surface.Heights.Span[(Math.Clamp(row, 0, frame.Rows - 1) * frame.Columns) + wrapped];
    }

    /// <summary>Interpolates between two numbers.</summary>
    /// <remarks>
    /// <para>Purpose: Linear mix.</para>
    /// <para>When to use: By <see cref="VertexMeters"/>.</para>
    /// <para>Expected outcome: <paramref name="a"/> at 0 and <paramref name="b"/> at 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <param name="t">The fraction.</param>
    private static double Mix(double a, double b, double t) => a + ((b - a) * t);
}
