using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Commanders tab of the console: Start or Stop, a sentence, and one card for each AI commander.</summary>
/// <remarks>
/// <para>Purpose: The reference's tab, without its tool groups and activity log, which come later. The button turns planning on and off for every model, and the cards show each commander's state and cost.</para>
/// <para>When to use: One in the console, shown through <see cref="Show"/>.</para>
/// <para>Expected outcome: The tab holds no state of its own. It builds a row once for each seat and changes the rows' words in place, so the clock of a planning card moves without new nodes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class CommandersTab : VBoxContainer
{
    /// <summary>The tip of Start and Stop, which follows the last model shown.</summary>
    private string _tip = CommandersModel.Empty.ToggleTip;

    /// <summary>Start or Stop.</summary>
    private readonly Button _toggle = new() { Name = "PlanningToggle", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0f, 46f) };

    /// <summary>The sentence beside the button.</summary>
    private readonly Label _sentence = new() { Name = "PlanningSentence", AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };

    /// <summary>The rows, one for each AI seat, in seat order.</summary>
    private readonly VBoxContainer _cards = new() { Name = "CommanderCards" };

    /// <summary>The rows by seat.</summary>
    private readonly Dictionary<SeatId, CommanderCardRow> _rows = [];

    /// <summary>The grid of tool groups under the cards.</summary>
    private readonly ToolGroupsView _tools = new() { Name = "ToolGroups" };

    /// <summary>The commanders' activity log at the bottom of the tab.</summary>
    private readonly ActivityLogView _activity = new() { Name = "ActivityLog" };

    /// <summary>The parts that only the computer that hosts the commanders may use.</summary>
    private readonly List<Control> _controls = [];

    /// <summary>Whether the tab shows the cards and nothing to change.</summary>
    private bool _readOnly;

    /// <summary>Whether the tab shows the cards and nothing to change.</summary>
    /// <remarks>
    /// <para>Purpose: A joined player has no keys, no planning switch, no tool groups and no activity log. The cards stay, with the model's name in place of the button's text.</para>
    /// <para>When to use: Once, when the match's interface is built, before the first view.</para>
    /// <para>Expected outcome: The start row, the tool groups and the log are hidden, and the cards' buttons are disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            foreach (Control control in _controls)
            {
                control.Visible = !value;
            }

            foreach (CommanderCardRow row in _rows.Values)
            {
                row.ReadOnly = value;
            }
        }
    }

    /// <summary>Whether the cards ignore presses while a replay is on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables the card summaries and guards their popovers during a replay. Unlike <see cref="ReadOnly"/>, no control is hidden.</para>
    /// <para>When to use: When a replay of the running match starts or ends.</para>
    /// <para>Expected outcome: Each card's button is disabled and ignores the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Inert
    {
        get => _inert;
        set
        {
            _inert = value;
            foreach (CommanderCardRow row in _rows.Values)
            {
                row.Inert = value;
            }
        }
    }

    /// <summary>Whether the cards ignore presses.</summary>
    private bool _inert;

    /// <summary>Adds a part that a read-only tab hides.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the list of hidden parts in step with what is built.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: The control is a child of the tab and is hidden with <see cref="ReadOnly"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    private void AddControl(Control control)
    {
        _controls.Add(control);
        AddChild(control);
    }

    /// <summary>Raised when the player presses Start or Stop.</summary>
    /// <remarks>
    /// <para>Purpose: The tab does not know the host. Whoever owns the match starts or stops planning.</para>
    /// <para>When to use: Subscribed once, by the match's commanders.</para>
    /// <para>Expected outcome: Raised on each press of an enabled button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? TogglePressed;

    /// <summary>Raised when the player presses a card's button.</summary>
    /// <remarks>
    /// <para>Purpose: The tab does not know the popover.</para>
    /// <para>When to use: Subscribed once, by the match's commanders.</para>
    /// <para>Expected outcome: Raised with the seat and the button to anchor the popover to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId, Control>? SummaryPressed;

    /// <summary>Raised with a group's id when its cell is pressed.</summary>
    public event Action<string>? ToolToggled;

    /// <summary>Builds the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the button row, the heading with "cost this match", and the card list.</para>
    /// <para>When to use: Once, when the node enters the tree.</para>
    /// <para>Expected outcome: An empty tab with a disabled Start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 12);
        _toggle.AddThemeFontSizeOverride("font_size", 16);
        _toggle.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _toggle.Pressed += () => TogglePressed?.Invoke();
        _toggle.SetTip(() => _tip);
        _sentence.AddThemeFontSizeOverride("font_size", 13);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 10);
        top.AddChild(_toggle);
        top.AddChild(_sentence);
        AddControl(top);
        AddControl(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore });
        var head = new HBoxContainer();
        var heading = new Label { Text = "Commanders" };
        heading.AddThemeFontSizeOverride("font_size", 13);
        heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        var note = new Label { Text = "cost this match", HorizontalAlignment = HorizontalAlignment.Right, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        note.AddThemeFontSizeOverride("font_size", 11);
        note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        head.AddChild(heading);
        head.AddChild(note);
        AddChild(head);
        _cards.AddThemeConstantOverride("separation", 0);
        AddChild(_cards);
        AddControl(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore });
        _tools.Toggled += id => ToolToggled?.Invoke(id);
        AddControl(_tools);
        _tools.Show(ToolGroupsModel.Start);
        AddControl(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore });
        AddControl(_activity);
        _activity.Show(ActivityLog.Empty, []);
        Show(CommandersModel.Empty, DateTimeOffset.UtcNow);
    }

    /// <summary>Draws the tool groups.</summary>
    /// <remarks>
    /// <para>Purpose: The cells follow the model.</para>
    /// <para>When to use: After a press and after a report.</para>
    /// <para>Expected outcome: Counts and pressed states are current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The tool groups.</param>
    public void ShowTools(ToolGroupsModel model) => _tools.Show(model);

    /// <summary>Draws the activity log.</summary>
    /// <remarks>
    /// <para>Purpose: The box follows the match's log.</para>
    /// <para>When to use: When a line is added or the sides change.</para>
    /// <para>Expected outcome: New lines are drawn at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The log.</param>
    /// <param name="sides">The AI sides, for the filter.</param>
    public void ShowActivity(ActivityLog log, System.Collections.Immutable.ImmutableArray<(SeatId Id, string Name)> sides) => _activity.Show(log, sides);

    /// <summary>Shows the commanders' state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the button, the sentence and the cards in step with the model.</para>
    /// <para>When to use: After each view and report, and about four times a second for the clock.</para>
    /// <para>Expected outcome: A row is built for a new seat and freed for a seat that is gone. The button is off until a model leads a seat that plays, and stays on while planning is on, so it can always be stopped.</para>
    /// </remarks>
    /// <param name="model">What the commanders are doing.</param>
    /// <param name="now">The time now.</param>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    public void Show(CommandersModel model, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (_toggle.Text != model.ToggleLabel)
        {
            _toggle.Text = model.ToggleLabel;
        }

        _toggle.Disabled = !model.ToggleEnabled;
        _tip = model.ToggleTip;
        if (_sentence.Text != model.Sentence)
        {
            _sentence.Text = model.Sentence;
        }

        foreach (SeatId gone in _rows.Keys.Where(seat => model.Cards.All(card => card.Seat != seat)).ToList())
        {
            _rows[gone].QueueFree();
            _rows.Remove(gone);
        }

        int index = 0;
        foreach (CommanderCard card in model.Cards)
        {
            if (!_rows.TryGetValue(card.Seat, out CommanderCardRow? row))
            {
                row = CommanderCardRow.Build(card.Seat);
                row.SummaryPressed += (seat, anchor) => SummaryPressed?.Invoke(seat, anchor);
                row.ReadOnly = _readOnly;
                row.Inert = _inert;
                _rows[card.Seat] = row;
                _cards.AddChild(row);
            }

            _cards.MoveChild(row, index++);
            row.Show(card, now);
        }
    }
}
