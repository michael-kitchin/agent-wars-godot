namespace AgentWars.Presentation.Panels;

/// <summary>Where the terrain legend opens.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>legendPopoverPosition</c>: 6 px to the right of the minimap panel and level with the map's top inset, or 6 px under the panel or its layer popup at the left inset when the map is too narrow, with 12 px to spare at the map's right edge.</para>
/// <para>When to use: Each time the legend opens and each time the map changes size.</para>
/// <para>Expected outcome: A position relative to the map's top left.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LegendPlacement
{
    /// <summary>The map's inset on every side, in pixels.</summary>
    public const double Inset = 12.0;

    /// <summary>The space between the minimap panel and the legend, in pixels.</summary>
    public const double Gap = 6.0;

    /// <summary>Places the legend.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the legend on the map.</para>
    /// <para>When to use: When the legend is laid out.</para>
    /// <para>Expected outcome: The left and top of the legend, and whether it is beside the panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapWidth">The map's width.</param>
    /// <param name="panelRight">The right edge of the minimap panel, from the map's left.</param>
    /// <param name="panelBottom">The bottom edge of the minimap panel, or of its layer popup while that shows, from the map's top.</param>
    /// <param name="legendWidth">The legend's width.</param>
    public static (double Left, double Top, bool Beside) Of(double mapWidth, double panelRight, double panelBottom, double legendWidth)
    {
        double beside = panelRight + Gap;
        return beside + legendWidth + Inset <= mapWidth ? (beside, Inset, true) : (Inset, panelBottom + Gap, false);
    }
}
