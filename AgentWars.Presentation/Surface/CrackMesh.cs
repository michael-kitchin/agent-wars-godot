using System.Collections.Immutable;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Surface;

/// <summary>Builds the thin meshes of a cracked disk.</summary>
/// <remarks>
/// <para>Purpose: A dark line with a pale edge, laid just outside the wall and just above the top face.</para>
/// <para>When to use: By the client, once for each level, pattern and place.</para>
/// <para>Expected outcome: Meshes for one layer whose foot is at height 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CrackMesh
{
    /// <summary>How far above the top face a dark face crack lies, under the ring and the symbol.</summary>
    public const double FaceLift = 0.001 * PieceGeometry.Radius;

    /// <summary>How far above the top face a pale face crack lies.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the pale edge beneath the dark line.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double PaleFaceLift = 0.0005 * PieceGeometry.Radius;

    /// <summary>The radius of a dark wall crack.</summary>
    /// <remarks>
    /// <para>Purpose: Lays the line just outside the wall.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double DarkWall = 1.006 * PieceGeometry.Radius;

    /// <summary>The radius of a pale wall crack.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the pale edge beneath the dark line.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double PaleWall = 1.004 * PieceGeometry.Radius;

    /// <summary>The unit of half width of a face crack, and the half width of a wall crack's tip.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a crack thin beside the symbol.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double FaceHalfWidth = 0.0125 * PieceGeometry.Radius;

    /// <summary>The unit of extra half width at the top of a wall crack.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a wall crack a wedge that reads from a distance.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double WallHalfWidth = 0.034 * PieceGeometry.Radius;

    /// <summary>How far the pale edge sits to one side of the dark line.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a crack read on a dark side color.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double PaleShift = 0.014 * PieceGeometry.Radius;

    /// <summary>The height where the wall of a disk ends.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a wall crack below the chamfer.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double WallTop = PieceGeometry.LayerThickness - PieceGeometry.Chamfer;

    /// <summary>The lowest height a wall crack reaches.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a crack clear of the disk below.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: A length for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double WallFoot = 0.03 * PieceGeometry.Radius;

    /// <summary>Half the angle of a chip in the rim, in radians.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the notches of a heavy crack.</para>
    /// <para>When to use: When a crack mesh is made.</para>
    /// <para>Expected outcome: An angle for every mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double NotchAngle = 0.075;

    /// <summary>The dark or the pale mesh of a cracked disk.</summary>
    /// <remarks>
    /// <para>Purpose: The pale mesh is the dark one shifted to one side, lying beneath it.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: The wall cracks, and on the top disk the face cracks too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">Light or heavy.</param>
    /// <param name="variant">The pattern.</param>
    /// <param name="isTop">Whether the disk is the top one.</param>
    /// <param name="pale">Whether to build the pale edge.</param>
    public static PieceMeshData Of(CrackLevel level, int variant, bool isTop, bool pale)
    {
        var builder = new Builder();
        double shift = pale ? PaleShift : 0.0;
        foreach (CrackLine line in CrackPatterns.Of(level, variant))
        {
            Wall(builder, line, shift, pale ? PaleWall : DarkWall);
            if (isTop)
            {
                Face(builder, line, shift, PieceGeometry.LayerThickness + (pale ? PaleFaceLift : FaceLift));
            }
        }

        return builder.Done();
    }

    /// <summary>A crack down the wall.</summary>
    /// <remarks>
    /// <para>Purpose: A wedge that is wide at the top and closes to a point.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Quads on a cylinder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">The mesh.</param>
    /// <param name="line">The crack.</param>
    /// <param name="shift">How far to the side.</param>
    /// <param name="radius">The cylinder.</param>
    private static void Wall(Builder builder, CrackLine line, double shift, double radius)
    {
        double top = line.Width * WallHalfWidth;
        for (int step = 0; step + 1 < line.Side.Length; step++)
        {
            (double Angle, double Height) high = line.Side[step];
            (double Angle, double Height) low = line.Side[step + 1];
            double highHalf = ((top * (1.0 - ((double)step / (line.Side.Length - 1)))) + FaceHalfWidth) / radius;
            double lowHalf = ((top * (1.0 - ((double)(step + 1) / (line.Side.Length - 1)))) + FaceHalfWidth) / radius;
            double move = shift / radius;
            builder.Wall(radius, (high.Angle - highHalf + move, Y(high.Height)), (high.Angle + highHalf + move, Y(high.Height)), (low.Angle + lowHalf + move, Y(low.Height)), (low.Angle - lowHalf + move, Y(low.Height)));
        }

        if (line.Notch)
        {
            double move = shift / radius;
            double tip = Y(0.4);
            builder.Wall(radius, (line.Angle - NotchAngle + move, WallTop), (line.Angle + NotchAngle + move, WallTop), (line.Angle + move, tip), (line.Angle + move, tip));
        }

        static double Y(double height) => WallFoot + (height * (WallTop - WallFoot));
    }

    /// <summary>A crack across the top face.</summary>
    /// <remarks>
    /// <para>Purpose: Wider at the rim than at the tip.</para>
    /// <para>When to use: By <see cref="Of"/> for the top disk.</para>
    /// <para>Expected outcome: Flat strips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">The mesh.</param>
    /// <param name="line">The crack.</param>
    /// <param name="shift">How far to the side.</param>
    /// <param name="height">Where it lies.</param>
    private static void Face(Builder builder, CrackLine line, double shift, double height)
    {
        double radius = PieceGeometry.Radius - PieceGeometry.Chamfer;
        double half = line.Width * FaceHalfWidth;
        Strip(builder, line.Face, radius, (half * 1.7, half * 0.5), shift, height);
        Strip(builder, line.Branch, radius, (half * 0.8, half * 0.4), shift, height);
        if (line.Notch)
        {
            (double X, double Z) At(double angle, double share) => ((share * radius * Math.Cos(angle)) + shift, (share * radius * Math.Sin(angle)) + shift);
            builder.Flat(height, At(line.Angle - NotchAngle, 1.0), At(line.Angle + NotchAngle, 1.0), At(line.Angle + (NotchAngle * 0.2), 0.86), At(line.Angle + (NotchAngle * 0.2), 0.86));
        }
    }

    /// <summary>A jagged strip that narrows.</summary>
    /// <remarks>
    /// <para>Purpose: One quad for each leg.</para>
    /// <para>When to use: By <see cref="Face"/>.</para>
    /// <para>Expected outcome: Flat quads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">The mesh.</param>
    /// <param name="points">The points in shares of the radius.</param>
    /// <param name="radius">The radius.</param>
    /// <param name="halfWidths">The half widths at the start and at the end.</param>
    /// <param name="shift">How far to the side.</param>
    /// <param name="height">Where it lies.</param>
    private static void Strip(Builder builder, ImmutableArray<(double X, double Z)> points, double radius, (double First, double Last) halfWidths, double shift, double height)
    {
        (double first, double last) = halfWidths;
        for (int index = 0; index + 1 < points.Length; index++)
        {
            (double X, double Z) a = ((points[index].X * radius) + shift, (points[index].Z * radius) + shift);
            (double X, double Z) b = ((points[index + 1].X * radius) + shift, (points[index + 1].Z * radius) + shift);
            double length = Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Z - a.Z) * (b.Z - a.Z)));
            if (length <= 0.0)
            {
                continue;
            }

            (double X, double Z) side = (-(b.Z - a.Z) / length, (b.X - a.X) / length);
            double near = first + ((last - first) * index / (points.Length - 1));
            double far = first + ((last - first) * (index + 1) / (points.Length - 1));
            builder.Flat(height, (a.X - (side.X * near), a.Z - (side.Z * near)), (a.X + (side.X * near), a.Z + (side.Z * near)), (b.X + (side.X * far), b.Z + (side.Z * far)), (b.X - (side.X * far), b.Z - (side.Z * far)));
        }
    }

    /// <summary>Collects quads with their normals.</summary>
    /// <remarks>
    /// <para>Purpose: Winds each triangle to face its normal, as the disks are wound.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: A mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Builder
    {
        /// <summary>The vertices so far.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the positions of the mesh.</para>
        /// <para>When to use: As quads are added.</para>
        /// <para>Expected outcome: Four for each quad.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ImmutableArray<(double X, double Y, double Z)>.Builder _positions = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();

        /// <summary>The normal of each vertex.</summary>
        /// <remarks>
        /// <para>Purpose: Lights the mesh and picks each triangle's winding.</para>
        /// <para>When to use: As quads are added.</para>
        /// <para>Expected outcome: One for each vertex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ImmutableArray<(double X, double Y, double Z)>.Builder _normals = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();

        /// <summary>The corners of the triangles.</summary>
        /// <remarks>
        /// <para>Purpose: Joins the vertices.</para>
        /// <para>When to use: As quads are added.</para>
        /// <para>Expected outcome: Three for each triangle.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ImmutableArray<int>.Builder _indices = ImmutableArray.CreateBuilder<int>();

        /// <summary>The mesh.</summary>
        /// <remarks>
        /// <para>Purpose: Ends the build.</para>
        /// <para>When to use: Once.</para>
        /// <para>Expected outcome: The data.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public PieceMeshData Done() => new(_positions.ToImmutable(), _normals.ToImmutable(), _indices.ToImmutable());

        /// <summary>A flat quad facing up.</summary>
        /// <remarks>
        /// <para>Purpose: For the face.</para>
        /// <para>When to use: For each leg.</para>
        /// <para>Expected outcome: Four vertices.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="height">The height.</param>
        /// <param name="a">A corner.</param>
        /// <param name="b">A corner.</param>
        /// <param name="c">A corner.</param>
        /// <param name="e">A corner.</param>
        public void Flat(double height, (double X, double Z) a, (double X, double Z) b, (double X, double Z) c, (double X, double Z) e)
        {
            (double X, double Y, double Z) up = (0.0, 1.0, 0.0);
            Add(((a.X, height, a.Z), up), ((b.X, height, b.Z), up), ((c.X, height, c.Z), up), ((e.X, height, e.Z), up));
        }

        /// <summary>A quad on the wall, facing out.</summary>
        /// <remarks>
        /// <para>Purpose: For the side.</para>
        /// <para>When to use: For each leg.</para>
        /// <para>Expected outcome: Four vertices.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="radius">The cylinder.</param>
        /// <param name="a">A corner as angle and height.</param>
        /// <param name="b">A corner.</param>
        /// <param name="c">A corner.</param>
        /// <param name="e">A corner.</param>
        public void Wall(double radius, (double Angle, double Y) a, (double Angle, double Y) b, (double Angle, double Y) c, (double Angle, double Y) e)
        {
            (double X, double Y, double Z) At((double Angle, double Y) p) => (radius * Math.Cos(p.Angle), p.Y, radius * Math.Sin(p.Angle));
            (double X, double Y, double Z) Out((double Angle, double Y) p) => (Math.Cos(p.Angle), 0.0, Math.Sin(p.Angle));
            Add((At(a), Out(a)), (At(b), Out(b)), (At(c), Out(c)), (At(e), Out(e)));
        }

        /// <summary>Adds four vertices as two triangles.</summary>
        /// <remarks>
        /// <para>Purpose: Shares the winding rule.</para>
        /// <para>When to use: By <see cref="Flat"/> and <see cref="Wall"/>.</para>
        /// <para>Expected outcome: Six indices.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="a">A corner and its normal.</param>
        /// <param name="b">A corner and its normal.</param>
        /// <param name="c">A corner and its normal.</param>
        /// <param name="e">A corner and its normal.</param>
        private void Add(
            ((double X, double Y, double Z) At, (double X, double Y, double Z) Normal) a,
            ((double X, double Y, double Z) At, (double X, double Y, double Z) Normal) b,
            ((double X, double Y, double Z) At, (double X, double Y, double Z) Normal) c,
            ((double X, double Y, double Z) At, (double X, double Y, double Z) Normal) e)
        {
            int start = _positions.Count;
            _positions.AddRange(a.At, b.At, c.At, e.At);
            _normals.AddRange(a.Normal, b.Normal, c.Normal, e.Normal);
            Triangle(start, start + 1, start + 2);
            Triangle(start, start + 2, start + 3);
        }

        /// <summary>One triangle.</summary>
        /// <remarks>
        /// <para>Purpose: Winds it to face its first normal.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: Three indices.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="a">A vertex.</param>
        /// <param name="b">A vertex.</param>
        /// <param name="c">A vertex.</param>
        private void Triangle(int a, int b, int c)
        {
            (double X, double Y, double Z) p = _positions[a];
            (double X, double Y, double Z) q = _positions[b];
            (double X, double Y, double Z) r = _positions[c];
            (double X, double Y, double Z) u = (q.X - p.X, q.Y - p.Y, q.Z - p.Z);
            (double X, double Y, double Z) v = (r.X - p.X, r.Y - p.Y, r.Z - p.Z);
            (double X, double Y, double Z) n = _normals[a];
            double facing = (((u.Y * v.Z) - (u.Z * v.Y)) * n.X) + (((u.Z * v.X) - (u.X * v.Z)) * n.Y) + (((u.X * v.Y) - (u.Y * v.X)) * n.Z);
            _indices.Add(a);
            _indices.Add(facing < 0.0 ? b : c);
            _indices.Add(facing < 0.0 ? c : b);
        }
    }
}
