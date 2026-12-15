using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The "Activity log" section of the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: Draws the filter and the lines of an <see cref="ActivityLog"/> in a text box whose text is never read as markup. Lines can be selected and copied. The box follows new lines until the reader scrolls up, and goes to the newest line when the tab opens.</para>
/// <para>When to use: One in the Commanders tab, drawn from the match's log.</para>
/// <para>Expected outcome: A new line is added at the end without drawing the others again. A line that fell off the front of the log leaves the box too.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ActivityLogView : VBoxContainer
{
    /// <summary>The box's height, in pixels.</summary>
    private const float BoxHeight = 260f;

    /// <summary>The microseconds a frame may spend on lines.</summary>
    private const ulong FrameBudgetMicroseconds = 6000;

    /// <summary>The filter by commander.</summary>
    private readonly OptionButton _filter = new() { Name = "ActivityFilter", SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None };

    /// <summary>The lines.</summary>
    private readonly RichTextLabel _text = new() { Name = "ActivityLines", BbcodeEnabled = false, SelectionEnabled = true, ContextMenuEnabled = true, ScrollActive = true, ScrollFollowing = true, FitContent = false, CustomMinimumSize = new Vector2(0f, BoxHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.Click };

    /// <summary>The absolute index of each line that is drawn, oldest first.</summary>
    private readonly Queue<int> _drawn = new();

    /// <summary>The sides that the filter lists.</summary>
    private ImmutableArray<(SeatId Id, string Name)> _sides = [];

    /// <summary>The seat chosen, or null for all.</summary>
    private SeatId? _chosen;

    /// <summary>The log that was drawn last.</summary>
    private ActivityLog? _log;

    /// <summary>The index of the next line to draw, counted from the start of the match.</summary>
    private int _next;

    /// <summary>Builds the heading, the filter and the box.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the nodes once.</para>
    /// <para>When to use: When the node enters the tree.</para>
    /// <para>Expected outcome: The box scrolls to its newest line each time it is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = "Activity log" };
        heading.AddThemeFontSizeOverride("font_size", 13);
        heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        AddChild(heading);
        _filter.AddItem("All commanders");
        _filter.ItemSelected += index =>
        {
            _chosen = index > 0 && index - 1 < _sides.Length ? _sides[(int)index - 1].Id : null;
            Rebuild();
        };
        AddChild(_filter);
        _text.AddThemeFontSizeOverride("normal_font_size", 11);
        _text.AddThemeColorOverride("default_color", ChromeTheme.ToColor(ChromeColors.Text));
        _text.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Raised), BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthTop = 1, BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1, ContentMarginLeft = 5f, ContentMarginRight = 5f, ContentMarginTop = 5f, ContentMarginBottom = 5f });
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(_text);
        VisibilityChanged += () =>
        {
            if (IsVisibleInTree())
            {
                ScrollToEnd();
            }
        };
    }

    /// <summary>Draws a log.</summary>
    /// <remarks>
    /// <para>Purpose: Brings the box up to date with the match's log and the sides that the filter lists.</para>
    /// <para>When to use: When a line is added and when the sides change.</para>
    /// <para>Expected outcome: Only new lines are drawn, unless the sides or the log was replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The match's log.</param>
    /// <param name="sides">The AI sides, in seat order.</param>
    public void Show(ActivityLog log, ImmutableArray<(SeatId Id, string Name)> sides)
    {
        ArgumentNullException.ThrowIfNull(log);
        if (!sides.SequenceEqual(_sides))
        {
            _sides = sides;
            _filter.Clear();
            _filter.AddItem("All commanders");
            foreach ((SeatId _, string name) in sides)
            {
                _filter.AddItem(name);
            }

            int found = _chosen is { } seat ? sides.ToList().FindIndex(side => side.Id == seat) : -1;
            _filter.Selected = found + 1;
            if (found < 0)
            {
                _chosen = null;
            }
        }

        if (ReferenceEquals(log, _log))
        {
            return;
        }

        bool extends = _log is not null && log.Dropped + log.Lines.Count >= _next;
        _log = log;
        if (!extends)
        {
            Rebuild();
        }
    }

    /// <summary>Draws the lines that are still waiting, within a time budget.</summary>
    /// <remarks>
    /// <para>Purpose: A burst of thousands of lines, or a new filter over a full log, must not hold up a frame. Each frame draws until its budget is spent and goes on in the next.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Lines that fell off the log's front leave the box, and new lines are added at its end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_log is not { } log)
        {
            return;
        }

        ulong start = Time.GetTicksUsec();
        while (_drawn.Count > 0 && _drawn.Peek() < log.Dropped && Time.GetTicksUsec() - start < FrameBudgetMicroseconds)
        {
            _drawn.Dequeue();
            _text.RemoveParagraph(0);
        }

        _next = Math.Max(_next, log.Dropped);
        int end = log.Dropped + log.Lines.Count;
        while (_next < end && Time.GetTicksUsec() - start < FrameBudgetMicroseconds)
        {
            AddLine(log.Lines[_next - log.Dropped], _next);
            _next++;
        }
    }

    /// <summary>Starts drawing the log from its first line.</summary>
    /// <remarks>
    /// <para>Purpose: A new filter, or a new log, replaces the box's text.</para>
    /// <para>When to use: When the filter changes or the log is not an extension of the one drawn.</para>
    /// <para>Expected outcome: The box is empty and the next frames draw the shown lines, so the box follows the newest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Rebuild()
    {
        _text.Clear();
        _drawn.Clear();
        _text.ScrollFollowing = true;
        _next = _log?.Dropped ?? 0;
    }

    /// <summary>Adds one line when the filter shows it.</summary>
    /// <remarks>
    /// <para>Purpose: A line is plain text. An error line has the chrome's error colour.</para>
    /// <para>When to use: For each new line.</para>
    /// <para>Expected outcome: A paragraph of its own, or nothing when the filter hides the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="index">The line's index counted from the start of the match.</param>
    private void AddLine(ActivityLine line, int index)
    {
        if (_chosen is { } seat && line.Seat != seat)
        {
            return;
        }

        if (_drawn.Count > 0)
        {
            _text.Newline();
        }

        if (line.IsError)
        {
            _text.PushColor(ChromeTheme.ToColor(ChromeColors.ErrorText));
        }

        _text.AddText(line.Text);
        if (line.IsError)
        {
            _text.Pop();
        }

        _drawn.Enqueue(index);
    }

    /// <summary>Goes to the newest line.</summary>
    /// <remarks>
    /// <para>Purpose: Showing the tab, or choosing a filter, puts the newest line in view.</para>
    /// <para>When to use: When the tab is shown and after a rebuild.</para>
    /// <para>Expected outcome: The box's scroll is at its end once the text is laid out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ScrollToEnd() => Callable.From(() => _text.ScrollToLine(Math.Max(0, _text.GetLineCount() - 1))).CallDeferred();
}
