using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Map;

/// <summary>The Miller cylindrical projection.</summary>
/// <remarks>
/// <para>Purpose: x = λ and y = 1.25 ln tan(π/4 + 0.4φ). It stretches the poles less than Web Mercator and reaches 90 degrees.</para>
/// <para>When to use: When the map is drawn in Miller, which is the default of the proof.</para>
/// <para>Expected outcome: A projection whose round trip is exact within 1e-9 degrees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MillerProjection : IMapProjection
{
    /// <inheritdoc/>
    public double MaxAbsLatitude => 90.0;

    /// <inheritdoc/>
    public bool IsCylindrical => true;

    /// <inheritdoc/>
    public PlanePoint Project(LatLng point)
    {
        double latitude = CylindricalMath.ToRadians(Math.Clamp(point.Latitude, -MaxAbsLatitude, MaxAbsLatitude));
        return new PlanePoint(CylindricalMath.ToRadians(point.Longitude), 1.25 * Math.Log(Math.Tan((Math.PI / 4.0) + (0.4 * latitude))));
    }

    /// <inheritdoc/>
    public LatLng Unproject(PlanePoint point) =>
        new(CylindricalMath.ToDegrees(2.5 * (Math.Atan(Math.Exp(0.8 * point.Y)) - (Math.PI / 4.0))), CylindricalMath.WrapLongitude(CylindricalMath.ToDegrees(point.X)));
}
