using System.Collections.Immutable;
using AgentWars.Presentation.Surface;
using NetTopologySuite.Geometries;
using NetTopologySuite.Triangulate.Polygon;

namespace AgentWars.Presentation.Symbols;

/// <summary>Raises a symbol's filled region into a mesh on the coin.</summary>
/// <remarks>
/// <para>Purpose: The top face is the region's triangles at <see cref="Height"/>. Coins face the camera exactly, so straight sides would never show. Like the coin's crescent edge (<see cref="CoinEdge"/>), the sides are swept: each ring of the region goes from its top copy to a bottom copy at height <see cref="BottomHeight"/> moved by <see cref="Sweep"/> along +Z, which is down the picture. That puts a lit band under every shape, which reads as raised.</para>
/// <para>When to use: By <see cref="UnitSymbols"/>.</para>
/// <para>Expected outcome: A mesh inside the <see cref="Size"/> square, widened by <see cref="Sweep"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SymbolRelief
{
    /// <summary>The height of the top face above the coin's face, in the coin's local units.</summary>
    public const double Height = 0.10;

    /// <summary>The height of the sides' bottom edge, so the mesh never sinks into the face.</summary>
    public const double BottomHeight = 0.005;

    /// <summary>How far the bottom edge is moved along +Z.</summary>
    public const double Sweep = 0.08;

    /// <summary>The size of the square that the view box maps to: the flat picture's size, a quarter smaller than the 1.8 radii before, at the owner's request.</summary>
    public const double Size = TokenPlacement.Radius * 1.35;

    /// <summary>How much darker the sides are drawn than before: the same share as the edges of the map's 3D models, at the owner's request.</summary>
    public const double SideDarkening = 0.5;

    /// <summary>The darkest shade of a side.</summary>
    public const double SideBase = 0.55 * SideDarkening;

    /// <summary>How much a side facing the light adds to its shade.</summary>
    public const double SideLight = 0.30 * SideDarkening;

    /// <summary>The direction toward the light in the coin's plane, toward the upper left of the picture.</summary>
    public static readonly (double X, double Z) Light = (-0.6, -0.8);

    /// <summary>Builds the mesh of a symbol.</summary>
    /// <remarks>
    /// <para>Purpose: A mirrored symbol is extruded from the mirrored outline, so its side shades still come from the light at the upper left, as the plain symbol's do.</para>
    /// <para>When to use: Once for each symbol and direction.</para>
    /// <para>Expected outcome: The mesh data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The symbol's outline.</param>
    /// <param name="mirrored">Whether the symbol faces the other way.</param>
    public static SymbolMeshData Build(SymbolOutline outline, bool mirrored)
    {
        (double minX, double minY, double width, double height) = outline.ViewBox;
        double centerX = minX + (width / 2.0);
        double centerY = minY + (height / 2.0);
        SymbolOutline shaped = mirrored
            ? outline with { Contours = [.. outline.Contours.Select(contour => ImmutableArray.CreateRange(contour.Select(point => ((2.0 * centerX) - point.X, point.Y))))] }
            : outline;
        Geometry region = SymbolRegion.Filled(shaped);
        (double X, double Z) Local(Coordinate point) => ((point.X - centerX) / width * Size, (point.Y - centerY) / height * Size);

        var positions = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();
        var shades = ImmutableArray.CreateBuilder<double>();
        var sides = ImmutableArray.CreateBuilder<int>();
        var tops = ImmutableArray.CreateBuilder<int>();

        for (int part = 0; part < region.NumGeometries; part++)
        {
            if (region.GetGeometryN(part) is not Polygon polygon || polygon.IsEmpty)
            {
                continue;
            }

            AddRing(positions, shades, sides, polygon.ExteriorRing.Coordinates, shell: true, Local);
            foreach (LineString hole in polygon.InteriorRings)
            {
                AddRing(positions, shades, sides, hole.Coordinates, shell: false, Local);
            }
        }

        Geometry triangles = ConstrainedDelaunayTriangulator.Triangulate(region);
        for (int index = 0; index < triangles.NumGeometries; index++)
        {
            Coordinate[] corners = triangles.GetGeometryN(index).Coordinates;
            (double X, double Z) a = Local(corners[0]);
            (double X, double Z) b = Local(corners[1]);
            (double X, double Z) c = Local(corners[2]);
            if (Turn(a, b, c) < 0.0)
            {
                (b, c) = (c, b);
            }

            int first = positions.Count;
            foreach ((double X, double Z) corner in new[] { a, b, c })
            {
                positions.Add((corner.X, Height, corner.Z));
                shades.Add(1.0);
            }

            tops.AddRange(first, first + 1, first + 2);
        }

        sides.AddRange(tops);
        return new SymbolMeshData(positions.ToImmutable(), shades.ToImmutable(), sides.ToImmutable());
    }

    /// <summary>Gives the winding of a triangle by the rule of <see cref="SymbolMeshData"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Positive when the triangle is wound for a front face seen from +Y.</para>
    /// <para>When to use: When building and in the tests.</para>
    /// <para>Expected outcome: <c>(b.X - a.X)(c.Z - a.Z) - (c.X - a.X)(b.Z - a.Z)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first corner.</param>
    /// <param name="b">The second corner.</param>
    /// <param name="c">The third corner.</param>
    public static double Turn((double X, double Z) a, (double X, double Z) b, (double X, double Z) c) =>
        ((b.X - a.X) * (c.Z - a.Z)) - ((c.X - a.X) * (b.Z - a.Z));

    /// <summary>Adds the side quads of one ring.</summary>
    /// <remarks>
    /// <para>Purpose: One quad of four vertices for each ring segment, with one flat shade from the segment's outward normal, which points away from the solid.</para>
    /// <para>When to use: For the shell and each hole of each polygon.</para>
    /// <para>Expected outcome: Four positions, four shades and six indices for each segment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="positions">The vertices so far.</param>
    /// <param name="shades">The shades so far.</param>
    /// <param name="indices">The side indices so far.</param>
    /// <param name="ring">The ring's coordinates, the first repeated at the end.</param>
    /// <param name="shell">Whether this is a shell, whose outside is away from the solid, and not a hole, whose inside is.</param>
    /// <param name="local">Maps a coordinate to the coin's X and Z.</param>
    private static void AddRing(
        ImmutableArray<(double X, double Y, double Z)>.Builder positions,
        ImmutableArray<double>.Builder shades,
        ImmutableArray<int>.Builder indices,
        Coordinate[] ring,
        bool shell,
        Func<Coordinate, (double X, double Z)> local)
    {
        int count = ring.Length - 1;
        var points = ring.Take(count).Select(local).ToArray();
        double area = 0.0;
        for (int index = 0; index < count; index++)
        {
            (double X, double Z) from = points[index];
            (double X, double Z) to = points[(index + 1) % count];
            area += (from.X * to.Z) - (to.X * from.Z);
        }

        bool exteriorIsRight = area > 0.0;
        bool outwardIsRight = shell ? exteriorIsRight : !exteriorIsRight;
        for (int index = 0; index < count; index++)
        {
            (double X, double Z) from = points[index];
            (double X, double Z) to = points[(index + 1) % count];
            double dx = to.X - from.X;
            double dz = to.Z - from.Z;
            double length = Math.Sqrt((dx * dx) + (dz * dz));
            if (length < 1e-12)
            {
                continue;
            }

            (double nx, double nz) = outwardIsRight ? (dz / length, -dx / length) : (-dz / length, dx / length);
            double shade = SideBase + (SideLight * Math.Max(0.0, (nx * Light.X) + (nz * Light.Z)));
            int first = positions.Count;
            positions.Add((from.X, Height, from.Z));
            positions.Add((to.X, Height, to.Z));
            positions.Add((to.X, BottomHeight, to.Z + Sweep));
            positions.Add((from.X, BottomHeight, from.Z + Sweep));
            shades.AddRange(shade, shade, shade, shade);
            AddFront(positions, indices, (first, first + 1, first + 2), (nx, nz));
            AddFront(positions, indices, (first, first + 2, first + 3), (nx, nz));
        }
    }

    /// <summary>Adds a triangle wound so that it faces outward.</summary>
    /// <remarks>
    /// <para>Purpose: The engine's front faces wind clockwise, so the geometric normal is the negative of the cross product. The triangle is turned over when that normal points into the solid.</para>
    /// <para>When to use: For each side triangle.</para>
    /// <para>Expected outcome: Three indices added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="positions">The vertices.</param>
    /// <param name="indices">The indices so far.</param>
    /// <param name="corners">The triangle's three vertex indices.</param>
    /// <param name="outward">The outward direction in X and Z.</param>
    private static void AddFront(
        ImmutableArray<(double X, double Y, double Z)>.Builder positions,
        ImmutableArray<int>.Builder indices,
        (int A, int B, int C) corners,
        (double X, double Z) outward)
    {
        (double X, double Y, double Z) a = positions[corners.A];
        (double X, double Y, double Z) b = positions[corners.B];
        (double X, double Y, double Z) c = positions[corners.C];
        double ux = b.X - a.X;
        double uy = b.Y - a.Y;
        double uz = b.Z - a.Z;
        double vx = c.X - a.X;
        double vy = c.Y - a.Y;
        double vz = c.Z - a.Z;
        double frontX = -((uy * vz) - (uz * vy));
        double frontZ = -((ux * vy) - (uy * vx));
        bool outwardFacing = (frontX * outward.X) + (frontZ * outward.Z) >= 0.0;
        if (outwardFacing)
        {
            indices.AddRange(corners.A, corners.B, corners.C);
        }
        else
        {
            indices.AddRange(corners.A, corners.C, corners.B);
        }
    }
}
