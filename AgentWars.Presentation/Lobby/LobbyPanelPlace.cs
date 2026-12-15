namespace AgentWars.Presentation.Lobby;

/// <summary>The geometry of the new-game panel.</summary>
/// <remarks>
/// <para>Purpose: The reference's panel is 432 px wide with a 50 px header, floats 12 px inside the map, is moved by a 14 px grip and slides its height in 150 ms when it folds. These rules are the same here and need no engine to test.</para>
/// <para>When to use: By the panel that draws the screen, for its size, its clamping while it is dragged and its slide.</para>
/// <para>Expected outcome: Pure functions of numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LobbyPanelPlace
{
    /// <summary>The panel's width.</summary>
    public const float Width = 432f;

    /// <summary>The distance that the panel keeps from the edges of the area.</summary>
    public const float Inset = 12f;

    /// <summary>The height of the header bar.</summary>
    public const float HeaderHeight = 50f;

    /// <summary>The side of the square grip on the top right corner.</summary>
    public const float GripSize = 14f;

    /// <summary>How long the fold slide lasts.</summary>
    public const float SlideMilliseconds = 150f;

    /// <summary>Holds a place inside the area.</summary>
    /// <remarks>
    /// <para>Purpose: Dragging, a change of height and a change of window all place the panel by the same rule: at least the inset from every edge, unless the area is too small, and then the inset from the top left.</para>
    /// <para>When to use: On each move of the grip, and when the area or the panel's height changes.</para>
    /// <para>Expected outcome: A place with the panel inside the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The place that the pointer asks for.</param>
    /// <param name="panelHeight">The panel's height, or the height it is about to have.</param>
    /// <param name="areaWidth">The area's width.</param>
    /// <param name="areaHeight">The area's height.</param>
    /// <returns>The place to use.</returns>
    public static PanelOffset Clamp(PanelOffset wanted, float panelHeight, float areaWidth, float areaHeight)
    {
        float maxLeft = Math.Max(Inset, areaWidth - Width - Inset);
        float maxTop = Math.Max(Inset, areaHeight - panelHeight - Inset);
        return new PanelOffset(Math.Min(maxLeft, Math.Max(Inset, wanted.Left)), Math.Min(maxTop, Math.Max(Inset, wanted.Top)));
    }

    /// <summary>Gives the panel's height part of the way through a slide.</summary>
    /// <remarks>
    /// <para>Purpose: The reference slides with the ease-out curve, cubic-bezier(0, 0, 0.58, 1), and does not slide for a change under 1 px.</para>
    /// <para>When to use: On each frame of the slide.</para>
    /// <para>Expected outcome: <paramref name="from"/> at the start and <paramref name="to"/> from <see cref="SlideMilliseconds"/> on. A height that is hardly changing is <paramref name="to"/> at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The height when the slide started.</param>
    /// <param name="to">The height the slide ends at.</param>
    /// <param name="elapsedMilliseconds">The time since the slide started.</param>
    /// <returns>The height now.</returns>
    public static float SlideHeight(float from, float to, float elapsedMilliseconds)
    {
        if (Math.Abs(from - to) < 1f || elapsedMilliseconds >= SlideMilliseconds)
        {
            return to;
        }

        float progress = Math.Max(0f, elapsedMilliseconds) / SlideMilliseconds;
        return from + ((to - from) * EaseOut(progress));
    }

    /// <summary>Whether a slide is over.</summary>
    /// <remarks>
    /// <para>Purpose: The panel stops animating when the time is up or when there was nothing to slide.</para>
    /// <para>When to use: On each frame of the slide.</para>
    /// <para>Expected outcome: True when <see cref="SlideHeight"/> has reached its end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The height when the slide started.</param>
    /// <param name="to">The height the slide ends at.</param>
    /// <param name="elapsedMilliseconds">The time since the slide started.</param>
    /// <returns>True when the slide is over.</returns>
    public static bool SlideIsOver(float from, float to, float elapsedMilliseconds) =>
        Math.Abs(from - to) < 1f || elapsedMilliseconds >= SlideMilliseconds;

    /// <summary>The CSS ease-out curve.</summary>
    /// <remarks>
    /// <para>Purpose: cubic-bezier(0, 0, 0.58, 1) solved for its x by bisection.</para>
    /// <para>When to use: By <see cref="SlideHeight"/>.</para>
    /// <para>Expected outcome: 0 at 0 and 1 at 1, rising fastest at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The progress in time, from 0 to 1.</param>
    /// <returns>The progress in distance.</returns>
    private static float EaseOut(float x)
    {
        float low = 0f;
        float high = 1f;
        for (int step = 0; step < 24; step++)
        {
            float mid = (low + high) / 2f;
            if (Bezier(mid, 0.58f) < x)
            {
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return Bezier((low + high) / 2f, 1f);
    }

    /// <summary>One coordinate of the curve with its end points at 0 and 1.</summary>
    /// <remarks>
    /// <para>Purpose: B(t) with the first control value 0 and the second one given.</para>
    /// <para>When to use: By <see cref="EaseOut"/>.</para>
    /// <para>Expected outcome: The value at t.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="t">The curve's parameter.</param>
    /// <param name="second">The second control value.</param>
    /// <returns>The coordinate.</returns>
    private static float Bezier(float t, float second)
    {
        float u = 1f - t;
        return (3f * u * t * t * second) + (t * t * t);
    }
}
