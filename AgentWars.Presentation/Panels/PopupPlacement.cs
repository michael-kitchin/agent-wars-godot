using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Panels;

/// <summary>Places a popup beside a click and keeps it inside the window.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>anchoredPopupPlacement.ts</c>, used by the stack callout.</para>
/// <para>When to use: Each time a popup opens or the window changes size.</para>
/// <para>Expected outcome: The popup's top left corner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PopupPlacement
{
    /// <summary>Gives the top left corner of a popup.</summary>
    /// <remarks>
    /// <para>Purpose: The popup opens below and to the right of the click, and slides back when that would leave the window.</para>
    /// <para>When to use: When a popup opens.</para>
    /// <para>Expected outcome: A corner with both coordinates from 0 to the window's size minus the popup's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The anchor, sizes and offset.</param>
    public static PlanePoint Place(PopupRequest request)
    {
        double maxLeft = Math.Max(0, request.ViewportWidth - request.Width);
        double maxTop = Math.Max(0, request.ViewportHeight - request.Height);
        return new PlanePoint(Math.Min(Math.Max(0, request.AnchorX + request.Offset), maxLeft), Math.Min(Math.Max(0, request.AnchorY + request.Offset), maxTop));
    }
}
