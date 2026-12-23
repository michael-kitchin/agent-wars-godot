using AgentWars.Presentation.Chat;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>One tab of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: A flag, a name and a count chip that act as one button.</para>
/// <para>When to use: Made by <see cref="ChatTabRow"/>.</para>
/// <para>Expected outcome: A raised box when chosen, with a count chip when the tab has unread lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChatTabButton : PanelContainer
{
    /// <summary>Raised when the tab is clicked with the left button.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the row.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised on release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Pressed;

    /// <summary>Makes a tab.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the flag, name and count, and sets the tip.</para>
    /// <para>When to use: By <see cref="ChatTabRow.Fill"/>.</para>
    /// <para>Expected outcome: A tab that takes the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    /// <param name="chosen">Whether it is the chosen one.</param>
    public ChatTabButton(ChatTab tab, bool chosen)
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        FocusMode = FocusModeEnum.All;
        Key = tab.Key;
        var box = new StyleBoxFlat
        {
            BgColor = ChromeTheme.ToColor(chosen ? ChromeColors.Raised : ChromeColors.Bar),
            BorderColor = ChromeTheme.ToColor(chosen ? ChromeColors.Accent : ChromeColors.Divider),
        };
        box.SetCornerRadiusAll(4);
        box.SetBorderWidthAll(1);
        box.ContentMarginLeft = 8f;
        box.ContentMarginRight = 8f;
        box.ContentMarginTop = 3f;
        box.ContentMarginBottom = 3f;
        AddThemeStyleboxOverride("panel", box);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 5);
        if (tab.SeatNumber is { } number)
        {
            var badge = new SeatBadge();
            badge.Show(number);
            row.AddChild(badge);
        }

        var label = new Label { Text = tab.Label, MouseFilter = MouseFilterEnum.Ignore };
        if (chosen)
        {
            label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        row.AddChild(label);
        if (tab.Unread > 0)
        {
            row.AddChild(Chip(tab.Unread));
        }

        AddChild(row);
        this.SetTip(tab.Key.Seat is null ? ControlTipKind.ChatPublicTab : ControlTipKind.ChatTab);
    }

    /// <summary>Raises <see cref="Pressed"/> on a left click.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the tab a button.</para>
    /// <para>When to use: Called by the engine for events over the tab.</para>
    /// <para>Expected outcome: The event is raised once on release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    /// <summary>Gives the tab that this button stands for.</summary>
    /// <remarks>
    /// <para>Purpose: A rebuilt row gives the focus back to the button of the same tab.</para>
    /// <para>When to use: By <see cref="ChatTabRow"/>.</para>
    /// <para>Expected outcome: The tab's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatTabKey Key { get; }

    /// <summary>Draws the focus ring and redraws when the focus comes or goes.</summary>
    /// <remarks>
    /// <para>Purpose: The panel container draws no focus of its own.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A ring while the button holds the focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw() => ChatFocus.DrawRing(this);

    /// <summary>Redraws when the focus comes or goes.</summary>
    /// <remarks>
    /// <para>Purpose: Shows and hides the ring.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A redraw on a focus change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="what">The notification.</param>
    public override void _Notification(int what)
    {
        if (what is (int)NotificationFocusEnter or (int)NotificationFocusExit)
        {
            QueueRedraw();
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_accept"))
        {
            Pressed?.Invoke();
            AcceptEvent();
            return;
        }

        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            Pressed?.Invoke();
            AcceptEvent();
        }
    }

    /// <summary>Makes the count chip.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how many lines arrived since the tab was last read.</para>
    /// <para>When to use: By the constructor, for a tab with unread lines.</para>
    /// <para>Expected outcome: A small rounded chip with the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The unread count.</param>
    private static Label Chip(int count)
    {
        var chip = new Label { Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture), MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
        chip.AddThemeFontSizeOverride("font_size", 10);
        chip.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Accent) };
        box.SetCornerRadiusAll(8);
        box.ContentMarginLeft = 5f;
        box.ContentMarginRight = 5f;
        box.ContentMarginTop = 0f;
        box.ContentMarginBottom = 0f;
        chip.AddThemeStyleboxOverride("normal", box);
        return chip;
    }
}
