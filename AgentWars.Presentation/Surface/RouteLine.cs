using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>One piece of a route that lies in one terrain column.</summary>
/// <remarks>
/// <para>Purpose: The points are in the column's home coordinates, so a ribbon that is a child of the column moves with the ground under it. Adding <c>WidthsFromHome</c> world widths to the X of a point gives its unwrapped X, so neighbours can be compared.</para>
/// <para>When to use: As the output of <see cref="RouteLine.Build"/>.</para>
/// <para>Expected outcome: At least two points.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The terrain column.</param>
/// <param name="WidthsFromHome">The number of world widths between home and unwrapped X.</param>
/// <param name="Points">The points: X, height and Z in world units.</param>
public sealed record RoutePart(int Column, int WidthsFromHome, ImmutableArray<(double X, double Y, double Z)> Points);

/// <summary>Turns a list of hexes into pieces of a line that follows the ground.</summary>
/// <remarks>
/// <para>Purpose: Splits each leg between hex centers into pieces of about 1 unit along the great circle, aligns each longitude to the one before it, and lifts the line 0.4 units above the ground. It also cuts the line where it passes from one terrain column to the next, so no ribbon has to move as one piece: a route a quarter of the world long would otherwise jump while one of its ends is in view.</para>
/// <para>When to use: When the sample route loads, and again when the exaggeration changes.</para>
/// <para>Expected outcome: Parts that join without a gap, also across 180 degrees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RouteLine
{
    /// <summary>The height of the line above the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the ribbon off the ground.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 0.4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Lift = 0.4;

    /// <summary>The length of a piece in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Short enough to follow relief.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double PieceLength = 1.0;

    /// <summary>Builds the parts of a route.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules in the class comment.</para>
    /// <para>When to use: After the ground is known.</para>
    /// <para>Expected outcome: The parts in order along the route. Empty for fewer than two hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="route">The hexes of the route in order.</param>
    public static ImmutableArray<RoutePart> Build(DrawnGround ground, IReadOnlyList<HexCell> route) =>
        Build(ground, [.. route.Select(HexGrid.Center)]);

    /// <summary>Builds the parts of a line through points on the sphere.</summary>
    /// <remarks>
    /// <para>Purpose: The reach outline of an aim is a loop of points that are not hex centers. It follows the same rules as a route: great circles between points, cut at the columns.</para>
    /// <para>When to use: After the ground is known.</para>
    /// <para>Expected outcome: The parts in order along the line. Empty for fewer than two points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="points">The points of the line in order.</param>
    public static ImmutableArray<RoutePart> Build(DrawnGround ground, IReadOnlyList<LatLng> points)
    {
        if (points.Count < 2)
        {
            return [];
        }

        return Cut(ground, Unwrapped(ground.Surface.Frame, points));
    }

    /// <summary>Gives the place of something that travels a route's leg.</summary>
    /// <remarks>
    /// <para>Purpose: A moving coin must stay on its line, and a long line is a great circle, which curves on the map.</para>
    /// <para>When to use: For every mover of a frame.</para>
    /// <para>Expected outcome: The start at 0, the end at 1, and a point of the line from <see cref="Build(DrawnGround, IReadOnlyList{HexCell})"/> between them, in the map's home width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="from">The leg's first hex.</param>
    /// <param name="to">The leg's last hex.</param>
    /// <param name="fraction">How much of the leg is done, from 0 to 1.</param>
    public static WorldPoint PointBetween(SurfaceFrame frame, HexCell from, HexCell to, double fraction) =>
        frame.WorldAt(GreatCircle.PointAt(HexGrid.Center(from), HexGrid.Center(to), fraction));

    /// <summary>Gives the unwrapped world points of the route.</summary>
    /// <remarks>
    /// <para>Purpose: Subdivides each leg along the great circle, and picks for each point the copy of the world nearest the one before it. A frame that does not wrap has one copy, and <see cref="SurfaceFrame.WorldAt"/> already aligns longitudes to its middle, so a region that crosses 180 degrees needs nothing more.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A continuous polyline in world X and Z.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="route">The hexes.</param>
    private static List<(double X, double Z)> Unwrapped(SurfaceFrame frame, IReadOnlyList<LatLng> route)
    {
        List<(double X, double Z)> points = [];
        WorldPoint first = frame.WorldAt(route[0]);
        points.Add((first.X, first.Z));
        for (int leg = 1; leg < route.Count; leg++)
        {
            LatLng from = route[leg - 1];
            LatLng to = route[leg];
            double angle = GreatCircle.AngleBetween(from, to);
            WorldPoint end = frame.WorldAt(to);
            double length = Math.Sqrt(Math.Pow(end.X - points[^1].X, 2) + Math.Pow(end.Z - points[^1].Z, 2));
            int pieces = Math.Max(1, (int)Math.Ceiling(Math.Max(length, angle * frame.UnitsPerPlane) / PieceLength));
            for (int piece = 1; piece <= pieces; piece++)
            {
                WorldPoint point = frame.WorldAt(GreatCircle.PointAt(from, to, (double)piece / pieces));
                double widths = frame.Wraps ? Math.Round((point.X - points[^1].X) / frame.WorldWidth) : 0.0;
                points.Add((point.X - (widths * frame.WorldWidth), point.Z));
            }
        }

        return points;
    }

    /// <summary>Cuts a polyline at the column edges and lifts it onto the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Each piece of a leg that crosses a column edge is split at the edge, and each part holds the points of one column. The cut point is shared by both parts.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Parts that join at their ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="path">The unwrapped points.</param>
    private static ImmutableArray<RoutePart> Cut(DrawnGround ground, List<(double X, double Z)> path)
    {
        SurfaceFrame frame = ground.Surface.Frame;
        double columnWidth = frame.WorldWidth / TerrainColumns.Count;
        ImmutableArray<RoutePart>.Builder parts = ImmutableArray.CreateBuilder<RoutePart>();
        List<(double X, double Y, double Z)> current = [];
        int column = -1;
        int widths = 0;

        void Flush()
        {
            if (current.Count >= 2)
            {
                parts.Add(new RoutePart(column, widths, [.. current.Select(point => (point.X - (widths * frame.WorldWidth), point.Y, point.Z))]));
            }

            current = [];
        }

        void Add(double x, double z)
        {
            current.Add((x, ground.HeightAt(x, z) + Lift, z));
        }

        for (int index = 0; index < path.Count; index++)
        {
            (double x, double z) = path[index];
            if (index == 0)
            {
                column = TerrainColumns.IndexOf(frame, x);
                widths = TerrainColumns.WidthsFromHome(frame, x);
                Add(x, z);
                continue;
            }

            (double previousX, double previousZ) = path[index - 1];
            double fromEdge = Math.Floor(((previousX / columnWidth) + (TerrainColumns.Count / 2.0)));
            double toEdge = Math.Floor(((x / columnWidth) + (TerrainColumns.Count / 2.0)));
            int step = toEdge > fromEdge ? 1 : -1;
            for (double edge = fromEdge + (step > 0 ? 1 : 0); step > 0 ? edge <= toEdge : edge > toEdge; edge += step)
            {
                double edgeX = (edge - (TerrainColumns.Count / 2.0)) * columnWidth;
                double fraction = (edgeX - previousX) / (x - previousX);
                double edgeZ = previousZ + (fraction * (z - previousZ));
                Add(edgeX, edgeZ);
                Flush();
                int next = step > 0 ? (int)edge : (int)edge - 1;
                column = ((next % TerrainColumns.Count) + TerrainColumns.Count) % TerrainColumns.Count;
                widths = (int)Math.Floor(next / (double)TerrainColumns.Count);
                if (!frame.Wraps)
                {
                    column = Math.Clamp(next, 0, TerrainColumns.Count - 1);
                    widths = 0;
                }

                Add(edgeX, edgeZ);
            }

            Add(x, z);
        }

        Flush();
        return parts.ToImmutable();
    }
}
