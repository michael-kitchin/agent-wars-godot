namespace AgentWars.Presentation.Style;

/// <summary>The size and the place of the client's window when it opens.</summary>
/// <remarks>
/// <para>Purpose: The client opens like the reference, at three quarters of the desktop's work area and centered, so the top bar has room for six sides.</para>
/// <para>When to use: Once, when the client starts.</para>
/// <para>Expected outcome: A window inside the work area, except on a desktop that is smaller than the smallest window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The left edge in pixels.</param>
/// <param name="Y">The top edge in pixels.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct OpeningWindow(int X, int Y, int Width, int Height)
{
    /// <summary>The narrowest window, in pixels.</summary>
    public const int MinimumWidth = 800;

    /// <summary>The shortest window, in pixels.</summary>
    public const int MinimumHeight = 600;

    /// <summary>The largest side of the hidden starting window, which the engine may raise from 1 to its own smallest size.</summary>
    private const int StartingSide = 64;

    /// <summary>How much of the work area the window covers in each direction.</summary>
    private const double Share = 0.75;

    /// <summary>Gives the window for a work area.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's arithmetic in <c>createWindow</c>.</para>
    /// <para>When to use: With the work area of the primary screen, which leaves out the taskbar.</para>
    /// <para>Expected outcome: A centered window of at least <see cref="MinimumWidth"/> by <see cref="MinimumHeight"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left edge of the work area.</param>
    /// <param name="top">The top edge of the work area.</param>
    /// <param name="width">The width of the work area.</param>
    /// <param name="height">The height of the work area.</param>
    public static OpeningWindow For(int left, int top, int width, int height)
    {
        int wide = Math.Max(MinimumWidth, (int)Math.Floor(width * Share));
        int tall = Math.Max(MinimumHeight, (int)Math.Floor(height * Share));
        return Centered(left, top, width, height, wide, tall);
    }

    /// <summary>Tells whether a window still has the starting size, so that nothing else gave it one.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    public static bool IsStartingSize(int width, int height) => width <= StartingSide && height <= StartingSide;

    /// <summary>Centers a window of a given size on a work area.</summary>
    /// <remarks>
    /// <para>Purpose: Pictures and measurements keep one size, and still open in the middle of the screen.</para>
    /// <para>When to use: With the work area of the primary screen.</para>
    /// <para>Expected outcome: The window is centered, and never starts left of or above the work area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The left edge of the work area.</param>
    /// <param name="top">The top edge of the work area.</param>
    /// <param name="width">The width of the work area.</param>
    /// <param name="height">The height of the work area.</param>
    /// <param name="wide">The window's width.</param>
    /// <param name="tall">The window's height.</param>
    public static OpeningWindow Centered(int left, int top, int width, int height, int wide, int tall) =>
        new(Math.Max(left, (int)Math.Floor(left + ((width - wide) / 2.0))), Math.Max(top, (int)Math.Floor(top + ((height - tall) / 2.0))), wide, tall);
}
