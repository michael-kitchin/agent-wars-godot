namespace AgentWars.Presentation.Style;

/// <summary>The interface's shared sizes.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that every button, dialog and panel shares, so that the Godot project only applies them.</para>
/// <para>When to use: Wherever a control's least size or a frame's padding is chosen.</para>
/// <para>Expected outcome: One value for each kind of size.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChromeMetrics
{
    /// <summary>The least width and the least height of a button, in pixels: the size of the new-game screen's randomize button.</summary>
    public const double ButtonSide = 30;

    /// <summary>Raises a button's size to the floor.</summary>
    /// <remarks>
    /// <para>Purpose: Every button of a panel or a dialog is at least <see cref="ButtonSide"/> wide and high.</para>
    /// <para>When to use: Whenever a button's least size is set.</para>
    /// <para>Expected outcome: Each value raised to the floor and never lowered. A negative or missing value counts as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The width asked for.</param>
    /// <param name="height">The height asked for.</param>
    public static (double Width, double Height) ButtonFloor(double width, double height)
    {
        return (Raise(width), Raise(height));
    }

    /// <summary>Raises one side to the floor.</summary>
    /// <param name="side">The side asked for.</param>
    private static double Raise(double side)
    {
        return double.IsNaN(side) || side < ButtonSide ? ButtonSide : side;
    }
}
