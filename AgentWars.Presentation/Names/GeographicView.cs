namespace AgentWars.Presentation.Names;

/// <summary>The part of the world that a view shows, in degrees.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>LabelGeographicView</c>. Names are looked at only when their box meets it.</para>
/// <para>When to use: Built from the camera's footprint once for each frame of names.</para>
/// <para>Expected outcome: West may be above east when the view crosses the antimeridian, and longitudes may lie beyond 180 on the global map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="West">The western edge.</param>
/// <param name="South">The southern edge.</param>
/// <param name="East">The eastern edge.</param>
/// <param name="North">The northern edge.</param>
public readonly record struct GeographicView(double West, double South, double East, double North)
{
    /// <summary>Tells whether a feature's box meets the view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>featureMeetsView</c>. The box is also tried one world to the west and east, because the map repeats.</para>
    /// <para>When to use: To cut the 5,405 features down to the ones in view.</para>
    /// <para>Expected outcome: True when the box meets the view in longitude and latitude.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feature">The feature.</param>
    public bool Meets(PlaceNameFeature feature)
    {
        double viewEast = East < West ? East + 360 : East;
        bool longitude = false;
        foreach (double shift in new[] { -360.0, 0.0, 360.0 })
        {
            longitude |= feature.Bounds.East + shift >= West && feature.Bounds.West + shift <= viewEast;
        }

        return longitude && feature.Bounds.North >= South && feature.Bounds.South <= North;
    }
}
