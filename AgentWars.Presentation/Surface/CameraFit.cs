namespace AgentWars.Presentation.Surface;

/// <summary>Works out how far the camera stands to fit an area, as the reference fits one.</summary>
/// <remarks>
/// <para>Purpose: The reference fits the loaded map into the window when a match opens and zooms in one level on the player's units, and it fits the box around the visible units, padded by three hexes, when an observer's next turn starts by itself. Its fit lets the area's width fill the window's width or its depth fill the window's height, whichever binds. Here the camera looks down at a tilt, which shows more ground up the screen than a top view does. The fit ignores that, so a hex has the size on the screen that it has in the reference, and the distance stays inside the camera's limits.</para>
/// <para>When to use: By <see cref="CameraPose.ForView"/> for the opening view, and by the map when it frames units.</para>
/// <para>Expected outcome: A distance from the target, between <see cref="CameraPose.MinDistance"/> and the widest distance of the limits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CameraFit
{
    /// <summary>The levels that the reference zooms in on the player's units after fitting the map.</summary>
    public const double OpeningZoomInLevels = 1.0;

    /// <summary>Gives the distance at which an area just fills the window.</summary>
    /// <remarks>
    /// <para>Purpose: The camera's field of view is the vertical one. The fit treats the view as seen from straight above, as the reference does, so the area's depth is not shortened by the tilt. Each level of zoom in halves the distance.</para>
    /// <para>When to use: With the area's size in world units, the window's aspect and the levels to zoom in.</para>
    /// <para>Expected outcome: The distance, clamped to the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The area's width in world units.</param>
    /// <param name="depth">The area's depth in world units.</param>
    /// <param name="zoomInLevels">The levels to zoom in beyond the fit.</param>
    /// <param name="limits">The limits, which hold the window's aspect.</param>
    public static double Distance(double width, double depth, double zoomInLevels, CameraLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        double half = Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0);
        double fit = Math.Max(width / limits.Aspect, depth) / (2.0 * half);
        return Math.Min(Math.Max(fit / Math.Pow(2.0, zoomInLevels), CameraPose.MinDistance), limits.MaxDistance);
    }

    /// <summary>How much farther the opening view stands than the plain fit, to match the reference's scale.</summary>
    /// <remarks>
    /// <para>Purpose: In a tilted view with perspective the hexes at the middle look larger than a flat fit predicts. This leaves a fifth more room, so that a hex is about 60 px wide at 1280 by 720 on Western Europe, as in the reference's opening picture.</para>
    /// <para>When to use: By <see cref="Opening"/>.</para>
    /// <para>Expected outcome: 1.2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double OpeningSlack = 1.2;

    /// <summary>Gives the distance of the opening view of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The whole map fitted, and one level closer, as the reference does.</para>
    /// <para>When to use: By <see cref="CameraPose.ForView"/> for the start view.</para>
    /// <para>Expected outcome: The distance. On a map that wraps around the world it is usually the widest one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limits">The limits, which hold the map's size and the window's aspect.</param>
    public static double Opening(CameraLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return Math.Min(Distance(limits.WorldWidth, limits.WorldDepth, OpeningZoomInLevels, limits) * OpeningSlack, limits.MaxDistance);
    }
}
