using System.Collections.Immutable;
using AgentWars.Presentation.Chat;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The lines staged to go out, above the chat panel's bar.</summary>
/// <remarks>
/// <para>Purpose: Shows each draft with Edit and cancel, under a caption that says when it is sent.</para>
/// <para>When to use: Inside <see cref="ChatPanel"/>, refilled with each change of the content.</para>
/// <para>Expected outcome: Hidden with no drafts. Its rows scroll when they would not leave room for the bar.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChatStagedList : VBoxContainer
{
    /// <summary>The most the rows may take before they scroll.</summary>
    private const float MaxRowsHeight = 120f;

    /// <summary>The rows' container.</summary>
    private readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The caption that says when the staged lines go out.</summary>
    private readonly Label _caption = new();

    /// <summary>The scrolling frame of the rows.</summary>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

    /// <summary>Raised when Edit is pressed on a row.</summary>
    /// <remarks>
    /// <para>Purpose: The panel puts the draft back in the field.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the draft's tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ChatTabKey>? EditPressed;

    /// <summary>Raised when cancel is pressed on a row.</summary>
    /// <remarks>
    /// <para>Purpose: The panel discards the draft.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the draft's tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ChatTabKey>? CancelPressed;

    /// <summary>Makes an empty, hidden list.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the caption and the scrolling rows.</para>
    /// <para>When to use: When the panel is built.</para>
    /// <para>Expected outcome: A hidden list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatStagedList()
    {
        Name = "Staged";
        Visible = false;
        AddThemeConstantOverride("separation", 2);
        var caption = _caption;
        caption.Text = ChatTexts.StagedCaption;
        caption.AddThemeFontSizeOverride("font_size", 11);
        caption.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        var padding = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        padding.AddThemeConstantOverride("margin_left", 8);
        padding.AddThemeConstantOverride("margin_right", 8);
        padding.AddThemeConstantOverride("margin_top", 4);
        padding.AddChild(caption);
        AddChild(padding);
        _rows.AddThemeConstantOverride("separation", 2);
        var inner = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        inner.AddThemeConstantOverride("margin_left", 8);
        inner.AddThemeConstantOverride("margin_right", 4);
        inner.AddChild(_rows);
        _scroll.AddChild(inner);
        AddChild(_scroll);
    }

    /// <summary>Draws the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the rows with the current drafts.</para>
    /// <para>When to use: When the content changes.</para>
    /// <para>Expected outcome: One row for each draft, with Edit and cancel disabled and given a tip while the seat is Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The staged rows, in order.</param>
    /// <param name="isReady">Whether the seat is Ready.</param>
    /// <param name="withBeat">Whether the lines go out with the next beat of a battle.</param>
    public void Fill(ImmutableArray<ChatStagedRow> rows, bool isReady, bool withBeat = false)
    {
        _caption.Text = ChatTexts.Caption(withBeat);
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (ChatStagedRow row in rows)
        {
            _rows.AddChild(RowOf(row, isReady));
        }

        Visible = !rows.IsDefaultOrEmpty;
    }

    /// <summary>Gives the Edit and Cancel buttons, line by line.</summary>
    /// <remarks>
    /// <para>Purpose: The panel chains them into its keyboard order, after Send.</para>
    /// <para>When to use: After the list was filled.</para>
    /// <para>Expected outcome: The buttons that can be pressed, none while Ready is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<Control> Buttons() => _rows.GetChildren().SelectMany(row => row.GetChildren().OfType<Button>()).Where(button => !button.Disabled);

    /// <summary>Sets the rows' height.</summary>
    /// <remarks>
    /// <para>Purpose: The rows take their own height, up to a limit, and scroll beyond it.</para>
    /// <para>When to use: Each frame while visible.</para>
    /// <para>Expected outcome: The scroll frame's height follows its rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Fit() => _scroll.CustomMinimumSize = new Vector2(0f, Math.Min(MaxRowsHeight, _rows.GetParent<Control>().GetCombinedMinimumSize().Y));

    /// <summary>Makes one row.</summary>
    /// <remarks>
    /// <para>Purpose: "{flag} {name} → {flag} {name}: {text}", cut with an ellipsis, with the full line as the tip, then Edit and cancel.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: A row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="isReady">Whether the seat is Ready.</param>
    private HBoxContainer RowOf(ChatStagedRow row, bool isReady)
    {
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        line.AddThemeConstantOverride("separation", 4);
        var from = new SeatBadge();
        from.Show(row.FromSeat.Number);
        line.AddChild(from);
        line.AddChild(new Label { Text = row.FromName + " " + ChatTexts.Arrow });
        if (row.Tab.Seat is { } to)
        {
            var badge = new SeatBadge();
            badge.Show(to.Number);
            line.AddChild(badge);
        }

        var text = new Label { Text = row.ToName + ": " + row.Text, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(20f, 0f), MouseFilter = MouseFilterEnum.Pass };
        text.SetTip(row.FullLine);
        line.AddChild(text);
        line.AddChild(IconButton(ChromeIcons.Pencil, ControlTipKind.ChatEdit, isReady, () => EditPressed?.Invoke(row.Tab)));
        line.AddChild(IconButton(ChromeIcons.Cross, ControlTipKind.ChatCancel, isReady, () => CancelPressed?.Invoke(row.Tab)));
        return line;
    }

    /// <summary>Makes a small icon button.</summary>
    /// <remarks>
    /// <para>Purpose: Edit and cancel look and act alike.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: A 24 px button that is disabled with the Ready tip while the seat is Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    /// <param name="tip">The tip while enabled.</param>
    /// <param name="isReady">Whether the seat is Ready.</param>
    /// <param name="pressed">What to do when pressed.</param>
    private static Button IconButton(Texture2D icon, ControlTipKind tip, bool isReady, Action pressed)
    {
        var button = new Button { Icon = icon, CustomMinimumSize = new Vector2(24f, 22f), IconAlignment = HorizontalAlignment.Center, Disabled = isReady };
        ChatFocus.Enable(button);
        button.SetTip(() => isReady ? ChatTexts.ReadyBlock : ControlTips.Text(tip));
        button.Pressed += pressed;
        return button;
    }
}
