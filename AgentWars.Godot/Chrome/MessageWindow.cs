using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The window that shows what the commanders say.</summary>
/// <remarks>
/// <para>Purpose: Electron's AI strategy toast: a row of tabs, one for each AI opponent, over the words of the chosen one. The texts are plain text, never markup, and the window has no field to write in.</para>
/// <para>When to use: Created once for a match and drawn by <see cref="AgentWars.Godot.Play.MatchMessages"/>.</para>
/// <para>Expected outcome: A panel at the top of the map, left of the console, that is shown while the model says it is open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MessageWindow : PanelContainer
{
    /// <summary>The least width of the window.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps its band at 280 pixels or more.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 280.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float MinWidth = 280f;

    /// <summary>The space around the window.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sets the band 12 pixels from the map's edge.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float Inset = 12f;

    /// <summary>The row of tabs.</summary>
    /// <remarks>
    /// <para>Purpose: One button for each opponent, which never wraps.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HBoxContainer _tabs = new() { Name = "MessageTabs" };

    /// <summary>The dismiss button.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's close button.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: A flat button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Button _close = new() { Text = "\u00d7", Name = "MessageClose", Flat = true, FocusMode = FocusModeEnum.None, SizeFlagsVertical = SizeFlags.ShrinkBegin, TooltipText = "Dismiss" };

    /// <summary>The scroll that holds the words.</summary>
    /// <remarks>
    /// <para>Purpose: A long note scrolls inside the window and is never cut.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A scroll with no sideways scrolling.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = "MessageScroll" };

    /// <summary>The words of the chosen tab.</summary>
    /// <remarks>
    /// <para>Purpose: Sections one under the other.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly VBoxContainer _body = new() { Name = "MessageBody", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The width of the window.</summary>
    /// <remarks>
    /// <para>Purpose: Fixed while it is shown, so switching a tab does not move it.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float _wanted = MinWidth;

    /// <summary>The italic face for broadcasts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a broadcast in italics, and the theme's font has no italic face of its own.</para>
    /// <para>When to use: By <see cref="Words"/>.</para>
    /// <para>Expected outcome: The system font in its italic face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SystemFont Italic = new() { FontNames = ["system-ui", "Segoe UI", "Segoe UI Symbol", "sans-serif"], FontItalic = true };

    /// <summary>Told when the player clicks an enabled tab.</summary>
    /// <remarks>
    /// <para>Purpose: The model restarts the 24 seconds and chooses the tab.</para>
    /// <para>When to use: By the match screen.</para>
    /// <para>Expected outcome: Raised with the side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId>? TabChosen;

    /// <summary>Told when the player presses the close button.</summary>
    /// <remarks>
    /// <para>Purpose: The model shuts the window.</para>
    /// <para>When to use: By the match screen.</para>
    /// <para>Expected outcome: Raised once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Dismissed;

    /// <summary>Builds the frame.</summary>
    /// <remarks>
    /// <para>Purpose: The same panel and border as the other toasts.</para>
    /// <para>When to use: Called by the engine when the node enters the tree.</para>
    /// <para>Expected outcome: A hidden window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 12f, ContentMarginRight = 6f, ContentMarginTop = 8f, ContentMarginBottom = 8f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(2);
        AddThemeStyleboxOverride("panel", box);
        _tabs.AddThemeConstantOverride("separation", 4);
        var top = new HBoxContainer();
        top.AddChild(_tabs);
        top.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        top.AddChild(_close);
        _close.Pressed += () => Dismissed?.Invoke();
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        column.AddChild(top);
        _scroll.AddChild(_body);
        column.AddChild(_scroll);
        AddChild(column);
        Visible = false;
    }

    /// <summary>Draws the window for a model.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs, the chosen one marked, and the words of the chosen tab. Texts are put in as text, with side codes replaced by names.</para>
    /// <para>When to use: Whenever the model changes.</para>
    /// <para>Expected outcome: A hidden window when the model is shut, and the tabs and words otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The state of the window.</param>
    /// <param name="seatNames">The name of each side, for the recipients of lines.</param>
    /// <param name="codeNames">The table that turns a side code in a text into a name.</param>
    public void Show(MessageWindowModel model, IReadOnlyDictionary<SeatId, string> seatNames, IReadOnlyDictionary<string, string> codeNames)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(seatNames);
        ArgumentNullException.ThrowIfNull(codeNames);
        Visible = model.Open;
        Empty(_tabs);
        Empty(_body);
        if (!model.Open)
        {
            return;
        }

        float width = 0f;
        foreach (MessageTab tab in model.Tabs.Tabs)
        {
            Button button = TabButton(tab, tab.Seat == model.Tabs.Selected);
            _tabs.AddChild(button);
            width += button.CustomMinimumSize.X + 4f;
        }

        _wanted = Math.Max(MinWidth, width + _close.GetCombinedMinimumSize().X + 40f);
        MessageTab? chosen = model.Tabs.Tabs.FirstOrDefault(tab => tab.Seat == model.Tabs.Selected);
        if (chosen is not { Enabled: true })
        {
            return;
        }

        foreach (MessageSection section in MessageSections.Of(chosen.Spoken))
        {
            AddSection(section, seatNames, codeNames);
        }

        if (chosen.Absence is { } absence)
        {
            _body.AddChild(Words(absence, absence, false));
        }
    }

    /// <summary>Sets the window's place and size.</summary>
    /// <remarks>
    /// <para>Purpose: The band is at the top of the map, 12 pixels in from the console, as wide as its tabs need but never wider than the map.</para>
    /// <para>When to use: Every frame while the window is shown.</para>
    /// <para>Expected outcome: A window that fits in the map, with its words in a scroll of at most 40 percent of the map's height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rightEdge">The left edge of the console.</param>
    /// <param name="area">The size of the match screen.</param>
    /// <param name="top">The y of the window's top edge, under the bar.</param>
    public void Place(float rightEdge, Vector2 area, float top)
    {
        float width = Math.Min(_wanted, Math.Max(MinWidth, rightEdge - (2f * Inset)));
        float beside = GetThemeStylebox("panel").GetMinimumSize().X;
        _body.CustomMinimumSize = new Vector2(Math.Max(width - beside - _scroll.GetVScrollBar().GetCombinedMinimumSize().X, 0f), 0f);
        float room = (area.Y * 0.4f) - 60f;
        _scroll.CustomMinimumSize = new Vector2(0f, Math.Min(Math.Max(_body.GetCombinedMinimumSize().Y, 0f), Math.Max(room, 46f)));
        Size = new Vector2(width, 0f);
        Position = new Vector2(rightEdge - Inset - Size.X, top);
    }

    /// <summary>Removes the children of a container.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs and the words are drawn again each time.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: No children.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="holder">The container.</param>
    private static void Empty(Node holder)
    {
        foreach (Node child in holder.GetChildren())
        {
            holder.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Makes the button of one tab.</summary>
    /// <remarks>
    /// <para>Purpose: A side's number flag and its name. A tab that is off is disabled, the chosen tab is bold with an underline, and the full name is the tooltip.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A button that raises <see cref="TabChosen"/> when pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    /// <param name="chosen">Whether it is the chosen tab.</param>
    /// <returns>The button.</returns>
    private Button TabButton(MessageTab tab, bool chosen)
    {
        var label = new Label { Text = tab.Label, MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        if (chosen)
        {
            label.AddThemeFontOverride("font", ChromeTheme.Bold);
        }

        var badge = new SeatBadge { MouseFilter = MouseFilterEnum.Ignore };
        badge.Show(tab.Seat.Number);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 5);
        row.AddChild(badge);
        row.AddChild(label);
        float textWidth = Math.Min(label.GetMinimumSize().X, 150f);
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.CustomMinimumSize = new Vector2(textWidth, 0f);
        float wide = row.GetCombinedMinimumSize().X + 18f;
        var button = new Button { Name = "MessageTab" + tab.Seat.Number, Disabled = !tab.Enabled, FocusMode = FocusModeEnum.None, TooltipText = tab.Label, CustomMinimumSize = new Vector2(wide, 26f), ClipContents = true };
        var frame = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Accent), BorderWidthBottom = chosen ? 2 : 0 };
        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" })
        {
            button.AddThemeStyleboxOverride(state, frame);
        }

        row.SetAnchorsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 8f;
        row.OffsetRight = -6f;
        row.Modulate = tab.Enabled ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
        button.AddChild(row);
        SeatId seat = tab.Seat;
        button.Pressed += () => TabChosen?.Invoke(seat);
        return button;
    }

    /// <summary>Draws one section of the chosen tab.</summary>
    /// <remarks>
    /// <para>Purpose: A bold heading, then the broadcast in italics after the megaphone, one line for each message with an arrow, the recipient's flag and name, or the strategy text.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The section is added to the body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="section">The section.</param>
    /// <param name="seatNames">The name of each side.</param>
    /// <param name="codeNames">The table for side codes in texts.</param>
    private void AddSection(MessageSection section, IReadOnlyDictionary<SeatId, string> seatNames, IReadOnlyDictionary<string, string> codeNames)
    {
        var title = new Label { Text = section.Title + ":", MouseFilter = MouseFilterEnum.Ignore };
        title.AddThemeFontOverride("font", ChromeTheme.Bold);
        _body.AddChild(title);
        if (section.Broadcast is { } broadcast)
        {
            var row = new HBoxContainer { Name = "Broadcast" };
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(new Label { Text = MessageSections.BroadcastIcon, SizeFlagsVertical = SizeFlags.ShrinkBegin });
            row.AddChild(Words(SideCodeText.Replace(broadcast, codeNames), broadcast, true));
            _body.AddChild(row);
        }

        foreach (SpokenLine line in section.Lines)
        {
            var row = new HBoxContainer { Name = "Line" + line.To.Number };
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(new Label { Text = MessageSections.Arrow, SizeFlagsVertical = SizeFlags.ShrinkBegin });
            var badge = new SeatBadge { SizeFlagsVertical = SizeFlags.ShrinkBegin };
            badge.Show(line.To.Number);
            row.AddChild(badge);
            string name = seatNames.TryGetValue(line.To, out string? known) ? known : "Side " + line.To.Number;
            string raw = name + ": " + line.Text;
            row.AddChild(Words(SideCodeText.Replace(raw, codeNames), raw, false));
            _body.AddChild(row);
        }

        if (section.Body.Length > 0)
        {
            _body.AddChild(Words(SideCodeText.Replace(section.Body, codeNames), section.Body, false));
        }
    }

    /// <summary>Makes a label of plain words.</summary>
    /// <remarks>
    /// <para>Purpose: The text is added as text, so BBCode, HTML and placeholders in it show as they are. When side codes were replaced, hovering shows the original.</para>
    /// <para>When to use: By <see cref="AddSection"/> and <see cref="Show"/>.</para>
    /// <para>Expected outcome: A label that wraps and is never wider than the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The text to draw.</param>
    /// <param name="original">The text before side codes were replaced.</param>
    /// <param name="italic">Whether to draw it in italics.</param>
    /// <returns>The label.</returns>
    private static ReportBody Words(string shown, string original, bool italic)
    {
        var body = new ReportBody { MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        if (italic)
        {
            body.AddThemeFontOverride("italics_font", Italic);
            body.PushItalics();
            body.AddText(shown);
            body.Pop();
        }
        else
        {
            body.ShowPlain(shown);
        }

        if (!string.Equals(shown, original, StringComparison.Ordinal))
        {
            body.TooltipText = original;
        }

        return body;
    }
}
