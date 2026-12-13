namespace AgentWars.Presentation.Surface;

/// <summary>Which of the 16 terrain columns a world X belongs to.</summary>
/// <remarks>
/// <para>Purpose: The ground is split into 16 columns of equal width, and everything that stands on the ground (trees, coins, route ribbons) is a child of its column, so it moves with the ground under it when the world scrolls.</para>
/// <para>When to use: When assigning a thing to a column.</para>
/// <para>Expected outcome: A column index from 0 (west) to 15, and the column's home width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainColumns
{
    /// <summary>The number of columns.</summary>
    /// <remarks>
    /// <para>Purpose: Matches <see cref="SurfaceMesh.Chunks"/>.</para>
    /// <para>When to use: By callers that loop over columns.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Count = SurfaceMesh.Chunks;

    /// <summary>Gives the column that holds a world X.</summary>
    /// <remarks>
    /// <para>Purpose: On a wrapping frame any X is wrapped into one world width first. Otherwise X is clamped to the ends.</para>
    /// <para>When to use: When assigning a thing to a column.</para>
    /// <para>Expected outcome: An index from 0 to 15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="x">The world X.</param>
    public static int IndexOf(SurfaceFrame frame, double x)
    {
        double across = (x / frame.WorldWidth) + 0.5;
        if (frame.Wraps)
        {
            across -= Math.Floor(across);
        }

        return Math.Clamp((int)Math.Floor(across * Count), 0, Count - 1);
    }

    /// <summary>Gives the number of whole world widths that a world X lies from its home position.</summary>
    /// <remarks>
    /// <para>Purpose: Turns an unwrapped X into a column-home X by subtracting this many widths.</para>
    /// <para>When to use: By the route line.</para>
    /// <para>Expected outcome: 0 on a map that does not wrap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="x">The world X.</param>
    public static int WidthsFromHome(SurfaceFrame frame, double x) =>
        frame.Wraps ? (int)Math.Floor((x / frame.WorldWidth) + 0.5) : 0;
}
