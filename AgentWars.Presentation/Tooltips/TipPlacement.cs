using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Places a tip beside the pointer and keeps it in the window.</summary>
/// <remarks>
/// <para>Purpose: Ports Electron's <c>placeTip</c>: 12 pixels right of and below the point, or at the control's corner for keyboard focus. At the right or bottom edge it flips to the other side, and a tip too large for either side keeps to the left or top edge.</para>
/// <para>When to use: Each time a tip shows or follows the pointer.</para>
/// <para>Expected outcome: The tip's top left corner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TipPlacement
{
    /// <summary>The gap between the point and the tip.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>TOOLTIP_OFFSET_PX</c>.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Offset = 12;

    /// <summary>Gives the tip's top left corner.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: See the class.</para>
    /// <para>Expected outcome: Both coordinates are zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The pointer, or the control's top left corner.</param>
    /// <param name="tipWidth">The tip's width.</param>
    /// <param name="tipHeight">The tip's height.</param>
    /// <param name="windowWidth">The window's width.</param>
    /// <param name="windowHeight">The window's height.</param>
    public static PlanePoint Place(PlanePoint point, double tipWidth, double tipHeight, double windowWidth, double windowHeight)
    {
        bool fitsRight = point.X + Offset + tipWidth <= windowWidth;
        bool fitsBelow = point.Y + Offset + tipHeight <= windowHeight;
        double left = fitsRight ? point.X + Offset : Math.Max(0, point.X - Offset - tipWidth);
        double top = fitsBelow ? point.Y + Offset : Math.Max(0, point.Y - Offset - tipHeight);
        return new PlanePoint(left, top);
    }
}
