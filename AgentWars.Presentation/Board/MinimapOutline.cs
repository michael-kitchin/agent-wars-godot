namespace AgentWars.Presentation.Board;

/// <summary>Decides when the minimap shows the camera's outline.</summary>
/// <remarks>
/// <para>Purpose: The reference draws the outline of the main view on the overview only while the main view is zoomed in. It hides it when the view covers nearly the whole overview, comparing the sum of the two spans, in map units, with 92% of the overview's.</para>
/// <para>When to use: By the minimap each time it draws the outline.</para>
/// <para>Expected outcome: A yes or no for the outline's picture-pixel corners.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MinimapOutline
{
    /// <summary>The share of the overview's span at which the outline is hidden.</summary>
    public const double HideShare = 0.92;

    /// <summary>Tells whether the view covers nearly the whole map.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the outline's bounding box against the picture, as the reference does with the two maps' bounds.</para>
    /// <para>When to use: With the outline's corners in the picture's own pixels.</para>
    /// <para>Expected outcome: True when the box's width plus height is at least 92% of the picture's width plus height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="corners">The outline's corners in picture pixels.</param>
    /// <param name="pictureWidth">The picture's width in pixels.</param>
    /// <param name="pictureHeight">The picture's height in pixels.</param>
    public static bool CoversWholeMap(IReadOnlyList<(double X, double Y)> corners, double pictureWidth, double pictureHeight)
    {
        ArgumentNullException.ThrowIfNull(corners);
        if (corners.Count == 0)
        {
            return false;
        }

        double width = corners.Max(corner => corner.X) - corners.Min(corner => corner.X);
        double height = corners.Max(corner => corner.Y) - corners.Min(corner => corner.Y);
        return width + height >= HideShare * (pictureWidth + pictureHeight);
    }
}
