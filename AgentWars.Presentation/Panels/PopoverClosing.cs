using System.Numerics;

namespace AgentWars.Presentation.Panels;

/// <summary>Decides whether an input closes an anchored popover.</summary>
/// <remarks>
/// <para>Purpose: Keeps the closing rule of the commander popover and the game options popover out of Godot, so that it can be tested.</para>
/// <para>When to use: By the Godot popover chrome in the <c>_Input</c> of a visible popover.</para>
/// <para>Expected outcome: A <see cref="PopoverClose"/> value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PopoverClosing
{
    /// <summary>Tells whether an input closes the popover, and why.</summary>
    /// <remarks>
    /// <para>Purpose: Escape and a press outside both the popover and its anchor close it, as in the reference. A press on the anchor is left to the anchor's button, which opens and closes the popover itself.</para>
    /// <para>When to use: Once for each input that reaches a visible popover.</para>
    /// <para>Expected outcome: Escape when it was pressed, PressOutside for a press outside both rectangles, and None otherwise. Only Escape is to be marked as handled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="escape">Whether the input is a first press of Escape, not a repeat.</param>
    /// <param name="press">Where a mouse button was pressed in the window, or null when the input is no mouse press.</param>
    /// <param name="popover">The popover's rectangle in the window.</param>
    /// <param name="anchor">The anchor's rectangle in the window.</param>
    public static PopoverClose Of(bool escape, Vector2? press, PopoverRect popover, PopoverRect anchor)
    {
        if (escape)
        {
            return PopoverClose.Escape;
        }

        if (press is { } at && !popover.Contains(at.X, at.Y) && !anchor.Contains(at.X, at.Y))
        {
            return PopoverClose.PressOutside;
        }

        return PopoverClose.None;
    }
}
