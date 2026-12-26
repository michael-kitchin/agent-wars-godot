using System.Collections.Immutable;
using AgentWars.Presentation.Symbols;
using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries;
using NetTopologySuite.Operation.Buffer;
using NetTopologySuite.Triangulate.Polygon;

namespace AgentWars.Presentation.Splash;

/// <summary>Extrudes letter outlines into a solid with a bevel on its front edges.</summary>
/// <remarks>
/// <para>Purpose: The engine's text mesh has no bevel, so the splash letters are built like the ring: a front face shrunk by the chamfer, a 45° strip
/// down to the walls, the walls and the back face.</para>
/// <para>When to use: When the logo is built.</para>
/// <para>Expected outcome: A closed solid centered on Z = 0 and facing +Z, with flat normals.</para>
/// <para>Exceptions: <see cref="Build"/> refuses values and shapes that make no such solid.</para>
/// </remarks>
public static class ChamferedLetters
{
    /// <summary>The segments of a quarter turn where the front face rounds a corner that points into a letter. Rounding keeps the front exactly the
    /// chamfer away from the outline, where a mitre at a sharp notch, such as the one between a W's middle strokes, would reach through the stroke
    /// below it and cut the letter in two. The strip under such a corner is a cone at the same 45°.</summary>
    private const int CornerSegments = 4;

    /// <summary>How far a point of one ring may be from the other ring, as a multiple of the chamfer. A sharp tip's front corner lies far from the
    /// tip: at 6 times the chamfer the tip's angle is about 19°.</summary>
    private const double Reach = 6.0;

    /// <summary>The front face's direction.</summary>
    private static readonly (double X, double Y, double Z) Forward = (0.0, 0.0, 1.0);

    /// <summary>The back face's direction.</summary>
    private static readonly (double X, double Y, double Z) Backward = (0.0, 0.0, -1.0);

