namespace AgentWars.Presentation.Replay;

/// <summary>Works out how tall the standings of a replay's result may be.</summary>
/// <remarks>
/// <para>Purpose: The result panel sits under the top bar, and a match with six sides lists more standings than a short window holds, so the standings scroll in what is left.</para>
/// <para>When to use: By the result panel each time the window's size changes or the panel is shown.</para>
/// <para>Expected outcome: A height of at least <see cref="Least"/> pixels, so the list never shrinks to nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ResultPanelHeight
{
    /// <summary>The smallest height of the scrolling list, in pixels.</summary>
    public const float Least = 80f;

    /// <summary>Gives the tallest the scrolling list may be.</summary>
    /// <remarks>
    /// <para>Purpose: The window's height, less the top bar, the gap above and below the panel, the panel's own padding and the parts that do not scroll.</para>
    /// <para>When to use: When the panel is placed.</para>
    /// <para>Expected outcome: The height, never below <see cref="Least"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="window">The window's height.</param>
    /// <param name="topBar">The top bar's height.</param>
    /// <param name="margin">The gap between the panel and the bar, and between the panel and the window's bottom.</param>
    /// <param name="padding">The panel's padding, counted once for each side.</param>
    /// <param name="fixedParts">The height of the parts above the list, which do not scroll.</param>
    public static float Max(float window, float topBar, float margin, float padding, float fixedParts) =>
        Math.Max(Least, window - topBar - (2f * margin) - (2f * padding) - fixedParts);
}
