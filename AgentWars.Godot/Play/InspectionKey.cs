using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Tells whether the player holds the inspection key.</summary>
/// <remarks>
/// <para>Purpose: The reference's T key works only while it is held, and losing the focus or typing in a text field must not hold it. It is polled, so there is no release event to miss.</para>
/// <para>When to use: Each frame, by the match map.</para>
/// <para>Expected outcome: True only while T is down, the window has the focus, no modifier is down and no text field has the keyboard.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class InspectionKey
{
    /// <summary>Tells whether T is held.</summary>
    /// <remarks>
    /// <para>Purpose: Ctrl, Shift, Alt and Meta with T are not the gesture. A line or text editor that has the keyboard takes the letter.</para>
    /// <para>When to use: Once a frame.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The viewport that holds the interface.</param>
    public static bool IsHeld(Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (!Input.IsKeyPressed(Key.T) || !viewport.GetWindow().HasFocus())
        {
            return false;
        }

        if (Input.IsKeyPressed(Key.Shift) || Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt) || Input.IsKeyPressed(Key.Meta))
        {
            return false;
        }

        return viewport.GuiGetFocusOwner() is not (LineEdit or TextEdit);
    }
}