    /// <summary>Builds the solid.</summary>
    /// <remarks>
    /// <para>Purpose: The filled region follows the nonzero rule that TrueType outlines use, so a counter such as the A's stays a hole.</para>
    /// <para>When to use: With the flattened contours of every letter.</para>
    /// <para>Expected outcome: The mesh. A chamfer of 0 gives a plain prism.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a depth of 0 or less, or a chamfer below 0 or not below the depth.
    /// <see cref="InvalidOperationException"/> when nothing is filled, or the shrunk front face does not match the outline ring for ring, as when a
    /// stroke is narrower than twice the chamfer.</para>
    /// </remarks>
    /// <param name="rings">The closed contours, +Y up, no point repeated.</param>
    /// <param name="depth">The thickness along Z.</param>
    /// <param name="chamfer">The bevel's width in the plane and its depth along Z.</param>
    /// <returns>The mesh.</returns>
    public static LogoMesh Build(ImmutableArray<ImmutableArray<(double X, double Y)>> rings, double depth, double chamfer)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        ArgumentOutOfRangeException.ThrowIfNegative(chamfer);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chamfer, depth);

        // The shared fill rule reads a symbol's outline, whose contours have this very shape. The name and the view box are not read by it.
        Geometry region = SymbolRegion.Filled(new SymbolOutline("letters", default, [.. rings.Where(ring => ring.Length >= 3)]));
        if (region.IsEmpty || !region.IsValid)
        {
            throw new InvalidOperationException("The outlines fill no valid area.");
        }

        List<Ring> whole = RingsOf(region);
        Geometry front = region;
        List<Ring> shrunk = [];
        if (chamfer > 0.0)
        {
            front = region.Buffer(-chamfer, new BufferParameters { JoinStyle = JoinStyle.Round, QuadrantSegments = CornerSegments });
            if (front.IsEmpty || !front.IsValid)
            {
                throw new InvalidOperationException("The chamfer leaves no valid front face.");
            }

            shrunk = Matched(whole, RingsOf(front), chamfer);
        }

        var mesh = new MeshBuilder();
        double half = depth / 2.0;
        double shoulder = half - chamfer;
        AddFace(mesh, front, half, Forward);
        AddFace(mesh, region, -half, Backward);
        for (int ring = 0; ring < whole.Count; ring++)
        {
            AddWall(mesh, whole[ring], -half, shoulder);
            if (chamfer > 0.0)
            {
                AddBevel(mesh, whole[ring], shrunk[ring], (shoulder, half));
            }
        }

        return mesh.ToMesh();
    }

    /// <summary>Gets every ring of a region, wound with the solid on its left.</summary>
    /// <remarks>
    /// <para>Purpose: With shells counter-clockwise and holes clockwise, the outward side of every edge is its right.</para>
    /// <para>When to use: On the whole region and on the shrunk one.</para>
    /// <para>Expected outcome: One list of points for each ring, the closing point left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="region">A polygon or a multipolygon.</param>
    /// <returns>The rings.</returns>
    private static List<Ring> RingsOf(Geometry region)
    {
        var rings = new List<Ring>();
        for (int part = 0; part < region.NumGeometries; part++)
        {
            if (region.GetGeometryN(part) is not Polygon polygon || polygon.IsEmpty)
            {
                continue;
            }

            rings.Add(RingOf(polygon.ExteriorRing, counterClockwise: true));
            rings.AddRange(polygon.InteriorRings.Select(hole => RingOf(hole, counterClockwise: false)));
        }

        return rings;
    }

    /// <summary>Gets one ring wound a given way.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the winding known.</para>
    /// <para>When to use: By <see cref="RingsOf"/>.</para>
    /// <para>Expected outcome: The points, the closing one left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The closed line.</param>
    /// <param name="counterClockwise">The winding wanted.</param>
    /// <returns>The ring.</returns>
    private static Ring RingOf(LineString line, bool counterClockwise)
    {
        Coordinate[] coordinates = line.Coordinates;
        var points = coordinates.Take(coordinates.Length - 1).Select(point => (point.X, point.Y)).ToList();
        if (Orientation.IsCCW(coordinates) != counterClockwise)
        {
            points.Reverse();
        }

        return new Ring(line, points);
    }

    /// <summary>Puts the shrunk rings in the order of the rings they came from.</summary>
    /// <remarks>
    /// <para>Purpose: The shrinking does not keep the order of the rings. Each shrunk ring belongs to the whole ring that its farthest point is
    /// nearest to.</para>
    /// <para>When to use: Before the bevels are joined.</para>
    /// <para>Expected outcome: One shrunk ring for each whole ring, in the same order.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the counts differ, a ring has no match or two, or a part of an outline has no
    /// front left near it.</para>
    /// </remarks>
    /// <param name="whole">The rings of the outline.</param>
    /// <param name="shrunk">The rings of the front face.</param>
    /// <param name="chamfer">The distance they were shrunk by.</param>
    /// <returns>The shrunk rings in order.</returns>
    private static List<Ring> Matched(List<Ring> whole, List<Ring> shrunk, double chamfer)
    {
        if (whole.Count != shrunk.Count)
        {
            throw new InvalidOperationException("The chamfer splits or closes a part of the outline.");
        }

        double reach = chamfer * Reach;
        var matched = new Ring?[whole.Count];
        foreach (Ring ring in shrunk)
        {
            (int at, double far) = whole
                .Select((candidate, index) => (index, ring.Points.Max(point => DistanceTo(candidate.Line, point))))
                .MinBy(pair => pair.Item2);
            if (far > reach || matched[at] is not null)
            {
                throw new InvalidOperationException("The front face's rings do not match the outline's.");
            }

            // A stroke thinner than twice the chamfer vanishes without changing the count of rings, and leaves outline points with no front near them.
            if (whole[at].Points.Any(point => DistanceTo(ring.Line, point) > reach))
            {
                throw new InvalidOperationException("The chamfer removes a part of the front face.");
            }

            matched[at] = ring;
        }

        return [.. matched.Select(ring => ring!)];
    }

    /// <summary>Gets the distance from a point to a closed line.</summary>
    /// <remarks>
    /// <para>Purpose: The measure of the matching.</para>
    /// <para>When to use: By <see cref="Matched"/>.</para>
    /// <para>Expected outcome: The distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="point">The point.</param>
    /// <returns>The distance.</returns>
    private static double DistanceTo(LineString line, (double X, double Y) point) => line.Distance(line.Factory.CreatePoint(new Coordinate(point.X, point.Y)));

    /// <summary>Adds a flat face.</summary>
    /// <remarks>
    /// <para>Purpose: The front and the back.</para>
    /// <para>When to use: Once for each.</para>
    /// <para>Expected outcome: The region's triangles at one height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh so far.</param>
    /// <param name="region">The face's region.</param>
    /// <param name="z">The height.</param>
    /// <param name="outward">The way the face looks.</param>
    private static void AddFace(MeshBuilder mesh, Geometry region, double z, (double X, double Y, double Z) outward)
    {
        Geometry triangles = ConstrainedDelaunayTriangulator.Triangulate(region);
        for (int index = 0; index < triangles.NumGeometries; index++)
        {
            Coordinate[] corners = triangles.GetGeometryN(index).Coordinates;
            mesh.Add((corners[0].X, corners[0].Y, z), (corners[1].X, corners[1].Y, z), (corners[2].X, corners[2].Y, z), outward);
        }
    }

    /// <summary>Adds the upright wall under one ring.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the back to the foot of the bevel.</para>
    /// <para>When to use: Once for each ring.</para>
    /// <para>Expected outcome: Two triangles for each edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh so far.</param>
    /// <param name="ring">The ring, the solid on its left.</param>
    /// <param name="bottom">The wall's lower height.</param>
    /// <param name="top">The wall's upper height.</param>
    private static void AddWall(MeshBuilder mesh, Ring ring, double bottom, double top)
    {
        for (int index = 0; index < ring.Points.Count; index++)
        {
            (double X, double Y) from = ring.Points[index];
            (double X, double Y) to = ring.Points[(index + 1) % ring.Points.Count];
            (double X, double Y, double Z) outward = (to.Y - from.Y, from.X - to.X, 0.0);
            mesh.Add((from.X, from.Y, bottom), (to.X, to.Y, bottom), (to.X, to.Y, top), outward);
            mesh.Add((from.X, from.Y, bottom), (to.X, to.Y, top), (from.X, from.Y, top), outward);
        }
    }

    /// <summary>Adds the bevel of one ring.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the top of the wall to the edge of the front face.</para>
    /// <para>When to use: Once for each ring when there is a chamfer.</para>
    /// <para>Expected outcome: The strip's triangles, each facing forward and outward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh so far.</param>
    /// <param name="whole">The outline's ring.</param>
    /// <param name="shrunk">The front face's ring.</param>
    /// <param name="heights">The height of the outline's ring and of the front face's.</param>
    private static void AddBevel(MeshBuilder mesh, Ring whole, Ring shrunk, (double Foot, double Top) heights)
    {
        (double X, double Y, double Z) At((int Index, bool Inner) corner)
        {
            (double X, double Y) point = corner.Inner ? shrunk.Points[corner.Index] : whole.Points[corner.Index];
            return (point.X, point.Y, corner.Inner ? heights.Top : heights.Foot);
        }

        foreach (var (a, b, c) in BevelStrip.Walk(whole.Points, shrunk.Points))
        {
            // Every triangle of the strip leans toward the front, so the forward direction tells its two sides apart.
            mesh.Add(At(a), At(b), At(c), Forward);
        }
    }

    /// <summary>One closed ring of a region.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a ring's line for distances beside its points.</para>
    /// <para>When to use: While the solid is built.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Line">The closed line.</param>
    /// <param name="Points">The points, wound with the solid on the left, the closing one left out.</param>
    private sealed record Ring(LineString Line, IReadOnlyList<(double X, double Y)> Points);

    /// <summary>Collects flat triangles.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for every face: each triangle gets its own corners, its own normal and the engine's winding.</para>
    /// <para>When to use: While the solid is built.</para>
    /// <para>Expected outcome: A mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class MeshBuilder
    {
        /// <summary>The corners.</summary>
        private readonly ImmutableArray<(double X, double Y, double Z)>.Builder _vertices = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();

        /// <summary>The normals.</summary>
        private readonly ImmutableArray<(double X, double Y, double Z)>.Builder _normals = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();

        /// <summary>Adds one triangle that faces a direction.</summary>
        /// <remarks>
        /// <para>Purpose: Turns the corners so they run clockwise seen from outside, which is Godot's front, and drops a triangle with no area.</para>
        /// <para>When to use: For every triangle.</para>
        /// <para>Expected outcome: Three corners with one normal of length 1 on the side of <paramref name="toward"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="a">The first corner.</param>
        /// <param name="b">The second corner.</param>
        /// <param name="c">The third corner.</param>
        /// <param name="toward">Any direction on the triangle's outward side.</param>
        public void Add((double X, double Y, double Z) a, (double X, double Y, double Z) b, (double X, double Y, double Z) c, (double X, double Y, double Z) toward)
        {
            double x = ((b.Y - a.Y) * (c.Z - a.Z)) - ((b.Z - a.Z) * (c.Y - a.Y));
            double y = ((b.Z - a.Z) * (c.X - a.X)) - ((b.X - a.X) * (c.Z - a.Z));
            double z = ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
            double length = Math.Sqrt((x * x) + (y * y) + (z * z));
            if (length < 1e-12)
            {
                return;
            }

            // A clockwise triangle's cross product points away from the side it is seen from.
            double sign = -1.0;
            if ((x * toward.X) + (y * toward.Y) + (z * toward.Z) > 0.0)
            {
                (b, c) = (c, b);
                sign = 1.0;
            }

            (double X, double Y, double Z) normal = (sign * x / length, sign * y / length, sign * z / length);
            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            _normals.Add(normal);
            _normals.Add(normal);
            _normals.Add(normal);
        }

        /// <summary>Gets the mesh.</summary>
        /// <remarks>
        /// <para>Purpose: Each corner is used once, so the indices count up.</para>
        /// <para>When to use: When every triangle is added.</para>
        /// <para>Expected outcome: The mesh.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <returns>The mesh.</returns>
        public LogoMesh ToMesh() => new(_vertices.ToImmutable(), _normals.ToImmutable(), [.. Enumerable.Range(0, _vertices.Count)]);
    }
}
