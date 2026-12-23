using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The keyboard focus of the chat panel's controls.</summary>
/// <remarks>
/// <para>Purpose: The reference's chat panel is reached with Tab in page order: Expand, the recipient, the message field and Send, then each staged line's Edit and Cancel. This gives the port's controls the same ring and the same order, and keeps a mouse click from leaving a button holding the focus, so the arrow keys still pan the map.</para>
/// <para>When to use: By <see cref="ChatPanel"/>, <see cref="ChatTabRow"/> and <see cref="ChatStagedList"/> when they make or fill their controls.</para>
/// <para>Expected outcome: Each control draws a thin ring while it holds the focus, and Tab and Shift+Tab walk the controls in a ring.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ChatFocus
{
    /// <summary>The ring that a focused control draws, made once.</summary>
    private static readonly StyleBoxFlat Ring = MakeRing();

    /// <summary>Gives a control the ring and keyboard focus.</summary>
    /// <remarks>
    /// <para>Purpose: The theme draws no focus on buttons, and the keyboard needs to see where it is.</para>
    /// <para>When to use: When the control is made.</para>
    /// <para>Expected outcome: The control takes focus from the keyboard and the mouse, and draws the ring.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    public static void Enable(Control control)
    {
        control.FocusMode = Control.FocusModeEnum.All;
        control.AddThemeStyleboxOverride("focus", Ring);
    }

    /// <summary>Draws the ring over a control that has no focus style of its own.</summary>
    /// <remarks>
    /// <para>Purpose: A panel container ignores the "focus" style, so its own draw call adds the ring.</para>
    /// <para>When to use: From the control's <c>_Draw</c>.</para>
    /// <para>Expected outcome: A ring over the control while it holds the focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    public static void DrawRing(Control control)
    {
        if (control.HasFocus())
        {
            control.DrawStyleBox(Ring, new Rect2(Vector2.Zero, control.Size));
        }
    }

    /// <summary>Links controls so that Tab visits them in the given order, and wraps around.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's page order, regardless of where the controls sit in the tree.</para>
    /// <para>When to use: After the panel's content changed.</para>
    /// <para>Expected outcome: Each control's next and previous neighbours name the ones around it in the order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The controls, in the order Tab should visit them. Hidden ones are skipped.</param>
    public static void Chain(IEnumerable<Control> order)
    {
        Control[] controls = [.. order.Where(control => control.IsVisibleInTree() && !control.IsQueuedForDeletion() && control.FocusMode != Control.FocusModeEnum.None && control is not BaseButton { Disabled: true })];
        for (int index = 0; index < controls.Length; index++)
        {
            controls[index].FocusNext = controls[(index + 1) % controls.Length].GetPath();
            controls[index].FocusPrevious = controls[(index + controls.Length - 1) % controls.Length].GetPath();
        }
    }

    private static StyleBoxFlat MakeRing()
    {
        var ring = new StyleBoxFlat { DrawCenter = false, BorderColor = ChromeTheme.ToColor(ChromeColors.Accent) };
        ring.SetBorderWidthAll(1);
        ring.SetCornerRadiusAll(3);
        return ring;
    }
}
