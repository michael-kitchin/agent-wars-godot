using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>Works out the reference's zoom level for the 3D map's camera.</summary>
/// <remarks>
/// <para>Purpose: The reference's zoom <c>z</c> makes the circle of longitude 256 times 2 to the power of <c>z</c> pixels wide, and every rule of what shows at which zoom is written for it. The 3D map has no such zoom, so the camera's distance is turned into one, for a map that is always <see cref="ReferenceHeightPixels"/> high so that the size of the window changes nothing.</para>
/// <para>When to use: Each frame that decides which lines and names show.</para>
/// <para>Expected outcome: A number that grows by 1 each time the distance halves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapZoom
{
    /// <summary>The height of the reference's map in pixels, about a maximized window on a 1080p screen.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the screen size that the formula assumes.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 1000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double ReferenceHeightPixels = 1000.0;

    /// <summary>The zoom from which the reference shows country names and national borders.</summary>
    /// <remarks>
    /// <para>Purpose: <c>COUNTRY_LABEL_MIN_ZOOM</c> of the reference.</para>
    /// <para>When to use: By <see cref="MapDetailLevel"/>.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CountryZoom = 4.0;

    /// <summary>The length of the equator in meters.</summary>
    private const double EquatorMeters = 40075016.6856;

    /// <summary>The width of one reference tile in pixels.</summary>
    private const double TilePixels = 256.0;

    /// <summary>Gives the zoom for a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: <c>z = log2(W x 1000 / (2 x D x tan(22.5 degrees)) / 256)</c>, where <c>W</c> is the world width of 360 degrees of longitude and <c>D</c> the camera's distance. The angle is half of the camera's vertical field of view, <see cref="CameraPose.FieldOfViewDegrees"/>.</para>
    /// <para>When to use: Once per frame, with the frame's units per meter.</para>
    /// <para>Expected outcome: A finite zoom for any positive distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance in world units.</param>
    /// <param name="unitsPerMeter">The frame's world units for one meter on the ground.</param>
    public static double Of(double distance, double unitsPerMeter)
    {
        double worldWidth = EquatorMeters * unitsPerMeter;
        double tan = Math.Tan(CameraPose.FieldOfViewDegrees / 2.0 * Math.PI / 180.0);
        return Math.Log2(worldWidth * ReferenceHeightPixels / (2.0 * distance * tan) / TilePixels);
    }
}
