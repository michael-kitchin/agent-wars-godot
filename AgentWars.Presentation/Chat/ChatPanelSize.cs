namespace AgentWars.Presentation.Chat;

/// <summary>The chat panel's size limits and its place.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>chatPanelSize.ts</c> and the band width of <c>mapChromePlacement.ts</c>, with the numbers in one place.</para>
/// <para>When to use: By the control, when it is placed and when the grip is dragged.</para>
/// <para>Expected outcome: Pure functions and constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChatPanelSize
{
    /// <summary>The narrowest a dragged panel can be.</summary>
    public const float MinWidth = 280f;

    /// <summary>The widest a dragged panel can be.</summary>
    public const float MaxWidth = 640f;

    /// <summary>The shortest a dragged panel can be.</summary>
    public const float MinHeight = 140f;

    /// <summary>How much shorter than the map the panel stays.</summary>
    public const float MapMargin = 24f;

    /// <summary>The gap between the panel and the edges of the map.</summary>
    public const float Inset = 12f;

    /// <summary>Keeps a dragged size inside its limits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>clampChatPanelSize</c>, rounding half up as JavaScript does.</para>
    /// <para>When to use: On every move of the grip.</para>
    /// <para>Expected outcome: A width from 280 to 640 and a height from 140 to the map's height less 24, or 140 on a shorter map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The width that the pointer asks for.</param>
    /// <param name="height">The height that the pointer asks for.</param>
    /// <param name="mapHeight">The map's height.</param>
    public static (float Width, float Height) Clamp(float width, float height, float mapHeight)
    {
        float maxHeight = Math.Max(MinHeight, mapHeight - MapMargin);
        return (Math.Min(MaxWidth, Math.Max(MinWidth, Round(width))), Math.Min(maxHeight, Math.Max(MinHeight, Round(height))));
    }

    /// <summary>Finds the panel's width before the player drags one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>toastBandSpan</c> and <c>messageToastBandWidth</c> with no tab row: the space right of the minimap, or from the map's inset when that is under 280, limited to a third of the map and to the map less its two insets.</para>
    /// <para>When to use: Each time the panel is placed.</para>
    /// <para>Expected outcome: The width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapWidth">The map's width.</param>
    /// <param name="minimapRight">The right edge of the chrome to keep clear of: the minimap panel's, or the legend's while it is open beside the panel.</param>
    public static float BandWidth(float mapWidth, float minimapRight)
    {
        float left = minimapRight + Inset;
        if (mapWidth - left - Inset < MinWidth)
        {
            left = Inset;
        }

        float available = mapWidth - left - Inset;
        float cap = Math.Max(0f, mapWidth - (2f * Inset));
        return Math.Min(cap, Math.Max(0f, Math.Min(Math.Max(0f, available), mapWidth / 3f)));
    }

    /// <summary>Finds the width of the message window's band.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>messageToastBandWidth</c> with its tab row: the band of <see cref="BandWidth"/>, at most a third of the map, unless the window's tabs need more on one line, and never wider than the map less its two insets.</para>
    /// <para>When to use: Each time the message window is placed.</para>
    /// <para>Expected outcome: The width. A tab row that is not a finite number counts as none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapWidth">The map's width.</param>
    /// <param name="minimapRight">The right edge of the chrome to keep clear of.</param>
    /// <param name="tabRowWidth">The width that the window's tab row needs on one line, with its close control and margins.</param>
    public static float MessageBandWidth(float mapWidth, float minimapRight, float tabRowWidth)
    {
        float cap = Math.Max(0f, mapWidth - (2f * Inset));
        float row = float.IsFinite(tabRowWidth) ? Math.Max(0f, tabRowWidth) : 0f;
        return Math.Min(cap, Math.Max(BandWidth(mapWidth, minimapRight), row));
    }

    /// <summary>The most the history may take of the map's height.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chatPanelPlacement</c>: half the map, rounded down.</para>
    /// <para>When to use: Each time the panel is placed.</para>
    /// <para>Expected outcome: The height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapHeight">The map's height.</param>
    public static float MaxHistoryHeight(float mapHeight) => MathF.Floor(mapHeight / 2f);

    /// <summary>Rounds half up, as JavaScript does for positive numbers.</summary>
    /// <remarks>
    /// <para>Purpose: C# rounds half to even by default.</para>
    /// <para>When to use: By <see cref="Clamp"/>.</para>
    /// <para>Expected outcome: The rounded number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    private static float Round(float value) => MathF.Round(value, MidpointRounding.AwayFromZero);
}
