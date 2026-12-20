using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The console that docks on the right.</summary>
/// <remarks>
/// <para>Purpose: A rail of tab buttons with a panel beside it, and a footer that holds the commander status, the observer's checkbox and Ready. It starts folded. Only the Orders tab works, and while observing it shows a note in place of the list; the others are shown disabled. Which tab opens and when it folds is decided by <see cref="ConsoleState"/>.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when the view changes.</para>
/// <para>Expected outcome: The panel shows how many orders are queued and what the commanders are doing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ConsoleFrame : HBoxContainer
{
    /// <summary>The width of the panel beside the rail, as the reference's.</summary>
    private const float ContentWidth = 320f;

    /// <summary>The width of the tab rail.</summary>
    private const float RailWidth = 56f;

    /// <summary>The state.</summary>
    private ConsoleState _state = ConsoleState.Start;

    /// <summary>Whether this client observes.</summary>
    private bool _observing;

    /// <summary>The panel beside the rail.</summary>
    private readonly PanelContainer _panel = new() { CustomMinimumSize = new Vector2(ContentWidth, 0f), Visible = false };

    /// <summary>The panel's title.</summary>
    private readonly Label _title = new();

    /// <summary>The panel's first line.</summary>
    private readonly Label _subtitle = new();

    /// <summary>The Commanders tab's content.</summary>
    private readonly CommandersTab _commandersTab = new() { Name = "CommandersTab" };

    /// <summary>The scroll that holds the Commanders tab.</summary>
    private readonly ScrollContainer _commandersScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, Visible = false, Name = "CommandersScroll" };

    /// <summary>What the commanders are doing, as the last report left it.</summary>
    private CommandersModel _commandersModel = CommandersModel.Empty;

    /// <summary>How many seats that still play are ready.</summary>
    private int _readySeats;

    /// <summary>How many seats still play.</summary>
    private int _activeSeats;

    /// <summary>The footer under the content.</summary>
    private readonly VBoxContainer _footer = new();

    /// <summary>The rail's buttons.</summary>
    private readonly VBoxContainer _rail = new();

    /// <summary>The room at the rail's foot that holds Ready while the console is folded.</summary>
    private readonly MarginContainer _railFoot = new();

    /// <summary>The count on the Orders tab.</summary>
    private readonly Label _count = new() { Name = "OrdersCount", Visible = false };

    /// <summary>The list of queued orders.</summary>
    private readonly OrdersTab _orders = new() { Name = "OrdersTab" };

    /// <summary>The match's reports, shown on the Reports tab.</summary>
    private readonly ReportsTab _reports = new() { Name = "ReportsTab" };

    /// <summary>The scrolling box of the Reports tab, shown only while that tab is open.</summary>
    private readonly ScrollContainer _reportsScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, Visible = false, Name = "ReportsScroll" };

    /// <summary>The Build tab's subtitle, kept while another tab shows.</summary>
    /// <remarks>
    /// <para>Purpose: The header shows the count of build hexes whenever the Build tab is opened, without waiting for a new draw.</para>
    /// <para>When to use: Set by the Build tab's draw and read by the header's refresh.</para>
    /// <para>Expected outcome: The model's subtitle, or empty before the first draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string _buildSubtitle = string.Empty;

    /// <summary>The Forces tab's subtitle, kept while another tab shows.</summary>
    /// <remarks>
    /// <para>Purpose: The header shows the unit count whenever the Forces tab is opened, without waiting for a new draw.</para>
    /// <para>When to use: Set by the Forces tab's draw and read by the header's refresh.</para>
    /// <para>Expected outcome: The model's subtitle, or empty before the first draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string _forcesSubtitle = string.Empty;

    /// <summary>The count of unread reports on the Reports tab, hidden at zero.</summary>
    private readonly Label _reportCount = new() { Name = "ReportsCount", Visible = false };

    /// <summary>The Orders tab's subtitle with the queued count and the turn, kept while another tab shows.</summary>
    private string _ordersSubtitle = string.Empty;

    /// <summary>Whether the Reports tab showed at the last refresh, so opening and leaving it are raised once.</summary>
    private bool _reportsOpen;

    /// <summary>The Build tab's content, which lists every build queue of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The match's build host listens to its events and fills it through <see cref="ShowBuild"/>.</para>
    /// <para>When to use: Read once after the frame is built.</para>
    /// <para>Expected outcome: The one tab control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BuildTab Build { get; } = new() { Name = "BuildTab", Visible = false };

    /// <summary>The Forces tab's content, which lists every unit of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The match's forces host listens to its events and fills it through <see cref="ShowForces"/>.</para>
    /// <para>When to use: Read once after the frame is built.</para>
    /// <para>Expected outcome: The one tab control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ForcesTab Forces { get; } = new() { Name = "ForcesTab", Visible = false };

    /// <summary>The status line above Ready, with the dot, the commanders' state, the model and the cost.</summary>
    public ConsoleStatusLine StatusLine { get; } = new() { Name = "StatusLine" };

    /// <summary>Raised when the player presses Start or Stop on the Commanders tab.</summary>
    /// <remarks>
    /// <para>Purpose: The console does not know the host.</para>
    /// <para>When to use: Subscribed once, by the match's commanders.</para>
    /// <para>Expected outcome: Raised for each press of an enabled button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? PlanningTogglePressed;

    /// <summary>Raised when the player presses a commander's button on the Commanders tab.</summary>
    /// <remarks>
    /// <para>Purpose: The console does not know the popover.</para>
    /// <para>When to use: Subscribed once, by the match's commanders.</para>
    /// <para>Expected outcome: Raised with the seat and the button to anchor the popover to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<AgentWars.Core.Seats.SeatId, Control>? CommanderButtonPressed;

    /// <summary>Raised with a group's id when a cell of the tool groups is pressed.</summary>
    public event Action<string>? ToolToggled;

    /// <summary>The checkbox that starts each turn by itself, shown only while observing.</summary>
    /// <remarks>
    /// <para>Purpose: With it ticked, the next turn starts once every commander is ready and playback is over.</para>
    /// <para>When to use: Read each frame while observing.</para>
    /// <para>Expected outcome: Unticked at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CheckBox AutoAdvance { get; } = new()
    {
        Text = "Start the next turn when every commander is ready",
        Name = "AutoAdvance",
        FocusMode = FocusModeEnum.None,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        Visible = false,
    };

    /// <summary>Whether the automatic next turn must wait.</summary>
    /// <remarks>
    /// <para>Purpose: While planning is off and a side has a model, the turns would run through on standing orders alone, so the tick holds.</para>
    /// <para>When to use: Set each frame while observing.</para>
    /// <para>Expected outcome: False at first. While it is true the ticked box presses nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AutoAdvanceHeld { get; set; }

    /// <summary>Raised when the Reports tab is shown.</summary>
    public event Action? ReportsOpened;

    /// <summary>Raised when the Reports tab stops being shown.</summary>
    public event Action? ReportsLeft;

    /// <summary>Raised when the player picks whose messages to show.</summary>
    public event Action<AgentWars.Core.Seats.SeatId?>? ReportFilterChosen;

    /// <summary>The Ready button.</summary>
    /// <remarks>
    /// <para>Purpose: The game client listens to its presses. It sits in the footer, and at the rail's foot while folded.</para>
    /// <para>When to use: After the frame is built.</para>
    /// <para>Expected outcome: The one button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReadyButton ReadyControl { get; } = new() { Name = "Ready" };

    /// <summary>Docks the console and builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Anchors to the right edge below the top bar and stops mouse input, so a click on it never reaches the map.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A folded rail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        OffsetTop = TopBar.BarHeight;
        GrowHorizontal = GrowDirection.Begin;
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeConstantOverride("separation", 0);
        _title.AddThemeFontSizeOverride("font_size", 15);
        _subtitle.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _subtitle.AddThemeFontSizeOverride("font_size", 12);
        _subtitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _subtitle.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var header = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 48f), Alignment = BoxContainer.AlignmentMode.Begin };
        header.AddThemeConstantOverride("separation", 10);
        header.AddChild(_title);
        header.AddChild(_subtitle);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _orders.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(_orders);
        _commandersTab.TogglePressed += () => PlanningTogglePressed?.Invoke();
        _commandersTab.SummaryPressed += (seat, anchor) => CommanderButtonPressed?.Invoke(seat, anchor);
        _commandersTab.ToolToggled += id => ToolToggled?.Invoke(id);
        _footer.AddThemeConstantOverride("separation", 6);
        _footer.AddChild(StatusLine);
        _footer.AddChild(AutoAdvance);
        _footer.AddChild(ReadyControl);
        var footerBox = new PanelContainer();
        footerBox.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 10f, ContentMarginBottom = 10f, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthTop = 1 });
        footerBox.AddChild(_footer);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 0);
        var headerMargin = new PanelContainer();
        headerMargin.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, ContentMarginLeft = 16f, ContentMarginRight = 16f, BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthBottom = 1 });
        headerMargin.AddChild(header);
        content.AddChild(headerMargin);
        var body = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("margin_left", 16);
        body.AddThemeConstantOverride("margin_right", 16);
        body.AddThemeConstantOverride("margin_top", 16);
        var bodyColumn = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        bodyColumn.AddChild(scroll);
        _reportsScroll.AddChild(_reports);
        _reports.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _reports.FilterChosen += seat => ReportFilterChosen?.Invoke(seat);
        bodyColumn.AddChild(_reportsScroll);
        _commandersScroll.AddChild(_commandersTab);
        _commandersTab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bodyColumn.AddChild(_commandersScroll);
        bodyColumn.AddChild(Build);
        bodyColumn.AddChild(Forces);
        body.AddChild(bodyColumn);
        content.AddChild(body);
        content.AddChild(footerBox);
        var flat = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthLeft = 1 };
        _panel.AddThemeStyleboxOverride("panel", flat);
        _panel.AddChild(content);
        AddChild(_panel);
        var rail = new PanelContainer { CustomMinimumSize = new Vector2(RailWidth, 0f) };
        rail.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Rail), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), BorderWidthLeft = 1 });
        var railColumn = new VBoxContainer();
        railColumn.AddThemeConstantOverride("separation", 0);
        _rail.AddThemeConstantOverride("separation", 0);
        railColumn.AddChild(_rail);
        railColumn.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        _railFoot.AddThemeConstantOverride("margin_left", 6);
        _railFoot.AddThemeConstantOverride("margin_right", 6);
        _railFoot.AddThemeConstantOverride("margin_bottom", 8);
        railColumn.AddChild(_railFoot);
        rail.AddChild(railColumn);
        AddChild(rail);
        ReadyControl.SetTip(ControlTipKind.Ready);
        foreach (ConsoleTab tab in Enum.GetValues<ConsoleTab>())
        {
            var button = new Button
            {
                Text = tab.ToString(),
                Icon = ChromeIcons.ForTab(tab),
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                CustomMinimumSize = new Vector2(RailWidth, 58f),
                Name = tab.ToString(),
                FocusMode = FocusModeEnum.None,
            };
            button.AddThemeFontSizeOverride("font_size", 9);
            button.AddThemeConstantOverride("icon_max_width", 18);
            button.AddThemeConstantOverride("h_separation", 0);
            button.AddThemeStyleboxOverride("normal", RailBox(ChromeColors.Rail, false));
            button.AddThemeStyleboxOverride("hover", RailBox(ChromeColors.Raised, false));
            button.AddThemeStyleboxOverride("pressed", RailBox(ChromeColors.Panel, true));
            button.AddThemeStyleboxOverride("hover_pressed", RailBox(ChromeColors.Panel, true));
            button.AddThemeStyleboxOverride("disabled", RailBox(ChromeColors.Rail, false));
            button.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            button.AddThemeColorOverride("font_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
            foreach (string state in new[] { "icon_normal_color", "icon_focus_color" })
            {
                button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.MutedText));
            }

            foreach (string state in new[] { "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
            {
                button.AddThemeColorOverride(state, ChromeTheme.ToColor(ChromeColors.Text));
            }

            button.AddThemeColorOverride("icon_disabled_color", ChromeTheme.ToColor(ChromeColors.DisabledGray));
            button.Pressed += () =>
            {
                _state = _state.Click(tab);
                Refresh();
            };
            button.SetTip(tab switch
            {
                ConsoleTab.Orders => ControlTips.Text(ControlTipKind.OrdersTab),
                ConsoleTab.Reports => ControlTips.Text(ControlTipKind.ReportsTab),
                ConsoleTab.Command => ControlTips.Text(ControlTipKind.CommandersTab),
                ConsoleTab.Build => ControlTips.Text(ControlTipKind.BuildTab),
                ConsoleTab.Forces => ControlTips.Text(ControlTipKind.ForcesTab),
                _ => ControlTips.Unavailable(tab.ToString()),
            });
            _rail.AddChild(button);
            _rail.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = ChromeTheme.ToColor(ChromeColors.Divider), MouseFilter = MouseFilterEnum.Ignore });
            if (tab is ConsoleTab.Orders or ConsoleTab.Reports)
            {
                Label count = tab == ConsoleTab.Orders ? _count : _reportCount;
                count.CustomMinimumSize = new Vector2(16f, 16f);
                count.HorizontalAlignment = HorizontalAlignment.Center;
                count.AddThemeFontSizeOverride("font_size", 10);
                count.AddThemeStyleboxOverride("normal", RailBox(ChromeColors.Attack, false, 8));
                count.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
                count.OffsetLeft = -22f;
                count.OffsetRight = -6f;
                count.OffsetTop = 4f;
                count.OffsetBottom = 20f;
                count.MouseFilter = MouseFilterEnum.Ignore;
                button.AddChild(count);
            }
        }

        Refresh();
    }

    /// <summary>Makes the box of a rail tab.</summary>
    /// <remarks>
    /// <para>Purpose: A flat tab with an optional line along its outer edge for the chosen one.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: A stylebox.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fill">The fill.</param>
    /// <param name="edge">The width of the light line on the left.</param>
    /// <param name="radius">The corner radius.</param>
    private static StyleBoxFlat RailBox(RgbColor fill, bool selected, int radius = 0)
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(fill), BorderColor = ChromeTheme.ToColor(selected ? ChromeColors.Accent : ChromeColors.Divider), BorderWidthRight = selected ? 3 : 0, ContentMarginLeft = 0f, ContentMarginRight = 0f, ContentMarginTop = 6f, ContentMarginBottom = 4f };
        box.SetCornerRadiusAll(radius);
        return box;
    }

    /// <summary>The list of queued orders.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome fills it and listens to its presses.</para>
    /// <para>When to use: Read once after the frame is built.</para>
    /// <para>Expected outcome: The Orders tab's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrdersTab Orders => _orders;

    /// <summary>Shows what a view says.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the texts of the Orders tab and which tabs are enabled.</para>
    /// <para>When to use: When a view or a seat's status arrives.</para>
    /// <para>Expected outcome: The panel shows the queued count and the commanders' status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observing">Whether this client observes.</param>
    /// <param name="queued">How many orders are queued.</param>
    /// <param name="turn">The turn number.</param>
    /// <param name="ready">How many commanders are ready.</param>
    /// <param name="active">How many commanders are active.</param>
    /// <param name="beat">The beat of the battle on screen, or null on the world map.</param>
    public void Show(bool observing, int queued, int turn, int ready, int active, int? beat = null)
    {
        _observing = observing;
        _ordersSubtitle = ConsoleState.OrdersSubtitle(queued, turn, beat);
        _state = _state.Observing(observing);
        _readySeats = ready;
        _activeSeats = active;
        StatusLine.Show(_commandersModel, ready, active);
        _count.Text = queued.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _count.Visible = queued > 0;
        AutoAdvance.Visible = observing;
        Refresh();
    }

    /// <summary>Draws the reports and the count on the rail.</summary>
    /// <remarks>
    /// <para>Purpose: The tab lists the log, and the rail shows how many reports came while the tab was closed, hiding the number at zero.</para>
    /// <para>When to use: When a report is filed, the filter changes, or the tab is opened or left.</para>
    /// <para>Expected outcome: The tab and the count follow the log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The log.</param>
    /// <param name="sides">Every side with its name.</param>
    /// <param name="atlas">The flag atlas.</param>
    public void ShowReports(ReportLog log, System.Collections.Immutable.ImmutableArray<(AgentWars.Core.Seats.SeatId Id, string Name)> sides, FlagAtlas atlas)
    {
        _reports.Show(log, sides, atlas);
        _reportCount.Text = log.Unread.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _reportCount.Visible = log.Unread > 0;
    }

    /// <summary>Shows what the commanders are doing.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the Commanders tab and the footer's status line from the model.</para>
    /// <para>When to use: After each view and report, and about four times a second for the clock.</para>
    /// <para>Expected outcome: The tab, the line and the header's subtitle follow the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">What the commanders are doing.</param>
    /// <param name="now">The time now.</param>
    public void ShowCommanders(CommandersModel model, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(model);
        _commandersModel = model;
        _commandersTab.Show(model, now);
        StatusLine.Show(model, _readySeats, _activeSeats);
        if (_state.Selected == ConsoleTab.Command && !_state.IsFolded)
        {
            _subtitle.Text = model.Subtitle;
        }
    }

    /// <summary>Draws the Build tab.</summary>
    /// <remarks>
    /// <para>Purpose: The tab lists the seat's build hexes, and the header's subtitle counts them.</para>
    /// <para>When to use: After each view, press and change of the playback.</para>
    /// <para>Expected outcome: The tab and the subtitle follow the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="state">The tab's choices.</param>
    /// <param name="playing">Whether a turn plays back.</param>
    public void ShowBuild(Presentation.Build.BuildTabModel model, Presentation.Build.BuildTabState state, bool playing)
    {
        _buildSubtitle = model.Subtitle;
        Build.Show(model, state, playing);
        Refresh();
    }

    /// <summary>Draws the Forces tab.</summary>
    /// <remarks>
    /// <para>Purpose: The tab lists the seat's units, and the header's subtitle counts them.</para>
    /// <para>When to use: After each view, change of the drafts or selection, and press in the tab.</para>
    /// <para>Expected outcome: The tab and the subtitle follow the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="state">The tab's choices.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="selection">The units selected on the map.</param>
    public void ShowForces(Presentation.Forces.ForcesTabModel model, Presentation.Forces.ForcesTabState state, FlagAtlas atlas, Presentation.Selection.UnitSelection selection)
    {
        _forcesSubtitle = model.Subtitle;
        Forces.Show(model, state, atlas, selection);
        Refresh();
    }

    /// <summary>Shows or hides the controls of the Commanders tab.</summary>
    /// <remarks>
    /// <para>Purpose: A match whose commanders another computer hosts shows read-only cards, with no planning switch, tool groups or log.</para>
    /// <para>When to use: Once, when the match's interface is built.</para>
    /// <para>Expected outcome: The tab shows the cards alone when <paramref name="available"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="available">Whether this computer hosts the commanders.</param>
    public void SetCommanderControls(bool available) => _commandersTab.ReadOnly = !available;

    /// <summary>Draws the tool groups of the Commanders tab.</summary>
    /// <remarks>
    /// <para>Purpose: The cells show the counts and which groups are on.</para>
    /// <para>When to use: After a press and after a report.</para>
    /// <para>Expected outcome: The tab follows the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The tool groups.</param>
    public void ShowTools(ToolGroupsModel model) => _commandersTab.ShowTools(model);

    /// <summary>Draws the activity log of the Commanders tab.</summary>
    /// <remarks>
    /// <para>Purpose: The log follows the match.</para>
    /// <para>When to use: When a line is added or the sides change.</para>
    /// <para>Expected outcome: The log shows the lines that its filter allows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The log.</param>
    /// <param name="sides">The AI sides.</param>
    public void ShowActivity(ActivityLog log, System.Collections.Immutable.ImmutableArray<(AgentWars.Core.Seats.SeatId Id, string Name)> sides) => _commandersTab.ShowActivity(log, sides);

    /// <summary>Folds the console and keeps its tab.</summary>
    /// <remarks>
    /// <para>Purpose: Pressing Start folds the console, as in the reference, and the tab stays Commanders so the next click on Command opens it again.</para>
    /// <para>When to use: When the player presses Start.</para>
    /// <para>Expected outcome: Only the rail and the smaller Ready show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void FoldKeepingTab()
    {
        _state = _state.Folded();
        Refresh();
    }

    /// <summary>Applies the state to the controls.</summary>
    /// <remarks>
    /// <para>Purpose: Shows or hides the panel and enables or disables the tabs.</para>
    /// <para>When to use: After a click or a view.</para>
    /// <para>Expected outcome: The controls match the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Refresh()
    {
        _panel.Visible = !_state.IsFolded;
        bool reports = !_state.IsFolded && _state.Selected == ConsoleTab.Reports;
        bool commanders = !_state.IsFolded && _state.Selected == ConsoleTab.Command;
        bool build = !_state.IsFolded && _state.Selected == ConsoleTab.Build;
        bool forces = !_state.IsFolded && _state.Selected == ConsoleTab.Forces;
        _title.Text = reports ? "Reports" : commanders ? "Command" : build ? "Build" : forces ? "Forces" : "Orders";
        _subtitle.Text = reports ? "this match" : commanders ? _commandersModel.Subtitle : build ? _buildSubtitle : forces ? _forcesSubtitle : _ordersSubtitle;
        _orders.GetParent<Control>().Visible = !reports && !commanders && !build && !forces && !_observing;
        Build.Visible = build;
        Forces.Visible = forces;
        _reportsScroll.Visible = reports;
        _commandersScroll.Visible = commanders;
        if (reports != _reportsOpen)
        {
            _reportsOpen = reports;
            (reports ? ReportsOpened : ReportsLeft)?.Invoke();
        }

        ReadyControl.SetFolded(_state.IsFolded);
        Node? holder = ReadyControl.GetParent();
        Node target = _state.IsFolded ? _railFoot : _footer;
        if (holder != target)
        {
            holder?.RemoveChild(ReadyControl);
            target.AddChild(ReadyControl);
        }

        foreach (Node child in _rail.GetChildren())
        {
            if (child is Button button && Enum.TryParse(button.Name.ToString(), out ConsoleTab tab))
            {
                button.Disabled = !ConsoleState.IsEnabled(tab, _observing);
                button.ButtonPressed = !_state.IsFolded && _state.Selected == tab;
                button.ToggleMode = true;
                button.Modulate = button.Disabled ? new Color(1f, 1f, 1f, 0.6f) : Colors.White;
            }
        }
    }
}
