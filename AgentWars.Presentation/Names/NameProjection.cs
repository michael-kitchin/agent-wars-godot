using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Names;

/// <summary>Projects the places of names onto the screen, on the copy of the land that is in view.</summary>
/// <remarks>
/// <para>Purpose: The two projection functions that a frame of names needs. A point of the ground is found in the map's own world, moved sideways by the present offset of its terrain column (on the global map the columns lie beside the camera), lifted to the ground's height, and projected by the camera's arithmetic.</para>
/// <para>When to use: Once for each frame of names, built from the frame, the drawn ground, a copy of the column offsets and the camera.</para>
/// <para>Expected outcome: Pixels from the viewport's top left, or null for a point that must not be used: behind the camera, or outside the rows or columns of a region's frame.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NameProjection
{
    /// <summary>The farthest latitude that the map's projection takes, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: A feature at a pole is brought to this latitude, as the reference clamps it.</para>
    /// <para>When to use: By <see cref="Anchor"/>.</para>
    /// <para>Expected outcome: 85.05.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxLatitude = 85.05;

    /// <summary>The surface frame.</summary>
    /// <remarks>
    /// <para>Purpose: Turns degrees into world units.</para>
    /// <para>When to use: By every method.</para>
    /// <para>Expected outcome: The map's frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SurfaceFrame _frame;

    /// <summary>The drawn ground.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the height under a name.</para>
    /// <para>When to use: By <see cref="Anchor"/> and <see cref="Cell"/>.</para>
    /// <para>Expected outcome: The ground with the present relief exaggeration.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly DrawnGround _ground;

    /// <summary>The sideways offset of each terrain column.</summary>
    /// <remarks>
    /// <para>Purpose: Puts a name on the copy of the land that is in view.</para>
    /// <para>When to use: By <see cref="Anchor"/> and <see cref="Cell"/>.</para>
    /// <para>Expected outcome: One offset for each column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IReadOnlyList<double> _offsets;

    /// <summary>The camera.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the screen point.</para>
    /// <para>When to use: By <see cref="Anchor"/> and <see cref="Cell"/>.</para>
    /// <para>Expected outcome: The projector of the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CameraProjector _camera;

    /// <summary>Makes the projection of one frame.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what a frame's projections read.</para>
    /// <para>When to use: Once for each frame of names.</para>
    /// <para>Expected outcome: A projection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="offsets">The offset of each terrain column.</param>
    /// <param name="camera">The camera.</param>
    public NameProjection(DrawnGround ground, IReadOnlyList<double> offsets, CameraProjector camera)
    {
        _ground = ground;
        _frame = ground.Surface.Frame;
        _offsets = offsets;
        _camera = camera;
    }

    /// <summary>Gives the screen point of a latitude and longitude.</summary>
    /// <remarks>
    /// <para>Purpose: The <c>project</c> of the placement.</para>
    /// <para>When to use: For each anchor of each candidate.</para>
    /// <para>Expected outcome: Pixels, or null when the point is outside the frame or behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude in degrees.</param>
    /// <param name="longitude">The longitude in degrees.</param>
    public (double X, double Y)? Anchor(double latitude, double longitude)
    {
        var point = new LatLng(Math.Clamp(latitude, -MaxLatitude, MaxLatitude), longitude);
        TexelPoint texel = _frame.TexelAt(point);
        bool insideRows = texel.Row >= 0 && texel.Row <= _frame.Rows;
        bool insideColumns = _frame.Wraps || (texel.Column >= 0 && texel.Column <= _frame.Columns);
        if (!insideRows || !insideColumns || !double.IsFinite(texel.Column) || !double.IsFinite(texel.Row))
        {
            return null;
        }

        WorldPoint at = _frame.WorldAt(point);
        return OnScreen(at.X, at.Z) is { } screen ? (screen.X, screen.Y) : null;
    }

    /// <summary>Gives the screen point of a named city cell and the pixels of a world unit there.</summary>
    /// <remarks>
    /// <para>Purpose: The city names are placed by the cell's middle and its width on the screen.</para>
    /// <para>When to use: For each named cell of an explored hex.</para>
    /// <para>Expected outcome: Pixels and scale, or null when behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The cell.</param>
    public (double X, double Y, double Scale)? Cell(CityNameEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return OnScreen(entry.X, entry.Z);
    }

    /// <summary>Gives the part of the world that the camera sees, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The <see cref="GeographicView"/> that cuts the pack to the features near the view. It takes the box of nine points of the footprint (corners, edge middles and centre) with 5 degrees to spare, because a region's projection is not cylindrical.</para>
    /// <para>When to use: Once for each frame of names.</para>
    /// <para>Expected outcome: A box that may reach beyond 180 degrees on the global map when the camera is near the antimeridian.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width over its height.</param>
    public static GeographicView ViewOf(SurfaceFrame frame, CameraPose pose, double aspect)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var points = new List<LatLng>();
        foreach (double sideY in new[] { -1.0, 0.0, 1.0 })
        {
            foreach (double sideX in new[] { -1.0, 0.0, 1.0 })
            {
                (double x, double z) = CameraFootprint.GroundAt(pose, aspect, sideX, sideY);
                LatLng at = frame.LatLngAtWorld(x, z);
                if (double.IsFinite(at.Latitude) && double.IsFinite(at.Longitude))
                {
                    points.Add(at);
                }
            }
        }

        if (points.Count == 0)
        {
            return new GeographicView(-180, -MaxLatitude, 180, MaxLatitude);
        }

        // The projection gives longitudes in -180 to 180, so a view across the antimeridian is brought beside the view's middle first.
        (double middleX, double middleZ) = CameraFootprint.GroundAt(pose, aspect, 0.0, 0.0);
        double middle = frame.LatLngAtWorld(middleX, middleZ).Longitude;
        double[] longitudes = [.. points.Select(point => WebMercator.AlignLongitude(point.Longitude, double.IsFinite(middle) ? middle : points[0].Longitude))];
        const double spare = 5.0;
        return new GeographicView(
            longitudes.Min() - spare,
            Math.Max(-MaxLatitude, points.Min(point => point.Latitude) - spare),
            longitudes.Max() + spare,
            Math.Min(MaxLatitude, points.Max(point => point.Latitude) + spare));
    }

    /// <summary>Puts a point of the map's world on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the column's offset and the ground's height, then the camera.</para>
    /// <para>When to use: By <see cref="Anchor"/> and <see cref="Cell"/>.</para>
    /// <para>Expected outcome: Pixels and scale, or null when behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world x in the map's own world.</param>
    /// <param name="z">The world z.</param>
    private (double X, double Y, double Scale)? OnScreen(double x, double z)
    {
        double offset = _offsets[TerrainColumns.IndexOf(_frame, x)];
        return _camera.Project(x + offset, _ground.HeightAt(x, z), z);
    }
}
