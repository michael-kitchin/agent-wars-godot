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
    public static ImmutableArray<RoutePart> Build(DrawnGround ground, IReadOnlyList<HexCell> route)
    {
        if (route.Count < 2)
        {
            return [];
        }

        SurfaceFrame frame = ground.Surface.Frame;
        List<(double X, double Z)> path = Unwrapped(frame, route);
        return Cut(ground, path);
    }

    /// <summary>Gives the unwrapped world points of the route.</summary>
    /// <remarks>
    /// <para>Purpose: Subdivides each leg along the great circle, and picks for each point the copy of the world nearest the one before it.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A continuous polyline in world X and Z.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="route">The hexes.</param>
    private static List<(double X, double Z)> Unwrapped(SurfaceFrame frame, IReadOnlyList<HexCell> route)
    {
        List<(double X, double Z)> points = [];
        WorldPoint first = frame.WorldAt(HexGrid.Center(route[0]));
        points.Add((first.X, first.Z));
        for (int leg = 1; leg < route.Count; leg++)
        {
            LatLng from = HexGrid.Center(route[leg - 1]);
            LatLng to = HexGrid.Center(route[leg]);
            double angle = AngleBetween(from, to);
            WorldPoint end = frame.WorldAt(to);
            double length = Math.Sqrt(Math.Pow(end.X - points[^1].X, 2) + Math.Pow(end.Z - points[^1].Z, 2));
            int pieces = Math.Max(1, (int)Math.Ceiling(Math.Max(length, angle * frame.UnitsPerPlane) / PieceLength));
            for (int piece = 1; piece <= pieces; piece++)
            {
                LatLng point = Slerp(from, to, angle, (double)piece / pieces);
                PlanePoint plane = frame.Projection.Project(point);
                double x = (plane.X - frame.MiddleX) * frame.UnitsPerPlane;
                double z = -(plane.Y - frame.MiddleY) * frame.UnitsPerPlane;
                if (frame.Wraps)
                {
                    x -= Math.Round((x - points[^1].X) / frame.WorldWidth) * frame.WorldWidth;
                }

                points.Add((x, z));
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

    /// <summary>Gives the angle between two points on the globe, in radians.</summary>
    /// <remarks>
    /// <para>Purpose: The size of a leg.</para>
    /// <para>When to use: By <see cref="Unwrapped"/>.</para>
    /// <para>Expected outcome: A value from 0 to pi.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    private static double AngleBetween(LatLng a, LatLng b)
    {
        (double ax, double ay, double az) = Unit(a);
        (double bx, double by, double bz) = Unit(b);
        return Math.Acos(Math.Clamp((ax * bx) + (ay * by) + (az * bz), -1.0, 1.0));
    }

    /// <summary>Gives the point at a fraction of the great circle between two points.</summary>
    /// <remarks>
    /// <para>Purpose: Spherical interpolation, so that a leg follows the great circle.</para>
    /// <para>When to use: By <see cref="Unwrapped"/>.</para>
    /// <para>Expected outcome: A latitude and longitude on the circle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    /// <param name="angle">The angle between them.</param>
    /// <param name="fraction">The fraction from 0 to 1.</param>
    private static LatLng Slerp(LatLng a, LatLng b, double angle, double fraction)
    {
        if (angle < 1e-9)
        {
            return a;
        }

        (double ax, double ay, double az) = Unit(a);
        (double bx, double by, double bz) = Unit(b);
        double wa = Math.Sin((1.0 - fraction) * angle) / Math.Sin(angle);
        double wb = Math.Sin(fraction * angle) / Math.Sin(angle);
        double x = (wa * ax) + (wb * bx);
        double y = (wa * ay) + (wb * by);
        double z = (wa * az) + (wb * bz);
        return new LatLng(Math.Atan2(z, Math.Sqrt((x * x) + (y * y))) * 180.0 / Math.PI, Math.Atan2(y, x) * 180.0 / Math.PI);
    }

    /// <summary>Gives the unit vector of a latitude and longitude.</summary>
    /// <remarks>
    /// <para>Purpose: Helper of the great-circle functions.</para>
    /// <para>When to use: By <see cref="AngleBetween"/> and <see cref="Slerp"/>.</para>
    /// <para>Expected outcome: A vector of length 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    private static (double X, double Y, double Z) Unit(LatLng point)
    {
        double latitude = point.Latitude * Math.PI / 180.0;
        double longitude = point.Longitude * Math.PI / 180.0;
        return (Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
    }
}
