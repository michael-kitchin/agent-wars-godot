using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Says why an anchored popover should close.</summary>
/// <remarks>
/// <para>Purpose: Lets each popover run its own closing side effects while the test of the input is shared.</para>
/// <para>When to use: As the result of <see cref="PopoverChrome.CloseBy"/>.</para>
/// <para>Expected outcome: One of the three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum PopoverClose
{
    /// <summary>The input does not close the popover.</summary>
    None,

    /// <summary>Escape was pressed. The caller marks the input handled.</summary>
    Escape,

    /// <summary>The mouse was pressed outside the popover and its anchor.</summary>
    PressOutside,
}

/// <summary>Builds the frame, the title bar, the placement and the closing test that the anchored popovers share.</summary>
/// <remarks>
/// <para>Purpose: The commander popover and the game options popover look and behave alike. This keeps one copy of what they share and leaves what differs (the title, the layer, the closing side effects) to each.</para>
/// <para>When to use: In a popover's <c>_Ready</c>, <c>_Input</c> and placement.</para>
/// <para>Expected outcome: The same frame, bar and position the two popovers had before they shared this.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PopoverChrome
{
    /// <summary>The margin that keeps a popover inside the window.</summary>
    private const float WindowMargin = 12f;

    /// <summary>The gap between a popover and its anchor.</summary>
    private const float AnchorGap = 6f;

    /// <summary>Makes the popover's frame box.</summary>
    /// <remarks>
    /// <para>Purpose: A 6 px rounded panel with a 10 px margin and the soft shadow.</para>
    /// <para>When to use: For the "panel" style box of an anchored popover.</para>
    /// <para>Expected outcome: A new box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static StyleBoxFlat Frame() => ChromeTheme.PanelBox(6, margins: PanelMargins.All(10f), shadow: new PanelShadow(new Color(0f, 0f, 0f, 0.35f), 12, Vector2.Zero));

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
    /// <para>Purpose: Keeps the popover inside the window with a 12 px margin.</para>
    /// <para>When to use: After the popover's size settled.</para>
    /// <para>Expected outcome: The global position for the popover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The anchor's rectangle in the window.</param>
    /// <param name="size">The popover's size.</param>
    /// <param name="room">The window's size.</param>
    public static Vector2 Place(Rect2 anchor, Vector2 size, Vector2 room)
    {
        float left = Mathf.Clamp(anchor.Position.X + (anchor.Size.X - size.X) / 2f, WindowMargin, Mathf.Max(WindowMargin, room.X - size.X - WindowMargin));
        float below = anchor.End.Y + AnchorGap;
        float top = below + size.Y <= room.Y - WindowMargin ? below : Mathf.Max(WindowMargin, anchor.Position.Y - AnchorGap - size.Y);
        return new Vector2(left, top);
    }

    /// <summary>Tells whether an input closes the popover.</summary>
    /// <remarks>
    /// <para>Purpose: Escape and a press outside both the popover and its anchor close it, as in the reference. A press on the anchor is left to the anchor's button.</para>
    /// <para>When to use: In <c>_Input</c> of a visible popover.</para>
    /// <para>Expected outcome: Escape, PressOutside or None. Only Escape is to be marked as handled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The input.</param>
    /// <param name="popover">The popover's rectangle in the window.</param>
    /// <param name="anchor">The anchor's rectangle in the window.</param>
    public static PopoverClose CloseBy(InputEvent input, Rect2 popover, Rect2 anchor)
    {
        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            return PopoverClose.Escape;
        }

        if (input is InputEventMouseButton { Pressed: true } press && !popover.HasPoint(press.GlobalPosition) && !anchor.HasPoint(press.GlobalPosition))
        {
            return PopoverClose.PressOutside;
        }

        return PopoverClose.None;
    }
}
