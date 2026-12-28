using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The part of the window that shows the map.</summary>
/// <remarks>
/// <para>Purpose: Gives the rectangle that a dialog centers in, as the reference's <c>attachFrameToVisibleMap</c> does: from the window's left edge to the console, and from under the top bar to the window's bottom.</para>
/// <para>When to use: By a dialog that stands in the middle of the visible map, each time the window or the console changes size.</para>
/// <para>Expected outcome: A rectangle inside the window, with a width and height of at least zero.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct VisibleMapArea(double Left, double Top, double Width, double Height)
{
    /// <summary>The parts of the area that panels cover, such as the minimap.</summary>
    /// <remarks>
    /// <para>Purpose: The fit of units keeps their hexes out from under the panels that float over the map (<see cref="CoveredParts"/>).</para>
    /// <para>When to use: Set with <c>with</c> by the map's fit. Default when nothing covers the map.</para>
    /// <para>Expected outcome: The rectangles in window pixels, or default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CoveredPart> Covered { get; init; }

    /// <summary>Works out the rectangle.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the area, so that a console wider than the window or a window shorter than the bar cannot give a negative size.</para>
    /// <para>When to use: Each frame that the dialog is open.</para>
    /// <para>Expected outcome: The area, clamped into the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowWidth">The window's width.</param>
    /// <param name="windowHeight">The window's height.</param>
    /// <param name="consoleLeft">The console's left edge, which is where the map ends.</param>
    /// <param name="barHeight">The height of the top bar.</param>
    public static VisibleMapArea Of(double windowWidth, double windowHeight, double consoleLeft, double barHeight)
    {
        double right = Math.Clamp(consoleLeft, 0, Math.Max(0, windowWidth));
        double top = Math.Clamp(barHeight, 0, Math.Max(0, windowHeight));
        return new VisibleMapArea(0, top, right, Math.Max(0, windowHeight) - top);
    }
}
