using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the frame, the title bar, the placement and the closing test that the anchored popovers share.</summary>
/// <remarks>
/// <para>Purpose: The commander popover and the game options popover look and behave alike. This keeps one copy of what they share and leaves what differs (the title, the layer, the closing side effects) to each.</para>
/// <para>When to use: In a popover's <c>_Ready</c>, <c>_Input</c> and placement.</para>
/// <para>Expected outcome: The same frame, bar and position the two popovers had before they shared this.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PopoverChrome
{
    /// <summary>Makes the popover's frame box.</summary>
    /// <remarks>
    /// <para>Purpose: A 6 px rounded panel with a 10 px margin and the soft shadow.</para>
    /// <para>When to use: For the "panel" style box of an anchored popover.</para>
    /// <para>Expected outcome: A new box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static StyleBoxFlat Frame() => ChromeTheme.PanelBox(6, margins: PanelMargins.All(ChromeMetrics.FrameInset), shadow: new PanelShadow(new Color(0f, 0f, 0f, 0.35f), 12, Vector2.Zero));

    /// <summary>Makes the title line with a close cross.</summary>
    /// <remarks>
    /// <para>Purpose: A title that fills the line, and a flat cross that closes the popover.</para>
    /// <para>When to use: Once, when the popover is made.</para>
    /// <para>Expected outcome: A bar holding the title and the cross.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title label, which the bar makes fill the line.</param>
    /// <param name="closeName">The node name of the cross.</param>
    /// <param name="closeTip">The tip of the cross.</param>
    /// <param name="close">What the cross does.</param>
    public static HBoxContainer TitleBar(Label title, string closeName, string closeTip, System.Action close)
    {
        var bar = new HBoxContainer();
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        bar.AddChild(title);
        var cross = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = Control.FocusModeEnum.None, Name = closeName };
        cross.SetTip(closeTip);
        cross.Pressed += close;
        bar.AddChild(cross);
        return bar;
    }

    /// <summary>Finds where a popover goes: centered under its anchor, or above it when there is no room.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the Godot rectangles to <see cref="PopoverPlacement.Place"/>, which keeps the popover inside the window with a 12 px margin.</para>
    /// <para>When to use: After the popover's size settled.</para>
    /// <para>Expected outcome: The global position for the popover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The anchor's rectangle in the window.</param>
    /// <param name="size">The popover's size.</param>
    /// <param name="room">The window's size.</param>
    public static Vector2 Place(Rect2 anchor, Vector2 size, Vector2 room)
    {
        System.Numerics.Vector2 corner = PopoverPlacement.Place(RectOf(anchor), new System.Numerics.Vector2(size.X, size.Y), new System.Numerics.Vector2(room.X, room.Y));
        return new Vector2(corner.X, corner.Y);
    }

    /// <summary>Tells whether an input closes the popover.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the Godot input and hands it to <see cref="PopoverClosing.Of"/>: Escape and a press outside both the popover and its anchor close it, as in the reference. A press on the anchor is left to the anchor's button.</para>
    /// <para>When to use: In <c>_Input</c> of a visible popover.</para>
    /// <para>Expected outcome: Escape, PressOutside or None. Only Escape is to be marked as handled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The input.</param>
    /// <param name="popover">The popover's rectangle in the window.</param>
    /// <param name="anchor">The anchor's rectangle in the window.</param>
    public static PopoverClose CloseBy(InputEvent input, Rect2 popover, Rect2 anchor)
    {
        bool escape = input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape };
        System.Numerics.Vector2? press = input is InputEventMouseButton { Pressed: true } button ? new System.Numerics.Vector2(button.GlobalPosition.X, button.GlobalPosition.Y) : null;
        return PopoverClosing.Of(escape, press, RectOf(popover), RectOf(anchor));
    }

    /// <summary>Turns a Godot rectangle into the rectangle that the popover rules read.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps Godot types out of <see cref="PopoverPlacement"/> and <see cref="PopoverClosing"/>.</para>
    /// <para>When to use: In <see cref="Place"/> and <see cref="CloseBy"/>.</para>
    /// <para>Expected outcome: The same position and size, in single precision.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rect">The Godot rectangle.</param>
    private static PopoverRect RectOf(Rect2 rect) => new(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
}
