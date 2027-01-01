using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>One corner of a front line strip.</summary>
/// <remarks>
/// <para>Purpose: What the mesh and its shader need at the corner.</para>
/// <para>When to use: Made by <see cref="FrontLineStrips.Build"/>.</para>
/// <para>Expected outcome: A place on the ground plane in world units, the way across from -1 to 1, and for each end of the edge the way from it in half widths, which is negative beyond a loose end and <see cref="FrontLineStrips.Joined"/> or more at an end that another line continues.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world x.</param>
/// <param name="Z">The world z.</param>
/// <param name="FromStart">The way from the start of the edge.</param>
/// <param name="Across">The way across the strip, 0 in the middle.</param>
/// <param name="FromEnd">The way from the end of the edge.</param>
public readonly record struct FrontLineVertex(double X, double Z, double FromStart, double Across, double FromEnd);

/// <summary>The strips of one terrain column.</summary>
/// <remarks>
/// <para>Purpose: One mesh for each column lets the strips follow the columns across the date line.</para>
/// <para>When to use: Made by <see cref="FrontLineStrips.Build"/>.</para>
/// <para>Expected outcome: The corners of every strip of the column and the triangles between them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The terrain column.</param>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">The triangles, three corners each.</param>
public sealed record FrontLineColumn(int Column, ImmutableArray<FrontLineVertex> Vertices, ImmutableArray<int> Indices);

