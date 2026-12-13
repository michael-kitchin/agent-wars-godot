using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>The shortest line between two points on the globe.</summary>
/// <remarks>
/// <para>Purpose: A hex edge and a leg of a route are straight on the globe and curved on a map, so both are cut into pieces along this line before they are projected.</para>
/// <para>When to use: When something that joins two points has to follow the globe.</para>
/// <para>Expected outcome: Angles in radians and points in degrees, on a sphere.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class GreatCircle
{
    /// <summary>Gives the angle between two points, in radians.</summary>
    /// <remarks>
    /// <para>Purpose: The length of the line on a globe of radius 1.</para>
    /// <para>When to use: To decide how many pieces a line needs.</para>
    /// <para>Expected outcome: A value from 0 to pi.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The first point.</param>
    /// <param name="end">The second point.</param>
    public static double AngleBetween(LatLng start, LatLng end)
    {
        (double ax, double ay, double az) = UnitVector(start);
        (double bx, double by, double bz) = UnitVector(end);
        return Math.Acos(Math.Clamp((ax * bx) + (ay * by) + (az * bz), -1.0, 1.0));
    }

    /// <summary>Gives the point a fraction of the way along the line.</summary>
    /// <remarks>
    /// <para>Purpose: Spherical interpolation, which also works across 180 degrees and over a pole.</para>
    /// <para>When to use: For each piece of an edge or a leg.</para>
    /// <para>Expected outcome: A point with its longitude from -180 to 180. The start itself when both points are the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The first point.</param>
    /// <param name="end">The second point.</param>
    /// <param name="fraction">The fraction from 0 to 1.</param>
    public static LatLng PointAt(LatLng start, LatLng end, double fraction)
    {
        double angle = AngleBetween(start, end);
        if (angle < 1e-12)
        {
            return start;
        }

        (double ax, double ay, double az) = UnitVector(start);
        (double bx, double by, double bz) = UnitVector(end);
        double startWeight = Math.Sin((1.0 - fraction) * angle) / Math.Sin(angle);
        double endWeight = Math.Sin(fraction * angle) / Math.Sin(angle);
        double x = (startWeight * ax) + (endWeight * bx);
        double y = (startWeight * ay) + (endWeight * by);
        double z = (startWeight * az) + (endWeight * bz);
        return new LatLng(CylindricalMath.ToDegrees(Math.Atan2(z, Math.Sqrt((x * x) + (y * y)))), CylindricalMath.ToDegrees(Math.Atan2(y, x)));
    }

    /// <summary>Turns a latitude and longitude into a vector of length 1.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the two functions above use plain vector math.</para>
    /// <para>When to use: By <see cref="AngleBetween"/> and <see cref="PointAt"/>.</para>
    /// <para>Expected outcome: X toward 0 degrees longitude, Y toward 90 degrees east and Z toward the north pole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point in degrees.</param>
    private static (double X, double Y, double Z) UnitVector(LatLng point)
    {
        double latitude = CylindricalMath.ToRadians(point.Latitude);
        double longitude = CylindricalMath.ToRadians(point.Longitude);
        return (Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
    }
}
