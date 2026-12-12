using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the three map projections.</summary>
/// <remarks>
/// <para>Purpose: Proves round trips, hand-worked values, and the pole, the center and 180 degrees of the azimuthal projection.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProjectionTests
{
    /// <summary>Every projection returns the point it was given.</summary>
    /// <remarks>
    /// <para>Purpose: Project then unproject at many latitudes and longitudes, within 1e-9 degrees.</para>
    /// <para>When to use: Run after a change to a projection.</para>
    /// <para>Expected outcome: The same latitude and longitude.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">0 for Web Mercator, 1 for Miller.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CylindricalRoundTripsAreExact(int kind)
    {
        IMapProjection projection = kind == 0 ? new WebMercatorProjection() : new MillerProjection();
        foreach (double latitude in new[] { -84.0, -60.0, -30.0, -1.0, 0.0, 0.5, 20.0, 45.0, 70.0, 84.0 })
        {
            foreach (double longitude in new[] { -179.5, -90.0, -10.0, 0.0, 33.3, 120.0, 179.9 })
            {
                LatLng back = projection.Unproject(projection.Project(new LatLng(latitude, longitude)));
                Assert.Equal(latitude, back.Latitude, 9);
                Assert.Equal(longitude, back.Longitude, 9);
            }
        }
    }

    /// <summary>The worked values at 45 degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Miller at 45 degrees gives y of about 0.8428, and Web Mercator about 0.8814.</para>
    /// <para>When to use: Run after a change to a formula.</para>
    /// <para>Expected outcome: The values within 1e-4, and x equal to the longitude in radians.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ValuesAt45DegreesMatchTheHandWork()
    {
        Assert.Equal(0.8428, new MillerProjection().Project(new LatLng(45, 10)).Y, 4);
        Assert.Equal(0.8814, new WebMercatorProjection().Project(new LatLng(45, 10)).Y, 4);
        Assert.Equal(10 * Math.PI / 180.0, new MillerProjection().Project(new LatLng(45, 10)).X, 12);
    }

    /// <summary>Cylindrical projections clamp to their limit and wrap the longitude back.</summary>
    /// <remarks>
    /// <para>Purpose: Web Mercator stops at 85.05 degrees and Miller reaches 90. A plane X beyond a turn comes back inside -180 to 180.</para>
    /// <para>When to use: Run after a change to the limits.</para>
    /// <para>Expected outcome: Clamped latitudes and wrapped longitudes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LimitsClampAndLongitudesWrap()
    {
        var mercator = new WebMercatorProjection();
        Assert.Equal(WebMercator.MaxAbsLatitude, mercator.Unproject(mercator.Project(new LatLng(89, 0))).Latitude, 9);
        var miller = new MillerProjection();
        Assert.Equal(89.9, miller.Unproject(miller.Project(new LatLng(89.9, 0))).Latitude, 9);
        Assert.Equal(90.0, miller.MaxAbsLatitude);
        Assert.Equal(-170.0, mercator.Unproject(new PlanePoint(190 * Math.PI / 180.0, 0)).Longitude, 9);
        Assert.Equal(170.0, miller.Unproject(new PlanePoint(-190 * Math.PI / 180.0, 0)).Longitude, 9);
    }

    /// <summary>The azimuthal projection maps its center to the origin and round trips.</summary>
    /// <remarks>
    /// <para>Purpose: The center has no division by zero, and points on both sides of 180 degrees come back.</para>
    /// <para>When to use: Run after a change to the projection.</para>
    /// <para>Expected outcome: The origin for the center, exact round trips, and X growing across 180 degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AzimuthalHandlesCenterAndAntimeridian()
    {
        var projection = new AzimuthalProjection(new LatLng(10, 179));
        Assert.Equal(new PlanePoint(0, 0), projection.Project(new LatLng(10, 179)));
        LatLng center = projection.Unproject(new PlanePoint(0, 0));
        Assert.Equal(10, center.Latitude, 9);
        Assert.Equal(179, center.Longitude, 9);
        PlanePoint west = projection.Project(new LatLng(10, 178));
        PlanePoint east = projection.Project(new LatLng(10, -179));
        Assert.True(west.X < 0 && east.X > 0);
        Assert.Equal(-2 * west.X, east.X, 3);
        foreach ((double latitude, double longitude) in new[] { (10.0, -179.0), (40.0, 170.0), (-30.0, -120.0), (70.0, 10.0), (-5.0, 179.5) })
        {
            LatLng back = projection.Unproject(projection.Project(new LatLng(latitude, longitude)));
            Assert.Equal(latitude, back.Latitude, 9);
            Assert.Equal(longitude, back.Longitude, 9);
        }
    }

    /// <summary>The pole projects and unprojects, and a pole-centered plane is true to distance.</summary>
    /// <remarks>
    /// <para>Purpose: A battle hex can hold a pole. One degree from the pole is one degree of arc from the center.</para>
    /// <para>When to use: Run after a change to the projection.</para>
    /// <para>Expected outcome: The pole returns within 1e-6 degrees, and the distance equals the angle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AzimuthalHandlesThePole()
    {
        var aside = new AzimuthalProjection(new LatLng(50, 170));
        LatLng pole = aside.Unproject(aside.Project(new LatLng(90, 0)));
        Assert.Equal(90.0, pole.Latitude, 6);
        var atPole = new AzimuthalProjection(new LatLng(90, 0));
        PlanePoint near = atPole.Project(new LatLng(89, 120));
        Assert.Equal(Math.PI / 180.0, Math.Sqrt((near.X * near.X) + (near.Y * near.Y)), 9);
        LatLng back = atPole.Unproject(near);
        Assert.Equal(89.0, back.Latitude, 8);
        Assert.Equal(120.0, back.Longitude, 6);
    }
}
