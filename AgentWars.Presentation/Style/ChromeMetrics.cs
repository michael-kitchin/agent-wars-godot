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

    /// <summary>The least side of a button in the unit and build pop-ups: two thirds of <see cref="ButtonSide"/>, at the owner's request.</summary>
    public const double PopupButtonSide = ButtonSide * 2.0 / 3.0;

    /// <summary>The corner radius of every panel, popup and dialog, in pixels: the selection panel's, from the reference's <c>static/selectionChrome.css</c>, on the owner's decision of December 26, 2026.</summary>
    public const int PanelRadius = 6;

    /// <summary>The padding inside every dialog, popover and panel frame, on all four sides, in pixels.</summary>
    public const int FrameInset = 12;

    /// <summary>The space between the blocks of a frame (title, text, table, button row), in pixels.</summary>
    public const int FrameGap = 12;

    /// <summary>The padding inside a compact map popup, in pixels.</summary>
    public const int CompactInset = 8;

    /// <summary>The space between the blocks of a compact map popup, in pixels.</summary>
    public const int CompactGap = 8;

    /// <summary>The least width of a centered dialog's text, in pixels.</summary>
    public const int DialogTextLeast = 300;

    /// <summary>The width past which a centered dialog's text wraps, in pixels.</summary>
    public const int DialogTextMost = 640;

    /// <summary>The room that the reference keeps around a panel, in pixels.</summary>
    private const int PanelMargin = 12;

    /// <summary>Gives the width of a centered dialog's text.</summary>
    /// <remarks>
    /// <para>Purpose: A sentence that fits on one line stays on one line, and only a text wider than the most, or than the room the area leaves, wraps.</para>
    /// <para>When to use: Whenever a dialog's text is set or its area changes.</para>
    /// <para>Expected outcome: The text's own width, at least <see cref="DialogTextLeast"/>, at most <see cref="DialogTextMost"/> and at most the area's width less the frame and the margin around it, and never below 0.</para>
    /// <para>Exceptions: A missing text width counts as 0.</para>
    /// </remarks>
    /// <param name="textWidth">The widest line of the text on one line.</param>
    /// <param name="areaWidth">The width of the area that the dialog stands in.</param>
    public static double DialogTextWidth(double textWidth, double areaWidth)
    {
        double own = double.IsNaN(textWidth) ? 0 : textWidth;
        double width = Math.Min(Math.Max(own, DialogTextLeast), DialogTextMost);
        double room = double.IsNaN(areaWidth) ? 0 : areaWidth - (2 * (FrameInset + PanelMargin));
        return Math.Max(0, Math.Min(width, room));
    }

    /// <summary>Raises a button's size to the floor.</summary>
    /// <remarks>
    /// <para>Purpose: Every button of a panel or a dialog is at least <see cref="ButtonSide"/> wide and high.</para>
    /// <para>When to use: Whenever a button's least size is set.</para>
    /// <para>Expected outcome: Each value raised to the floor and never lowered. A negative or missing value counts as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The width asked for.</param>
    /// <param name="height">The height asked for.</param>
    /// <param name="floor">The least side: <see cref="ButtonSide"/>, or <see cref="PopupButtonSide"/> in a pop-up.</param>
    public static (double Width, double Height) ButtonFloor(double width, double height, double floor = ButtonSide)
    {
        return (Raise(width, floor), Raise(height, floor));
    }

    /// <summary>Raises one side to the floor.</summary>
    /// <param name="side">The side asked for.</param>
    /// <param name="floor">The least side.</param>
    private static double Raise(double side, double floor)
    {
        return double.IsNaN(side) || side < floor ? floor : side;
    }
}