/// <summary>Turns front line edges into flat strips along them.</summary>
/// <remarks>
/// <para>Purpose: The geometry is worked out apart from Godot, so that tests can check it.</para>
/// <para>When to use: When the set of front line edges changes.</para>
/// <para>Expected outcome: One strip along each edge, <see cref="Pieces"/> pieces long and <see cref="Lanes"/> wide, so that it follows the relief. Strips that meet at a corner share their joint line, so that they cover it once with no overlap and no gap, and a loose end reaches half a width past its corner for a round cap.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FrontLineStrips
{
    /// <summary>The pieces along a strip.</summary>
    public const int Pieces = 16;

    /// <summary>The pieces across a strip.</summary>
    public const int Lanes = 4;

    /// <summary>The half width of a strip as a share of the edge's length.</summary>
    public const double HalfWidthShare = 0.12;

    /// <summary>The way from an end that another line continues, far past anything that the shader fades.</summary>
    public const double Joined = 100.0;

    /// <summary>Two ends this near, in edge lengths, are one corner.</summary>
    private const double CornerTolerance = 0.05;

    /// <summary>Builds the strips of a set of edges.</summary>
    /// <remarks>
    /// <para>Purpose: On a map that wraps, the two ends of an edge can lie on opposite sides of the world, so the far end is brought to the near one's side, the column is chosen by the middle and its whole world widths are taken off.</para>
    /// <para>When to use: With the surface of the map or battle that the edges are on.</para>
    /// <para>Expected outcome: The columns that hold a strip, in column order, each with its strips in the order of the edges.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="edges">The edges.</param>
    /// <returns>The columns.</returns>
    public static ImmutableArray<FrontLineColumn> Build(SurfaceFrame frame, IEnumerable<HexEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(edges);
        SortedDictionary<int, (List<FrontLineVertex> Vertices, List<int> Indices)> columns = [];
        List<(WorldPoint From, WorldPoint To)> lines = [.. edges.Select(edge => LineOf(frame, edge)).Where(line => LengthOf(line.From, line.To) > 0.0)];
        foreach ((WorldPoint from, WorldPoint to) in lines)
        {
            double middle = (from.X + to.X) / 2.0;
            int column = TerrainColumns.IndexOf(frame, middle);
            double shift = TerrainColumns.WidthsFromHome(frame, middle) * frame.WorldWidth;
            if (!columns.TryGetValue(column, out (List<FrontLineVertex> Vertices, List<int> Indices) strips))
            {
                columns[column] = strips = ([], []);
            }

            Joint start = Joint.At(frame, lines, from, to);
            Joint end = Joint.At(frame, lines, to, from);
            Add(strips.Vertices, strips.Indices, (new WorldPoint(from.X - shift, from.Z), new WorldPoint(to.X - shift, to.Z)), (start, end));
        }

        return [.. columns.Select(pair => new FrontLineColumn(pair.Key, [.. pair.Value.Vertices], [.. pair.Value.Indices]))];
    }

    /// <summary>The two ends of an edge on the world plane, the far one brought to the near one's side of a map that wraps.</summary>
    /// <param name="frame">The surface frame.</param>
    /// <param name="edge">The edge.</param>
    private static (WorldPoint From, WorldPoint To) LineOf(SurfaceFrame frame, HexEdge edge)
    {
        ImmutableArray<LatLng> boundary = HexGrid.EdgeBoundary(edge);
        WorldPoint from = frame.WorldAt(boundary[0]);
        WorldPoint to = frame.WorldAt(boundary[^1]);
        return (from, new WorldPoint(from.X + Across(frame, from, to), to.Z));
    }

    /// <summary>The way east from one point to another, the short way round on a map that wraps.</summary>
    /// <param name="frame">The surface frame.</param>
    /// <param name="from">The first point.</param>
    /// <param name="to">The second point.</param>
    private static double Across(SurfaceFrame frame, WorldPoint from, WorldPoint to) =>
        frame.Wraps ? Math.IEEERemainder(to.X - from.X, frame.WorldWidth) : to.X - from.X;

    /// <summary>The length of a line on the world plane.</summary>
    /// <param name="from">One end.</param>
    /// <param name="to">The other end.</param>
    private static double LengthOf(WorldPoint from, WorldPoint to) => Math.Sqrt(((to.X - from.X) * (to.X - from.X)) + ((to.Z - from.Z) * (to.Z - from.Z)));

    /// <summary>Adds one strip between two ends.</summary>
    /// <param name="vertices">The column's corners.</param>
    /// <param name="indices">The column's triangles.</param>
    /// <param name="line">The ends of the edge, on the same side of the world.</param>
    /// <param name="joints">What meets the strip at each end.</param>
    private static void Add(List<FrontLineVertex> vertices, List<int> indices, (WorldPoint From, WorldPoint To) line, (Joint Start, Joint End) joints)
    {
        double length = LengthOf(line.From, line.To);
        double alongX = (line.To.X - line.From.X) / length;
        double alongZ = (line.To.Z - line.From.Z) / length;
        double half = length * HalfWidthShare;
        int first = vertices.Count;
        for (int piece = 0; piece <= Pieces; piece++)
        {
            double share = (double)piece / Pieces;
            for (int lane = 0; lane <= Lanes; lane++)
            {
                double across = (2.0 * lane / Lanes) - 1.0;

                // Where this lane starts and stops, as a way along the edge from its first corner. The far end looks back along the edge, so its sides are the other way round.
                double start = joints.Start.Back(across) * half;
                double stop = length - (joints.End.Back(-across) * half);
                double at = start + ((stop - start) * share);
                double fromStart = joints.Start.IsLoose ? at / half : Joined + (at / half);
                double fromEnd = joints.End.IsLoose ? (length - at) / half : Joined + ((length - at) / half);
                vertices.Add(new FrontLineVertex(
                    line.From.X + (alongX * at) - (alongZ * half * across),
                    line.From.Z + (alongZ * at) + (alongX * half * across),
                    fromStart,
                    across,
                    fromEnd));
            }
        }

        for (int piece = 0; piece < Pieces; piece++)
        {
            for (int lane = 0; lane < Lanes; lane++)
            {
                int near = first + (piece * (Lanes + 1)) + lane;
                int far = near + Lanes + 1;
                indices.AddRange([near, far, near + 1, near + 1, far, far + 1]);
            }
        }
    }

    /// <summary>What meets a strip at one end: how far each side of it stops short of the corner.</summary>
    /// <param name="Left">How far the side to the left of the way out from the corner stops short, in half widths, negative past it, or null for no line on that side.</param>
    /// <param name="Right">The same for the side to the right.</param>
    private readonly record struct Joint(double? Left, double? Right)
    {
        /// <summary>Whether no other line goes on from the corner.</summary>
        public bool IsLoose => Left is null && Right is null;

        /// <summary>Finds the lines that meet at a corner.</summary>
        /// <param name="frame">The surface frame.</param>
        /// <param name="lines">Every line.</param>
        /// <param name="corner">The corner.</param>
        /// <param name="other">The other end of the strip's own edge.</param>
        public static Joint At(SurfaceFrame frame, List<(WorldPoint From, WorldPoint To)> lines, WorldPoint corner, WorldPoint other)
        {
            double ownX = Across(frame, corner, other);
            double ownZ = other.Z - corner.Z;
            double own = Math.Sqrt((ownX * ownX) + (ownZ * ownZ));
            double? left = null;
            double? right = null;
            foreach ((WorldPoint from, WorldPoint to) in lines)
            {
                bool fromHere = Near(frame, corner, from, own);
                if (!fromHere && !Near(frame, corner, to, own))
                {
                    continue;
                }

                WorldPoint far = fromHere ? to : from;
                double x = Across(frame, corner, far);
                double z = far.Z - corner.Z;
                double length = Math.Sqrt((x * x) + (z * z));
                double cosine = ((ownX * x) + (ownZ * z)) / (own * length);
                double sine = ((ownX * z) - (ownZ * x)) / (own * length);

                // The strip's own edge, which runs the same way, is no neighbor.
                if (cosine > 0.99)
                {
                    continue;
                }

                // A side stops short where its outline crosses the neighbor's. Each line is as wide as its own edge is long, so both strips stop at the same point.
                double back = Math.Abs(sine) < 1e-6 ? 0.0 : ((length / own) + cosine) / Math.Abs(sine);
                if (sine > 0.0)
                {
                    left = back;
                }
                else
                {
                    right = back;
                }
            }

            return new Joint(left, right);
        }

        /// <summary>How far a lane stops short of the corner, in half widths.</summary>
        /// <param name="across">The lane, positive to the left of the way out from the corner.</param>
        public double Back(double across)
        {
            if (IsLoose)
            {
                return -1.0;
            }

            // A side with no line of its own goes on past the corner as far as the other side stops short, so that the joint stays one straight line.
            double side = across > 0.0 ? Left ?? -Right!.Value : Right ?? -Left!.Value;
            return Math.Abs(across) * side;
        }

        /// <summary>Tells whether two line ends are the same corner.</summary>
        /// <remarks>
        /// <para>Purpose: The corners of neighboring edges can differ by a rounding error.</para>
        /// <para>When to use: By <see cref="At"/>.</para>
        /// <para>Expected outcome: True when they are within <see cref="CornerTolerance"/> of the edge's length, by the short way round a map that wraps.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="frame">The surface frame.</param>
        /// <param name="corner">The corner.</param>
        /// <param name="point">The other line's end.</param>
        /// <param name="length">The length of the edge.</param>
        private static bool Near(SurfaceFrame frame, WorldPoint corner, WorldPoint point, double length)
        {
            double x = Across(frame, corner, point);
            double z = point.Z - corner.Z;
            return (x * x) + (z * z) < length * length * CornerTolerance * CornerTolerance;
        }
    }
}
