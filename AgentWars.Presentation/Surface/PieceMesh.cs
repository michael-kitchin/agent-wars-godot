using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>Builds the meshes of a piece's layers, tabs and rings.</summary>
/// <remarks>
/// <para>Purpose: Each layer is a disk with a chamfer on top and a shallow groove near its bottom, so that two layers read as two disks. The side is smooth all round, and the chamfer, groove and top are flat.</para>
/// <para>When to use: Once for each count of layers, when the client first needs it.</para>
/// <para>Expected outcome: Meshes with their origin at the middle of the underside.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PieceMesh
{
    /// <summary>The straight sides of a circle.</summary>
    public const int Segments = 48;

    /// <summary>The height of the groove's lower edge above the layer's underside.</summary>
    private const double GrooveLow = 0.01 * PieceGeometry.Radius;

    /// <summary>The height of the groove's upper edge above the layer's underside.</summary>
    private const double GrooveHigh = 0.03 * PieceGeometry.Radius;

    /// <summary>How deep the groove cuts.</summary>
    private const double GrooveDepth = 0.015 * PieceGeometry.Radius;

    /// <summary>Gives the body of a piece.</summary>
    /// <param name="count">The layers, from 1.</param>
    public static PieceMeshData Layers(int count) => Disks(PieceGeometry.Radius, count);

    /// <summary>Gives the body of a tab, one layer at the tab's radius.</summary>
    public static PieceMeshData Tab() => Disks(PieceGeometry.TabRadius, 1);

    /// <summary>Gives a flat ring that faces up, at height 0.</summary>
    /// <param name="inner">The inner radius.</param>
    /// <param name="outer">The outer radius.</param>
    public static PieceMeshData Ring(double inner, double outer)
    {
        var builder = new Builder();
        for (int segment = 0; segment < Segments; segment++)
        {
            builder.Quad((inner, 0.0), (outer, 0.0), segment, (0.0, 1.0), false);
        }

        return builder.Done();
    }

    /// <summary>Stacks layers of one radius.</summary>
    /// <summary>The band that marks one selected layer: a short open cylinder just outside the rim, from the layer's foot.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which layer of a stack stands for a selected unit while the side's color stays above and below it.</para>
    /// <para>When to use: Once, by the client, which places one band at the foot of each lit layer.</para>
    /// <para>Expected outcome: Outward faces from <see cref="PieceGeometry.BandBottom"/> to <see cref="PieceGeometry.BandTop"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PieceMeshData Band()
    {
        var builder = new Builder();
        for (int segment = 0; segment < Segments; segment++)
        {
            builder.Quad((PieceGeometry.BandRadius, PieceGeometry.BandBottom), (PieceGeometry.BandRadius, PieceGeometry.BandTop), segment, (1.0, 0.0), true);
        }

        return builder.Done();
    }

    /// <summary>Builds a stack of chamfered, grooved disks.</summary>
    /// <remarks>
    /// <para>Purpose: The layers of a piece and its round tabs share one shape.</para>
    /// <para>When to use: By <see cref="Layers"/> and <see cref="Tab"/>.</para>
    /// <para>Expected outcome: The mesh data of the disks, one on top of the other from the underside up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radius">The radius of each disk.</param>
    /// <param name="count">How many disks.</param>
    /// <returns>The mesh data.</returns>
    private static PieceMeshData Disks(double radius, int count)
    {
        var builder = new Builder();
        double thickness = PieceGeometry.LayerThickness;
        double chamfer = PieceGeometry.Chamfer;
        for (int layer = 0; layer < count; layer++)
        {
            double foot = layer * thickness;
            (double R, double Y)[] profile =
            [
                (radius, foot),
                (radius, foot + GrooveLow),
                (radius - GrooveDepth, foot + ((GrooveLow + GrooveHigh) / 2.0)),
                (radius, foot + GrooveHigh),
                (radius, foot + thickness - chamfer),
                (radius - chamfer, foot + thickness),
            ];
            for (int segment = 0; segment < Segments; segment++)
            {
                for (int step = 0; step + 1 < profile.Length; step++)
                {
                    (double R, double Y) low = profile[step];
                    (double R, double Y) high = profile[step + 1];
                    double run = high.R - low.R;
                    double rise = high.Y - low.Y;
                    double length = Math.Sqrt((run * run) + (rise * rise));

                    // The straight side is lit smoothly round the circle, and every slanted face is flat.
                    builder.Quad(low, high, segment, (rise / length, -run / length), run == 0.0);
                }
            }
        }

        // Faces between two layers are never seen, so only the underside of the first and the top of the last are made.
        builder.Disk(radius, 0.0, up: false);
        builder.Disk(radius - chamfer, count * thickness, up: true);
        return builder.Done();
    }

    /// <summary>Collects the vertices and triangles of a mesh.</summary>
    private sealed class Builder
    {
        /// <summary>The vertices.</summary>
        private readonly ImmutableArray<(double X, double Y, double Z)>.Builder _positions = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();

        /// <summary>The normals.</summary>
        private readonly ImmutableArray<(double X, double Y, double Z)>.Builder _normals = ImmutableArray.CreateBuilder<(double X, double Y, double Z)>();

        /// <summary>The triangles.</summary>
        private readonly ImmutableArray<int>.Builder _indices = ImmutableArray.CreateBuilder<int>();

        /// <summary>Gives the finished mesh.</summary>
        public PieceMeshData Done() => new(_positions.ToImmutable(), _normals.ToImmutable(), _indices.ToImmutable());

        /// <summary>Adds one segment of the surface between two points of a profile.</summary>
        /// <param name="low">The radius and height of the first point.</param>
        /// <param name="high">The radius and height of the second.</param>
        /// <param name="segment">The segment round the circle.</param>
        /// <param name="normal">The outward and upward parts of the profile's normal.</param>
        /// <param name="smooth">Whether each edge takes the normal of its own angle.</param>
        public void Quad((double R, double Y) low, (double R, double Y) high, int segment, (double Out, double Up) normal, bool smooth)
        {
            double first = 2.0 * Math.PI * segment / Segments;
            double second = 2.0 * Math.PI * (segment + 1) / Segments;
            double middle = (first + second) / 2.0;
            int start = _positions.Count;
            foreach ((double angle, (double R, double Y) point) in new[] { (first, low), (second, low), (second, high), (first, high) })
            {
                double facing = smooth ? angle : middle;
                _positions.Add((point.R * Math.Cos(angle), point.Y, point.R * Math.Sin(angle)));
                _normals.Add((normal.Out * Math.Cos(facing), normal.Up, normal.Out * Math.Sin(facing)));
            }

            Triangle(start, start + 1, start + 2);
            Triangle(start, start + 2, start + 3);
        }

        /// <summary>Adds a flat disk.</summary>
        /// <param name="radius">The radius.</param>
        /// <param name="height">The height.</param>
        /// <param name="up">Whether it faces up or down.</param>
        public void Disk(double radius, double height, bool up)
        {
            (double X, double Y, double Z) normal = (0.0, up ? 1.0 : -1.0, 0.0);
            int center = _positions.Count;
            _positions.Add((0.0, height, 0.0));
            _normals.Add(normal);
            for (int segment = 0; segment < Segments; segment++)
            {
                double angle = 2.0 * Math.PI * segment / Segments;
                _positions.Add((radius * Math.Cos(angle), height, radius * Math.Sin(angle)));
                _normals.Add(normal);
            }

            for (int segment = 0; segment < Segments; segment++)
            {
                Triangle(center, center + 1 + segment, center + 1 + ((segment + 1) % Segments));
            }
        }

        /// <summary>Adds a triangle, turned so that it is clockwise seen from the side that its normals face.</summary>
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
