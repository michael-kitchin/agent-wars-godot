using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>One corner of a front line strip.</summary>
/// <remarks>
/// <para>Purpose: What the mesh and its shader need at the corner.</para>
/// <para>When to use: Made by <see cref="FrontLineStrips.Build"/>.</para>
/// <para>Expected outcome: A place on the ground plane in world units, the way along the edge from 0 to <see cref="FrontLineStrips.AlongLength"/>, the way across from -1 to 1 and the share of the way from 0 to 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world x.</param>
/// <param name="Z">The world z.</param>
/// <param name="Along">The way along the edge.</param>
/// <param name="Across">The way across the strip, 0 in the middle.</param>
/// <param name="Share">The share of the way along the edge.</param>
public readonly record struct FrontLineVertex(double X, double Z, double Along, double Across, double Share);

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
/// <para>Expected outcome: One strip along each edge, <see cref="Pieces"/> pieces long and <see cref="Lanes"/> wide, so that it follows the relief.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FrontLineStrips
{
    /// <summary>The pieces along a strip.</summary>
    public const int Pieces = 16;

    /// <summary>The pieces across a strip.</summary>
    public const int Lanes = 4;

    /// <summary>The half width of a strip as a share of the edge's length.</summary>
    public const double HalfWidthShare = 0.24;

    /// <summary>The way along at a strip's far end, which the shader's noise runs over.</summary>
    public const double AlongLength = 8.0;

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
        foreach (HexEdge edge in edges)
        {
            ImmutableArray<LatLng> boundary = HexGrid.EdgeBoundary(edge);
            WorldPoint from = frame.WorldAt(boundary[0]);
            WorldPoint to = frame.WorldAt(boundary[^1]);
            double toX = frame.Wraps ? to.X - (Math.Round((to.X - from.X) / frame.WorldWidth) * frame.WorldWidth) : to.X;
            double middle = (from.X + toX) / 2.0;
            int column = TerrainColumns.IndexOf(frame, middle);
            double shift = TerrainColumns.WidthsFromHome(frame, middle) * frame.WorldWidth;
            if (!columns.TryGetValue(column, out (List<FrontLineVertex> Vertices, List<int> Indices) strips))
            {
                columns[column] = strips = ([], []);
            }

            Add(strips.Vertices, strips.Indices, new WorldPoint(from.X - shift, from.Z), new WorldPoint(toX - shift, to.Z));
        }

        return [.. columns.Select(pair => new FrontLineColumn(pair.Key, [.. pair.Value.Vertices], [.. pair.Value.Indices]))];
    }

    /// <summary>Adds one strip between two ends.</summary>
    /// <param name="vertices">The column's corners.</param>
    /// <param name="indices">The column's triangles.</param>
    /// <param name="from">One end of the edge.</param>
    /// <param name="to">The other end, on the same side of the world.</param>
    private static void Add(List<FrontLineVertex> vertices, List<int> indices, WorldPoint from, WorldPoint to)
    {
        double x = to.X - from.X;
        double z = to.Z - from.Z;
        double length = Math.Sqrt((x * x) + (z * z));
        if (length <= 0.0)
        {
            return;
        }

        // The side is the edge turned a quarter, so it has the edge's length before it is scaled.
        double sideX = -z * HalfWidthShare;
        double sideZ = x * HalfWidthShare;
        int first = vertices.Count;
        for (int piece = 0; piece <= Pieces; piece++)
        {
            double share = (double)piece / Pieces;
            for (int lane = 0; lane <= Lanes; lane++)
            {
                double across = (2.0 * lane / Lanes) - 1.0;
                vertices.Add(new FrontLineVertex(from.X + (x * share) + (sideX * across), from.Z + (z * share) + (sideZ * across), share * AlongLength, across, share));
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
}
