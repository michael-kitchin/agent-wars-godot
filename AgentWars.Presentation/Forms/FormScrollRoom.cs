namespace AgentWars.Presentation.Forms;

/// <summary>The room that a scrolling form keeps at its right.</summary>
/// <remarks>
/// <para>Purpose: A form keeps room for a scroll bar only while it scrolls, so that its right margin equals its left one otherwise.</para>
/// <para>When to use: When a sized scroll area is fitted to its rows.</para>
/// <para>Expected outcome: The gap and the bar's width, or nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FormScrollRoom
{
    /// <summary>Gives the room to keep at the form's right.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the pad and for the width that the scroll asks for.</para>
    /// <para>When to use: After the form's height and the room for it are known.</para>
    /// <para>Expected outcome: <paramref name="gap"/> plus <paramref name="barWidth"/> when the form is taller than the room, and 0 otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="formHeight">The height that the form needs.</param>
    /// <param name="room">The height that the window leaves.</param>
    /// <param name="barWidth">The scroll bar's width.</param>
    /// <param name="gap">The gap between the form and the bar.</param>
    public static float RightRoom(float formHeight, float room, float barWidth, float gap) => formHeight > room ? gap + barWidth : 0f;
}
