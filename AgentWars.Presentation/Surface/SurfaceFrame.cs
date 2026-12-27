using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The rectangle of a projection's plane that is drawn, and how it maps to texels and to the 3D world.</summary>
/// <remarks>
/// <para>Purpose: Everything that the shader reads is laid out on this frame, so the stored tiles do not depend on the projection. Off exaggeration shows true heights at the map's middle latitude: Miller stretches the ground elsewhere, but not the heights.</para>
/// <para>When to use: Build one with <see cref="SurfaceFrames"/>, then pass it to the builder, the picker and the camera.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SurfaceFrame
{
    /// <summary>The projection of the plane.</summary>
    /// <remarks>
    /// <para>Purpose: Turns latitude and longitude into plane points and back.</para>
    /// <para>When to use: By every method.</para>
    /// <para>Expected outcome: A projection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IMapProjection Projection { get; init; }

    /// <summary>The plane X of the frame's west edge.</summary>
    /// <remarks>
    /// <para>Purpose: Places the frame on the plane.</para>
    /// <para>When to use: By the texel conversions.</para>
    /// <para>Expected outcome: Plane units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double West { get; init; }

    /// <summary>The plane Y of the frame's north edge.</summary>
    /// <remarks>
    /// <para>Purpose: Places the frame on the plane.</para>
    /// <para>When to use: By the texel conversions.</para>
    /// <para>Expected outcome: Plane units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double North { get; init; }

    /// <summary>The plane units that one texel covers, the same both ways.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the texel size.</para>
    /// <para>When to use: By the texel conversions.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double TexelSize { get; init; }

    /// <summary>The texels across.</summary>
    /// <remarks>
    /// <para>Purpose: The width of every raster laid out on the frame.</para>
    /// <para>When to use: When allocating rasters.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Columns { get; init; }

    /// <summary>The texels down.</summary>
    /// <remarks>
    /// <para>Purpose: The height of every raster laid out on the frame.</para>
    /// <para>When to use: When allocating rasters.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Rows { get; init; }

    /// <summary>The world units that one plane unit covers.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the horizontal scale of the 3D world.</para>
    /// <para>When to use: By the world conversions.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double UnitsPerPlane { get; init; }

    /// <summary>The world units that one meter of height covers.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the vertical scale before exaggeration.</para>
    /// <para>When to use: By the drawn ground.</para>
    /// <para>Expected outcome: Units per kilometer divided by 1,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double UnitsPerMeter { get; init; }

    /// <summary>Whether the frame covers the whole width of the world and repeats.</summary>
    /// <remarks>
    /// <para>Purpose: Only the global map wraps. Its east and west edges are the same meridian.</para>
    /// <para>When to use: By the shader, the picker and the camera.</para>
    /// <para>Expected outcome: True for the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Wraps { get; init; }

    /// <summary>The plane X of the frame's middle.</summary>
    /// <remarks>
    /// <para>Purpose: The world's X origin.</para>
    /// <para>When to use: By the world conversions.</para>
    /// <para>Expected outcome: Plane units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MiddleX => West + (Columns * TexelSize / 2.0);

    /// <summary>The plane Y of the frame's middle.</summary>
    /// <remarks>
    /// <para>Purpose: The world's Z origin.</para>
    /// <para>When to use: By the world conversions.</para>
    /// <para>Expected outcome: Plane units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MiddleY => North - (Rows * TexelSize / 2.0);

    /// <summary>The frame's width in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The distance that a wrapping frame repeats at.</para>
    /// <para>When to use: By endless scrolling and the camera limit.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double WorldWidth => Columns * TexelSize * UnitsPerPlane;

    /// <summary>The frame's depth in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The north to south size of the ground.</para>
    /// <para>When to use: By the camera limit and the mesh.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double WorldDepth => Rows * TexelSize * UnitsPerPlane;

    /// <summary>Gives the latitude and longitude at a position on the frame.</summary>
    /// <remarks>
    /// <para>Purpose: Lays a raster out by projecting back from each texel.</para>
    /// <para>When to use: For each texel while building a surface. Pass a texel's center as column + 0.5.</para>
    /// <para>Expected outcome: Degrees, with the longitude from -180 to 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The distance from the west edge, in texels.</param>
    /// <param name="row">The distance from the north edge, in texels.</param>
    public LatLng LatLngAt(double column, double row) => Projection.Unproject(new PlanePoint(West + (column * TexelSize), North - (row * TexelSize)));

    /// <summary>Gives the frame position of a latitude and longitude.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="LatLngAt"/>. For a cylindrical map the longitude is first aligned to the frame's middle longitude, so a point east of 180 degrees lands where the frame draws it.</para>
    /// <para>When to use: To place a hex, a token or a pick on the frame.</para>
    /// <para>Expected outcome: The fractional texel position, which may lie outside the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The latitude and longitude in degrees.</param>
    public TexelPoint TexelAt(LatLng point)
    {
        PlanePoint plane = Projection.Project(Aligned(point));
        return new TexelPoint((plane.X - West) / TexelSize, (North - plane.Y) / TexelSize);
    }

    /// <summary>Gives the 3D world position of a latitude and longitude.</summary>
    /// <remarks>
    /// <para>Purpose: Places things on the ground plane. World X runs east and Z south, with 0, 0 at the middle of the frame.</para>
    /// <para>When to use: For tokens, trees, routes and the camera.</para>
    /// <para>Expected outcome: The position in world units, before any scrolling offset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The latitude and longitude in degrees.</param>
    public WorldPoint WorldAt(LatLng point)
    {
        PlanePoint plane = Projection.Project(Aligned(point));
        return new WorldPoint((plane.X - MiddleX) * UnitsPerPlane, -(plane.Y - MiddleY) * UnitsPerPlane);
    }

    /// <summary>Gives the frame position under a world position.</summary>
    /// <remarks>
    /// <para>Purpose: World and texel positions are both affine in the plane position, so this needs no latitude and longitude on the way.</para>
    /// <para>When to use: To read a raster at many places on the ground.</para>
    /// <para>Expected outcome: The fractional texel position, which may lie outside the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world X.</param>
    /// <param name="z">The world Z.</param>
    public TexelPoint TexelAtWorld(double x, double z) =>
        new((x / (TexelSize * UnitsPerPlane)) + (Columns / 2.0), (z / (TexelSize * UnitsPerPlane)) + (Rows / 2.0));

    /// <summary>Gives the latitude and longitude under a world position.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="WorldAt"/>. A wrapping frame accepts any X and returns the longitude that the world shows there.</para>
    /// <para>When to use: When picking.</para>
    /// <para>Expected outcome: Degrees, with the longitude from -180 to 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world X.</param>
    /// <param name="z">The world Z.</param>
    public LatLng LatLngAtWorld(double x, double z) =>
        Projection.Unproject(new PlanePoint(MiddleX + (x / UnitsPerPlane), MiddleY - (z / UnitsPerPlane)));

    /// <summary>Gives the world offset at which a repeated column of a wrapping frame is nearest a view.</summary>
    /// <remarks>
    /// <para>Purpose: Endless scrolling. Each terrain column moves by whole world widths to the place nearest the middle of the view: <c>round((middleX - columnX) / width) * width</c>, rounding halves up.</para>
    /// <para>When to use: For each terrain column when the middle of the view changes.</para>
    /// <para>Expected outcome: A multiple of <see cref="WorldWidth"/>, or 0 when the frame does not wrap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="columnX">The world X of the column's middle, before any offset.</param>
    /// <param name="middleX">The world X halfway between the view's westernmost and easternmost corner.</param>
    public double WrapOffset(double columnX, double middleX) => Wraps ? Math.Floor(((middleX - columnX) / WorldWidth) + 0.5) * WorldWidth : 0.0;

    /// <summary>Aligns a longitude to the frame's middle when the projection is cylindrical.</summary>
    /// <remarks>
    /// <para>Purpose: A flat frame draws a point east of 180 degrees next to the one west of it.</para>
    /// <para>When to use: Before projecting.</para>
    /// <para>Expected outcome: The same point, with its longitude shifted by whole turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The latitude and longitude.</param>
    private LatLng Aligned(LatLng point) =>
        Projection.IsCylindrical ? point with { Longitude = WebMercator.AlignLongitude(point.Longitude, Projection.Unproject(new PlanePoint(MiddleX, 0)).Longitude) } : point;
}
