using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>Cuts ground lines down to the part near a point.</summary>
/// <remarks>
/// <para>Purpose: A battle's frame is azimuthal, so a segment between two points on the far side of the Earth would be drawn straight across the battle. Only the runs of segments that come near the battle are kept, and one more point at each end of a run, so that the line still leaves the area in the right direction.</para>
/// <para>When to use: Before <see cref="LineTiles.Build"/> on a battle's frame.</para>
/// <para>Expected outcome: Lines that never hold a segment with both ends and its whole arc outside the radius.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LinesNear
{
    /// <summary>Keeps the runs of each line that come near a center.</summary>
    /// <remarks>
    /// <para>Purpose: A segment counts as near when its great-circle arc passes within the radius, so a long segment whose ends are both outside still stays when it crosses the area. A line that passes twice gives two runs.</para>
    /// <para>When to use: When the battle scene gets its lines.</para>
    /// <para>Expected outcome: The runs, each a line of the same kind with at least two points. A line with no near segment gives none.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the lines are null.</para>
    /// </remarks>
    /// <param name="lines">The lines to cut.</param>
    /// <param name="center">The point to stay near.</param>
    /// <param name="radiusKilometers">How near, in kilometers over the ground.</param>
    public static ImmutableArray<GroundLine> Within(IEnumerable<GroundLine> lines, LatLng center, double radiusKilometers)
    {
        ArgumentNullException.ThrowIfNull(lines);
        double radius = radiusKilometers / MapScale.EarthRadiusKilometers;
        (double X, double Y, double Z) middle = Vector(center);
        ImmutableArray<GroundLine>.Builder runs = ImmutableArray.CreateBuilder<GroundLine>();
        foreach (GroundLine line in lines)
        {
            int start = -1;
            for (int index = 1; index < line.Points.Length; index++)
            {
                bool near = AngleToArc(middle, line.Points[index - 1], line.Points[index]) <= radius;
                if (near && start < 0)
                {
                    start = index - 1;
                }

                if (!near && start >= 0)
                {
                    runs.Add(new GroundLine(line.Kind, line.Points.RemoveRange(index, line.Points.Length - index).RemoveRange(0, start)));
                    start = -1;
                }
            }

            if (start >= 0)
            {
                runs.Add(new GroundLine(line.Kind, line.Points.RemoveRange(0, start)));
            }
        }

        return runs.ToImmutable();
    }

    /// <summary>Gives the angle from a point to the shorter arc between two others.</summary>
    /// <remarks>
    /// <para>Purpose: The test of <see cref="Within"/>.</para>
    /// <para>When to use: For each segment.</para>
    /// <para>Expected outcome: The angle in radians, from 0 to pi.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point as a vector of length 1.</param>
    /// <param name="from">The arc's start.</param>
    /// <param name="to">The arc's end.</param>
    private static double AngleToArc((double X, double Y, double Z) point, LatLng from, LatLng to)
    {
        (double X, double Y, double Z) a = Vector(from);
        (double X, double Y, double Z) b = Vector(to);
        double ends = Math.Min(Angle(point, a), Angle(point, b));
        (double X, double Y, double Z) normal = Cross(a, b);
        double length = Math.Sqrt(Dot(normal, normal));
        if (length < 1e-12)
        {
            return ends;
        }

        normal = (normal.X / length, normal.Y / length, normal.Z / length);
        double off = Dot(point, normal);
        (double X, double Y, double Z) foot = (point.X - (off * normal.X), point.Y - (off * normal.Y), point.Z - (off * normal.Z));
        double footLength = Math.Sqrt(Dot(foot, foot));
        if (footLength < 1e-12)
        {
            return ends;
        }

        foot = (foot.X / footLength, foot.Y / footLength, foot.Z / footLength);
        bool inside = Dot(Cross(a, foot), normal) >= 0 && Dot(Cross(foot, b), normal) >= 0;
        return inside ? Math.Asin(Math.Min(1.0, Math.Abs(off))) : ends;
    }

    /// <summary>Gives the angle between two vectors of length 1.</summary>
    /// <remarks>
    /// <para>Purpose: The distance to an end of an arc.</para>
    /// <para>When to use: By <see cref="AngleToArc"/>.</para>
    /// <para>Expected outcome: The angle in radians.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first vector.</param>
    /// <param name="right">The second vector.</param>
    private static double Angle((double X, double Y, double Z) left, (double X, double Y, double Z) right) =>
        Math.Atan2(Math.Sqrt(Dot(Cross(left, right), Cross(left, right))), Dot(left, right));

    /// <summary>Gives the dot product of two vectors.</summary>
    /// <remarks>
    /// <para>Purpose: Plain vector math.</para>
    /// <para>When to use: By the arc test.</para>
    /// <para>Expected outcome: The product.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first vector.</param>
    /// <param name="right">The second vector.</param>
    private static double Dot((double X, double Y, double Z) left, (double X, double Y, double Z) right) => (left.X * right.X) + (left.Y * right.Y) + (left.Z * right.Z);

    /// <summary>Gives the cross product of two vectors.</summary>
    /// <remarks>
    /// <para>Purpose: Plain vector math.</para>
    /// <para>When to use: By the arc test.</para>
    /// <para>Expected outcome: The product.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first vector.</param>
    /// <param name="right">The second vector.</param>
    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) left, (double X, double Y, double Z) right) =>
        ((left.Y * right.Z) - (left.Z * right.Y), (left.Z * right.X) - (left.X * right.Z), (left.X * right.Y) - (left.Y * right.X));

    /// <summary>Turns a latitude and longitude into a vector of length 1.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the arc test use plain vector math.</para>
    /// <para>When to use: For each point.</para>
    /// <para>Expected outcome: X toward 0 degrees longitude, Y toward 90 degrees east and Z toward the north pole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point in degrees.</param>
    private static (double X, double Y, double Z) Vector(LatLng point)
    {
        double latitude = CylindricalMath.ToRadians(point.Latitude);
        double longitude = CylindricalMath.ToRadians(point.Longitude);
        return (Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
    }
}
