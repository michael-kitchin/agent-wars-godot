using System.Numerics;

namespace AgentWars.Presentation.Panels;

/// <summary>Places an anchored popover, such as the commander popover or the game options popover, beside its anchor.</summary>
/// <remarks>
/// <para>Purpose: Keeps the placement arithmetic of the anchored popovers out of Godot, so that it can be tested.</para>
/// <para>When to use: By the Godot popover chrome after the popover's size settled.</para>
/// <para>Expected outcome: The popover's top left corner in the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PopoverPlacement
{
    /// <summary>The margin that keeps a popover inside the window, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: A popover never touches the window's edge.</para>
    /// <para>When to use: In <see cref="Place"/>.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const float WindowMargin = 12f;

    /// <summary>The gap between a popover and its anchor, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The popover sits just off the anchor, above or below it.</para>
    /// <para>When to use: In <see cref="Place"/>.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const float AnchorGap = 6f;

    /// <summary>Finds where a popover goes: centered under its anchor, or above it when there is no room below.</summary>
    /// <remarks>
    /// <para>Purpose: Centers the popover on the anchor and keeps it inside the window with <see cref="WindowMargin"/>. It goes below the anchor when it fits there, and above it otherwise, but never above the top margin. The single-precision steps are those of the Godot code it came from, so the position is the same to the bit.</para>
    /// <para>When to use: Each time the popover opens or its size changes.</para>
    /// <para>Expected outcome: The top left corner. A popover wider than the window keeps its left edge at the margin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The anchor's rectangle in the window.</param>
    /// <param name="size">The popover's width and height.</param>
    /// <param name="room">The window's width and height.</param>
    public static Vector2 Place(PopoverRect anchor, Vector2 size, Vector2 room)
    {
        float left = Clamp(anchor.Left + (anchor.Width - size.X) / 2f, WindowMargin, Larger(WindowMargin, room.X - size.X - WindowMargin));
        float below = anchor.Bottom + AnchorGap;
        float top = below + size.Y <= room.Y - WindowMargin ? below : Larger(WindowMargin, anchor.Top - AnchorGap - size.Y);
        return new Vector2(left, top);
    }

    /// <summary>Keeps a value between two bounds.</summary>
    /// <remarks>
    /// <para>Purpose: Matches Godot's <c>Mathf.Clamp</c> for floats, which does not throw when the bounds are crossed.</para>
    /// <para>When to use: In <see cref="Place"/>.</para>
    /// <para>Expected outcome: The low bound when the value is below it, the high bound when it is above it, and the value otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    /// <param name="low">The low bound.</param>
    /// <param name="high">The high bound.</param>
    private static float Clamp(float value, float low, float high) => value < low ? low : value > high ? high : value;

    /// <summary>Gives the larger of two values.</summary>
    /// <remarks>
    /// <para>Purpose: Matches Godot's <c>Mathf.Max</c> for floats.</para>
    /// <para>When to use: In <see cref="Place"/>.</para>
    /// <para>Expected outcome: The first value when it is larger, and the second otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    private static float Larger(float first, float second) => first > second ? first : second;
}
