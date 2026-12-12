using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>The Web Mercator projection.</summary>
/// <remarks>
/// <para>Purpose: x = λ and y = ln tan(π/4 + φ/2), as the basemap tiles and the reference map use. It stops at 85.05 degrees.</para>
/// <para>When to use: When the map is drawn in Web Mercator.</para>
/// <para>Expected outcome: A projection whose round trip is exact within 1e-9 degrees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WebMercatorProjection : IMapProjection
{
    /// <inheritdoc/>
    public double MaxAbsLatitude => WebMercator.MaxAbsLatitude;

    /// <inheritdoc/>
    public bool IsCylindrical => true;

    /// <inheritdoc/>
    public PlanePoint Project(LatLng point)
    {
        double latitude = Math.Clamp(point.Latitude, -MaxAbsLatitude, MaxAbsLatitude);
        return new PlanePoint(CylindricalMath.ToRadians(point.Longitude), Math.Log(Math.Tan((Math.PI / 4.0) + (CylindricalMath.ToRadians(latitude) / 2.0))));
    }

    /// <inheritdoc/>
    public LatLng Unproject(PlanePoint point) =>
        new(CylindricalMath.ToDegrees((2.0 * Math.Atan(Math.Exp(point.Y))) - (Math.PI / 2.0)), CylindricalMath.WrapLongitude(CylindricalMath.ToDegrees(point.X)));
}
