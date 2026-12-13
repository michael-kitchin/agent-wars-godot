using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>The azimuthal equidistant projection on a sphere.</summary>
/// <remarks>
/// <para>Purpose: Distances and bearings from the center are true. Battles use it, because a battle hex can hold a pole or straddle 180 degrees, and Miller stretches hexes sideways near the poles.</para>
/// <para>When to use: For a battle frame, centered on its hex.</para>
/// <para>Expected outcome: X runs east and Y north of the center. The center itself maps to the origin, without a division by zero.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AzimuthalProjection : IMapProjection
{
    /// <summary>The center's latitude in radians.</summary>
    /// <remarks>
    /// <para>Purpose: Saved so each call does not convert it again.</para>
    /// <para>When to use: By both directions.</para>
    /// <para>Expected outcome: Radians.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _centerLatitude;

    /// <summary>The center's longitude in radians.</summary>
    /// <remarks>
    /// <para>Purpose: Saved so each call does not convert it again.</para>
    /// <para>When to use: By both directions.</para>
    /// <para>Expected outcome: Radians.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _centerLongitude;

    /// <summary>Creates the projection around a center.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the point that maps to the origin.</para>
    /// <para>When to use: Once for each battle.</para>
    /// <para>Expected outcome: A projection centered there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="center">The center of the projection.</param>
    public AzimuthalProjection(LatLng center)
    {
        _centerLatitude = CylindricalMath.ToRadians(center.Latitude);
        _centerLongitude = CylindricalMath.ToRadians(center.Longitude);
    }

    /// <inheritdoc/>
    public double MaxAbsLatitude => 90.0;

    /// <inheritdoc/>
    public bool IsCylindrical => false;

    /// <inheritdoc/>
    public PlanePoint Project(LatLng point)
    {
        double latitude = CylindricalMath.ToRadians(point.Latitude);
        double difference = CylindricalMath.ToRadians(point.Longitude) - _centerLongitude;
        double east = Math.Cos(latitude) * Math.Sin(difference);
        double north = (Math.Cos(_centerLatitude) * Math.Sin(latitude)) - (Math.Sin(_centerLatitude) * Math.Cos(latitude) * Math.Cos(difference));
        double cosine = (Math.Sin(_centerLatitude) * Math.Sin(latitude)) + (Math.Cos(_centerLatitude) * Math.Cos(latitude) * Math.Cos(difference));
        double sine = Math.Sqrt((east * east) + (north * north));
        if (sine < 1e-15)
        {
            return new PlanePoint(0, 0);
        }

        double scale = Math.Atan2(sine, cosine) / sine;
        return new PlanePoint(east * scale, north * scale);
    }

    /// <inheritdoc/>
    public LatLng Unproject(PlanePoint point)
    {
        double distance = Math.Sqrt((point.X * point.X) + (point.Y * point.Y));
        if (distance < 1e-15)
        {
            return new LatLng(CylindricalMath.ToDegrees(_centerLatitude), CylindricalMath.WrapLongitude(CylindricalMath.ToDegrees(_centerLongitude)));
        }

        double sine = Math.Sin(distance);
        double cosine = Math.Cos(distance);
        double latitude = Math.Asin(Math.Clamp((cosine * Math.Sin(_centerLatitude)) + (point.Y * sine * Math.Cos(_centerLatitude) / distance), -1.0, 1.0));
        double longitude = _centerLongitude + Math.Atan2(point.X * sine, (distance * Math.Cos(_centerLatitude) * cosine) - (point.Y * Math.Sin(_centerLatitude) * sine));
        return new LatLng(CylindricalMath.ToDegrees(latitude), CylindricalMath.WrapLongitude(CylindricalMath.ToDegrees(longitude)));
    }
}
