using System.Collections.Immutable;
using AgentWars.Presentation.Chat;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Draws the chosen tab's history of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: Shows the turn groups with their rows and keeps the scroll place, as the reference's history does.</para>
/// <para>When to use: Inside <see cref="ChatPanel"/>, filled with each change of the content.</para>
/// <para>Expected outcome: A scrolling list. It stays where it was unless it was within 8 px of the bottom, or it is told to go to the latest line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChatHistoryView : ScrollContainer
{
    /// <summary>How near the bottom still counts as at the bottom.</summary>
    private const float BottomSlack = 8f;

    /// <summary>The list of groups.</summary>
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>How many frames are left before the view jumps to the latest line.</summary>
    /// <remarks>
    /// <para>Purpose: The scroll range is known only after the new rows are laid out.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Zero when nothing is pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _jumpFrames;

    /// <summary>Makes an empty history.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the scrolling and the padding.</para>
    /// <para>When to use: When the panel is built.</para>
    /// <para>Expected outcome: A view with no horizontal scrolling.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatHistoryView()
    {
        Name = "History";
        HorizontalScrollMode = ScrollMode.Disabled;
        _list.AddThemeConstantOverride("separation", 4);
        var padding = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            padding.AddThemeConstantOverride("margin_" + side, 8);
        }

        padding.AddChild(_list);
        AddChild(padding);
    }

    /// <summary>How tall the whole list is.</summary>
    /// <remarks>
    /// <para>Purpose: The panel sizes the history by its content, up to a limit.</para>
    /// <para>When to use: By the panel each frame.</para>
    /// <para>Expected outcome: The height of the rows and their padding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float ContentHeight => _list.GetParent<Control>().GetCombinedMinimumSize().Y;

    /// <summary>Draws the groups.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the rows. An empty tab says so.</para>
    /// <para>When to use: When the content changes while the panel is unfolded, and when it unfolds.</para>
    /// <para>Expected outcome: The view goes to the latest line when it was at the bottom or when asked to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The turn groups, oldest first.</param>
    /// <param name="toLatest">Whether to go to the latest line whatever the scroll place was.</param>
    public void Fill(ImmutableArray<ChatTurnGroup> groups, bool toLatest)
    {
        bool atBottom = ScrollVertical + Size.Y >= ContentHeight - BottomSlack;
        foreach (Node child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }

        if (groups.IsDefaultOrEmpty)
        {
            var empty = new Label { Text = ChatTexts.Empty };
            empty.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            _list.AddChild(empty);
        }

        foreach (ChatTurnGroup group in groups)
        {
            var heading = new Label { Text = group.Heading };
            heading.AddThemeFontSizeOverride("font_size", 12);
            heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            heading.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            _list.AddChild(heading);
            foreach (ChatRow row in group.Rows)
            {
                _list.AddChild(RowOf(row));
            }
        }

        if (toLatest || atBottom)
        {
            _jumpFrames = 3;
        }
    }

    /// <summary>Goes to the latest line once the rows are laid out.</summary>
    /// <remarks>
    /// <para>Purpose: A scroll set before the layout is clamped to the old range.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The view sits at its end after a few frames.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_jumpFrames > 0 && Visible)
        {
            _jumpFrames--;
            ScrollVertical = (int)Math.Ceiling(GetVScrollBar().MaxValue);
        }
    }

    /// <summary>Makes the row of one line.</summary>
    /// <remarks>
    /// <para>Purpose: "{flag} {sender} → {flag} {recipient}: {text}", with the viewer's own rows in semibold and the original text as a tip when side codes were replaced.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: A flow of plain labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static HFlowContainer RowOf(ChatRow row)
    {
        HFlowContainer flow = FlagWords.Flow();
        FlagWords.AddSide(flow, row.FromSeat.Number, row.FromName, row.IsOwn);
        FlagWords.AddWords(flow, ChatTexts.Arrow, row.IsOwn, false);
        string mark = row.InBattle ? ChatTexts.BattleMark : string.Empty;
        if (row.ToSeat is { } to)
        {
            FlagWords.AddSide(flow, to.Number, row.ToName, row.IsOwn);
            FlagWords.AddWords(flow, mark + ": " + row.Text, row.IsOwn, false);
        }
        else
        {
            FlagWords.AddWords(flow, row.ToName + mark + ": " + row.Text, row.IsOwn, false);
        }

        if (row.OriginalText is { } original)
        {
            flow.SetTip(original);
        }

        return flow;
    }
}
