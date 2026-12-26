using System.Collections.Immutable;

namespace AgentWars.Presentation.Splash;

/// <summary>The triangles of a hexagonal ring, as plain numbers.</summary>
/// <remarks>
/// <para>Purpose: The splash logo's ring without the engine, so its shape and winding are tested.</para>
/// <para>When to use: Returned by <see cref="HexRingGeometry.Build"/>.</para>
/// <para>Expected outcome: One normal for each vertex, and three indices for each triangle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Vertices">The corners.</param>
/// <param name="Normals">The outward direction of each corner's face, of length 1.</param>
/// <param name="Indices">The triangles, wound clockwise seen from the side the normal points to.</param>
public sealed record HexRingMesh(
    ImmutableArray<(double X, double Y, double Z)> Vertices,
    ImmutableArray<(double X, double Y, double Z)> Normals,
    ImmutableArray<int> Indices);

/// <summary>Computes the ring around the splash logo: a pointy-top hexagonal prism with a hexagonal hole.</summary>
/// <remarks>
/// <para>Purpose: Each side gives a front, a back, an outer and an inner face and a bevel on each front edge, each flat-shaded with its own corners.</para>
/// <para>When to use: When the logo is built.</para>
/// <para>Expected outcome: A closed ring centered on the origin, facing +Z.</para>
/// <para>Exceptions: <see cref="Build"/> refuses values that make no ring.</para>
/// </remarks>
public static class HexRingGeometry
{
    /// <summary>The number of sides of the ring.</summary>
    private const int Sides = 6;

    /// <summary>The angle in degrees of the first corner, straight up.</summary>
    private const double FirstCorner = 90.0;

    /// <summary>Builds the ring.</summary>
    /// <remarks>
    /// <para>Purpose: Turns four sizes into the vertices, normals and indices of the ring.</para>
    /// <para>When to use: When the logo is built.</para>
    /// <para>Expected outcome: 144 vertices and 216 indices, six quads a side. The front faces are clockwise, which is Godot's front.
    /// A chamfer of 0 gives a flat-cut prism, with bevels that have no size.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when a size is 0 or less or the chamfer is below 0, when the band reaches the
    /// middle, or when the chamfer leaves no front face or no wall.</para>
    /// </remarks>
    /// <param name="outerRadius">The distance from the middle to an outer corner.</param>
    /// <param name="bandWidth">The distance between the outer and the inner edge.</param>
    /// <param name="depth">The thickness along Z.</param>
    /// <param name="chamfer">The width of each front bevel in the ring's plane, and its depth along Z, which makes it 45°.</param>
    /// <returns>The ring.</returns>
    public static HexRingMesh Build(double outerRadius, double bandWidth, double depth, double chamfer)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outerRadius);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bandWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        double apothemShare = Math.Sqrt(3.0) / 2.0;
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(bandWidth, outerRadius * apothemShare);
        ArgumentOutOfRangeException.ThrowIfNegative(chamfer);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(2.0 * chamfer, bandWidth, nameof(chamfer));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chamfer, depth);

        double innerRadius = outerRadius - (bandWidth / apothemShare);
        double half = depth / 2.0;
        double shoulder = half - chamfer;
        double frontOuter = outerRadius - CornerShift(chamfer);
        double frontInner = innerRadius + CornerShift(chamfer);
        double lean = Math.Sqrt(0.5);
        var vertices = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();
        var normals = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();
        var indices = ImmutableArray.CreateBuilder<int>();

        // The corners are given counter-clockwise seen from the face's side, and the triangles turn them clockwise.
        void AddFace((double X, double Y, double Z) normal, params (double X, double Y, double Z)[] corners)
        {
            int first = vertices.Count;
            vertices.AddRange(corners);
            for (int corner = 0; corner < corners.Length; corner++)
            {
                normals.Add(normal);
            }

            indices.AddRange(first, first + 2, first + 1, first, first + 3, first + 2);
        }

        for (int side = 0; side < Sides; side++)
        {
            double from = FirstCorner + (side * 360.0 / Sides);
            double to = from + (360.0 / Sides);
            double middle = (from + to) / 2.0;
            (double X, double Y, double Z) outward = At(1.0, middle, 0.0);
            (double X, double Y, double Z) inward = (-outward.X, -outward.Y, 0.0);
            AddFace((0.0, 0.0, 1.0), At(frontOuter, from, half), At(frontOuter, to, half), At(frontInner, to, half), At(frontInner, from, half));
            AddFace((outward.X * lean, outward.Y * lean, lean), At(outerRadius, from, shoulder), At(outerRadius, to, shoulder), At(frontOuter, to, half), At(frontOuter, from, half));
            AddFace((inward.X * lean, inward.Y * lean, lean), At(frontInner, from, half), At(frontInner, to, half), At(innerRadius, to, shoulder), At(innerRadius, from, shoulder));
            AddFace((0.0, 0.0, -1.0), At(outerRadius, to, -half), At(outerRadius, from, -half), At(innerRadius, from, -half), At(innerRadius, to, -half));
            AddFace(outward, At(outerRadius, from, shoulder), At(outerRadius, from, -half), At(outerRadius, to, -half), At(outerRadius, to, shoulder));
            AddFace(inward, At(innerRadius, from, shoulder), At(innerRadius, to, shoulder), At(innerRadius, to, -half), At(innerRadius, from, -half));
        }

        return new HexRingMesh(vertices.ToImmutable(), normals.ToImmutable(), indices.ToImmutable());
    }

    /// <summary>Gets how far a corner's radius moves when the hexagon's edges move by a distance.</summary>
    /// <remarks>
    /// <para>Purpose: A bevel's width is measured square to an edge, and a corner lies farther from the edge's middle line than that.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The distance divided by cos 30°.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edgeShift">The distance the edges move, square to themselves.</param>
    /// <returns>The distance the corners move along their radius.</returns>
    private static double CornerShift(double edgeShift) => edgeShift / Math.Cos(Math.PI / Sides);

    /// <summary>Gets the point at a distance and an angle from the Z axis.</summary>
    /// <remarks>
    /// <para>Purpose: The corners of the ring.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A point at height <paramref name="z"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The distance from the axis.</param>
    /// <param name="degrees">The angle, counter-clockwise from +X.</param>
    /// <param name="z">The height.</param>
    /// <returns>The point.</returns>
    private static (double X, double Y, double Z) At(double radius, double degrees, double z)
    {
        double angle = degrees * Math.PI / 180.0;
        return (radius * Math.Cos(angle), radius * Math.Sin(angle), z);
    }
}
