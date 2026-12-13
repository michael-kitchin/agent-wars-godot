namespace AgentWars.Presentation.Surface;

/// <summary>Finds where a ray meets the drawn ground.</summary>
/// <remarks>
/// <para>Purpose: Steps through the grid cells that the ray passes over, in order (the Amanatides and Woo grid walk), and tests both triangles of each cell exactly, so a thin ridge cannot be jumped over as it can with fixed steps. It starts where the ray enters the box that holds the ground and stops where it leaves it. On a wrapping ground the column wraps, and a ray crosses at most one world width.</para>
/// <para>When to use: For picking and for the visibility of tokens.</para>
/// <para>Expected outcome: The nearest hit, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundRay
{
    /// <summary>The slack in triangle tests, so that a ray through a shared edge or vertex is not lost.</summary>
    /// <remarks>
    /// <para>Purpose: Rays that pass exactly through a vertex hit both triangles.</para>
    /// <para>When to use: By <see cref="TriangleDistance"/>.</para>
    /// <para>Expected outcome: 1e-9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Tolerance = 1e-9;

    /// <summary>Casts a ray at the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the grid walk described above.</para>
    /// <para>When to use: Once for each pick or visibility test.</para>
    /// <para>Expected outcome: The first hit along the ray, or null when it misses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="ray">The ray, in world space.</param>
    public static GroundHit? Cast(DrawnGround ground, GroundRayStart ray)
    {
        SurfaceMesh mesh = ground.Mesh;
        bool wraps = ground.Surface.Frame.Wraps;
        double length = Math.Sqrt((ray.DirectionX * ray.DirectionX) + (ray.DirectionY * ray.DirectionY) + (ray.DirectionZ * ray.DirectionZ));
        if (length < 1e-12)
        {
            return null;
        }

        double dx = ray.DirectionX / length;
        double dy = ray.DirectionY / length;
        double dz = ray.DirectionZ / length;
        double halfWidth = mesh.WorldWidth / 2.0;
        double halfDepth = mesh.WorldDepth / 2.0;
        double start = 0.0;
        double end = double.PositiveInfinity;
        if (!Slab(ray.OriginZ, dz, -halfDepth, halfDepth, ref start, ref end)
            || !Slab(ray.OriginY, dy, ground.MinHeight - 1e-6, ground.MaxHeight + 1e-6, ref start, ref end)
            || (!wraps && !Slab(ray.OriginX, dx, -halfWidth, halfWidth, ref start, ref end)))
        {
            return null;
        }

        if (wraps && Math.Abs(dx) > 1e-12)
        {
            end = Math.Min(end, start + (mesh.WorldWidth / Math.Abs(dx)));
        }

        double cellWidth = mesh.WorldWidth / mesh.Columns;
        double cellDepth = mesh.WorldDepth / mesh.Rows;
        double px = ray.OriginX + (dx * start);
        double pz = ray.OriginZ + (dz * start);
        int column = (int)Math.Floor((px + halfWidth) / cellWidth);
        int row = Math.Clamp((int)Math.Floor((pz + halfDepth) / cellDepth), 0, mesh.Rows - 1);
        if (!wraps)
        {
            column = Math.Clamp(column, 0, mesh.Columns - 1);
        }

        int stepX = dx > 0 ? 1 : -1;
        int stepZ = dz > 0 ? 1 : -1;
        double nextX = Math.Abs(dx) < 1e-12 ? double.PositiveInfinity : (((column + (stepX > 0 ? 1 : 0)) * cellWidth) - halfWidth - ray.OriginX) / dx;
        double nextZ = Math.Abs(dz) < 1e-12 ? double.PositiveInfinity : (((row + (stepZ > 0 ? 1 : 0)) * cellDepth) - halfDepth - ray.OriginZ) / dz;
        double deltaX = Math.Abs(dx) < 1e-12 ? double.PositiveInfinity : cellWidth / Math.Abs(dx);
        double deltaZ = Math.Abs(dz) < 1e-12 ? double.PositiveInfinity : cellDepth / Math.Abs(dz);
        while (true)
        {
            double? hit = CellHit(ground, (column, row), (ray.OriginX, ray.OriginY, ray.OriginZ), (dx, dy, dz));
            if (hit is double distance)
            {
                return new GroundHit(ray.OriginX + (dx * distance), ray.OriginY + (dy * distance), ray.OriginZ + (dz * distance), distance);
            }

            double exit = Math.Min(nextX, nextZ);
            if (exit > end)
            {
                return null;
            }

            if (nextX < nextZ)
            {
                column += stepX;
                nextX += deltaX;
            }
            else
            {
                row += stepZ;
                nextZ += deltaZ;
            }

            if (row < 0 || row >= mesh.Rows || (!wraps && (column < 0 || column >= mesh.Columns)))
            {
                return null;
            }
        }
    }

    /// <summary>Clips the ray's parameter range to a slab on one axis.</summary>
    /// <remarks>
    /// <para>Purpose: Finds where the ray is between two planes.</para>
    /// <para>When to use: By <see cref="Cast"/>, for each axis.</para>
    /// <para>Expected outcome: False when the ray never lies between the planes in its range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The ray's start on the axis.</param>
    /// <param name="direction">The ray's direction on the axis.</param>
    /// <param name="low">The lower plane.</param>
    /// <param name="high">The upper plane.</param>
    /// <param name="start">The range's start, which may increase.</param>
    /// <param name="end">The range's end, which may decrease.</param>
    private static bool Slab(double origin, double direction, double low, double high, ref double start, ref double end)
    {
        if (Math.Abs(direction) < 1e-12)
        {
            return origin >= low && origin <= high;
        }

        double a = (low - origin) / direction;
        double b = (high - origin) / direction;
        start = Math.Max(start, Math.Min(a, b));
        end = Math.Min(end, Math.Max(a, b));
        return start <= end;
    }

    /// <summary>Tests the two triangles of one grid cell.</summary>
    /// <remarks>
    /// <para>Purpose: The triangles are north-west, north-east, south-west and north-east, south-east, south-west, the split of <see cref="SurfaceMesh"/>.</para>
    /// <para>When to use: By <see cref="Cast"/> for each cell on the ray's path.</para>
    /// <para>Expected outcome: The nearest hit distance, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="cell">The grid cell's column, which may be outside the mesh on a wrapping ground, and row.</param>
    /// <param name="origin">The ray's start.</param>
    /// <param name="direction">The ray's unit direction.</param>
    private static double? CellHit(DrawnGround ground, (int Column, int Row) cell, (double X, double Y, double Z) origin, (double X, double Y, double Z) direction)
    {
        SurfaceMesh mesh = ground.Mesh;
        double west = mesh.XAt(cell.Column);
        double east = mesh.XAt(cell.Column + 1);
        double north = mesh.ZAt(cell.Row);
        double south = mesh.ZAt(cell.Row + 1);
        (double, double, double) northWest = (west, ground.VertexHeight(cell.Column, cell.Row), north);
        (double, double, double) northEast = (east, ground.VertexHeight(cell.Column + 1, cell.Row), north);
        (double, double, double) southWest = (west, ground.VertexHeight(cell.Column, cell.Row + 1), south);
        (double, double, double) southEast = (east, ground.VertexHeight(cell.Column + 1, cell.Row + 1), south);
        double? first = TriangleDistance(northWest, northEast, southWest, origin, direction);
        double? second = TriangleDistance(northEast, southEast, southWest, origin, direction);
        return first is null ? second : second is null ? first : Math.Min(first.Value, second.Value);
    }

    /// <summary>Tests one ray against one triangle exactly.</summary>
    /// <remarks>
    /// <para>Purpose: The Möller and Trumbore test, in double precision, with a slack of 1e-9 at the edges.</para>
    /// <para>When to use: By <see cref="CellHit"/>.</para>
    /// <para>Expected outcome: The distance along the ray, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    /// <param name="origin">The ray's start.</param>
    /// <param name="direction">The ray's unit direction.</param>
    private static double? TriangleDistance((double X, double Y, double Z) a, (double X, double Y, double Z) b, (double X, double Y, double Z) c, (double X, double Y, double Z) origin, (double X, double Y, double Z) direction)
    {
        (double X, double Y, double Z) edge1 = (b.X - a.X, b.Y - a.Y, b.Z - a.Z);
        (double X, double Y, double Z) edge2 = (c.X - a.X, c.Y - a.Y, c.Z - a.Z);
        (double X, double Y, double Z) p = Cross(direction, edge2);
        double determinant = Dot(edge1, p);
        if (Math.Abs(determinant) < 1e-14)
        {
            return null;
        }

        double inverse = 1.0 / determinant;
        (double X, double Y, double Z) toOrigin = (origin.X - a.X, origin.Y - a.Y, origin.Z - a.Z);
        double u = Dot(toOrigin, p) * inverse;
        if (u < -Tolerance || u > 1.0 + Tolerance)
        {
            return null;
        }

        (double X, double Y, double Z) q = Cross(toOrigin, edge1);
        double v = Dot(direction, q) * inverse;
        if (v < -Tolerance || u + v > 1.0 + Tolerance)
        {
            return null;
        }

        double distance = Dot(edge2, q) * inverse;
        return distance >= 0 ? distance : null;
    }

    /// <summary>Gives the cross product of two vectors.</summary>
    /// <remarks>
    /// <para>Purpose: Helper of the triangle test.</para>
    /// <para>When to use: By <see cref="TriangleDistance"/>.</para>
    /// <para>Expected outcome: A vector perpendicular to both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
        ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    /// <summary>Gives the dot product of two vectors.</summary>
    /// <remarks>
    /// <para>Purpose: Helper of the triangle test.</para>
    /// <para>When to use: By <see cref="TriangleDistance"/>.</para>
    /// <para>Expected outcome: The scalar product.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first vector.</param>
    /// <param name="b">The second vector.</param>
    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
