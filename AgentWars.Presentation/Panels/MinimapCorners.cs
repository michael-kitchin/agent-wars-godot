using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Panels;

/// <summary>The corners and the spacing of the minimap's parts.</summary>
/// <remarks>
/// <para>Purpose: The two buttons lie in the corners of the panel, so each rounds only the corners that are also the panel's, and the row of layers stands apart under the panel.</para>
/// <para>When to use: When the minimap is built and when it folds.</para>
/// <para>Expected outcome: The corners of each button and the gap above the layer popup.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MinimapCorners
{
    /// <summary>The space between the minimap panel and the layer popup, in pixels.</summary>
    public const double PopupGap = 6;

    /// <summary>The rounded corners of the collapse button.</summary>
    /// <remarks>
    /// <para>Purpose: The button is the panel's top left corner while it is open, and the whole panel while it is collapsed.</para>
    /// <para>When to use: When the button is drawn and after each fold.</para>
    /// <para>Expected outcome: The top left corner, or all four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="collapsed">Whether the panel is folded to the button.</param>
    public static PanelCorners CollapseButton(bool collapsed) => collapsed ? PanelCorners.All : PanelCorners.TopLeft;

    /// <summary>The rounded corner of the button that shows the layers.</summary>
    /// <remarks>
    /// <para>Purpose: The button is the panel's bottom left corner.</para>
    /// <para>When to use: When the button is drawn.</para>
    /// <para>Expected outcome: The bottom left corner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PanelCorners LayerButton() => PanelCorners.BottomLeft;
}
