using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The charts dialog.</summary>
/// <remarks>
/// <para>Purpose: Shows the match's statistics as a scrolling column of blocks over the map: the line charts, each with its own title row, and the legend. Every number, rule and word comes from Presentation. This class lays controls out and forwards the snapshot.</para>
/// <para>When to use: One for each match or recording, opened by the C key and the game menu.</para>
/// <para>Expected outcome: A full-window modal that closes with its close button, a click outside it, or Escape, which the host takes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChartsDialog : Control
{
    private readonly PanelContainer _panel = new() { Name = "Dialog" };

    private readonly VBoxContainer _body = new() { Name = "Body", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    private readonly ScrollContainer _scroll = new() { Name = "Scroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

    private readonly ChartTooltip _tooltip = new();

    private readonly List<(PanelContainer Block, HBoxContainer TitleRow, Control Plot)> _blocks = [];

    private readonly List<(StripView Strip, HBoxContainer TitleRow)> _strips = [];

    private readonly List<(LineChartDefinition Definition, LineChartView View, OptionButton? Select, ImmutableArray<ChartSelectorOption> Options)> _lines = [];

    private readonly ChartLegend _legend = new();

    private VBoxContainer? _stacks;

    private StanceStripView? _stance;

    private AgreementStripView? _agreements;

    private PostureStripView? _postures;

    private OptionButton? _subjectSelect;

    private OptionButton? _kindSelect;

    private OptionButton? _withSelect;

    private ImmutableArray<SeatId> _subjects = [];

    private ImmutableArray<SeatId> _withSeats = [];

    private ChartsSnapshot _snapshot = new([], [], 1, []);

    private bool _built;

    private Button? _close;

    /// <summary>Raised when the dialog closes itself.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host drop its refresh work.</para>
    /// <para>When to use: Subscribed once by the host.</para>
    /// <para>Expected outcome: Raised after the dialog is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Closed;

    /// <summary>Whether the dialog is showing.</summary>
    /// <remarks>
    /// <para>Purpose: The Escape order and the C key read it.</para>
    /// <para>When to use: When a key arrives.</para>
    /// <para>Expected outcome: True while the dialog is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => Visible;

    /// <summary>The seat that looks at the charts, or null for an observer.</summary>
    /// <remarks>
    /// <para>Purpose: Headings read "How they see you" for the viewer's own side.</para>
    /// <para>When to use: Set by the host before it opens or refreshes the dialog.</para>
    /// <para>Expected outcome: Null gives every stack a side's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Viewer { get; set; }

    /// <summary>Names a side for the charts.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the names the Presentation texts need.</para>
    /// <para>When to use: Read at each refresh.</para>
    /// <para>Expected outcome: The name from the seat list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string NameOf(SeatId seat) => _snapshot.Seats.FirstOrDefault(candidate => candidate.Seat == seat)?.Name ?? "Side " + seat.Number;

    /// <summary>Builds the hidden dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the backdrop, the panel, the header and the scroll area.</para>
    /// <para>When to use: Once for each match.</para>
    /// <para>Expected outcome: Hidden, covering the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartsDialog()
    {
        Name = "ChartsDialog";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var backdrop = new ColorRect { Color = new Color(0f, 0f, 0f, 0.55f), MouseFilter = MouseFilterEnum.Stop };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        backdrop.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                Close();
            }
        };
        AddChild(backdrop);
        _panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _panel.OffsetLeft = 48f;
        _panel.OffsetRight = -48f;
        _panel.OffsetTop = 32f;
        _panel.OffsetBottom = -32f;
        var style = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 20, ContentMarginRight = 20, ContentMarginTop = 14, ContentMarginBottom = 14 };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(4);
        _panel.AddThemeStyleboxOverride("panel", style);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        column.AddChild(Header());
        _body.AddThemeConstantOverride("separation", 14);
        _scroll.AddChild(_body);
        column.AddChild(_scroll);
        _panel.AddChild(column);
        AddChild(_panel);
        AddChild(_tooltip);
        _panel.Resized += ResizeBlocks;
    }

    /// <summary>Opens the dialog on a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the body from the snapshot, or says that nothing is recorded.</para>
    /// <para>When to use: When C or the menu asks for the charts.</para>
    /// <para>Expected outcome: Visible and in front.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot to show, or null when it could not be read.</param>
    public void Open(ChartsSnapshot? snapshot)
    {
        Visible = true;
        MoveToFront();
        Apply(snapshot);
        _close?.GrabFocus();
    }

    /// <summary>Redraws the open dialog from a newer snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the scroll position and the zoom while the numbers change.</para>
    /// <para>When to use: When statistics, stances or agreements arrive while the dialog is open.</para>
    /// <para>Expected outcome: The charts show the new turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The new snapshot, or null when it could not be read.</param>
    public void Refresh(ChartsSnapshot? snapshot)
    {
        if (Visible)
        {
            Apply(snapshot);
        }
    }

    /// <summary>Closes the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Hides it and empties its body so nothing is kept.</para>
    /// <para>When to use: Close button, backdrop, Escape, or the host.</para>
    /// <para>Expected outcome: Hidden. Raises <see cref="Closed"/> when it was open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        _tooltip.Hide();
        Clear();
        Closed?.Invoke();
    }

    private HBoxContainer Header()
    {
        var header = new HBoxContainer { Name = "Header" };
        var title = new Label { Text = ChartsText.Title, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 20);
        title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        header.AddChild(title);
        _close = ModalButton("Close");
        _close.Pressed += Close;
        header.AddChild(_close);
        return header;
    }

    private static Button ModalButton(string text)
    {
        var button = new Button { Text = text, Name = text, CustomMinimumSize = new Vector2(0f, 30f) };
        foreach (string state in new[] { "normal", "focus" })
        {
            button.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(ChromeColors.ButtonFace, 14, 6));
        }

        foreach (string state in new[] { "hover", "pressed" })
        {
            button.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(ChromeColors.ButtonHover, 14, 6));
        }

        return button;
    }

    private void Apply(ChartsSnapshot? shown)
    {
        ChartsSnapshot snapshot = shown ?? new ChartsSnapshot([], [], 1, []);
        _snapshot = snapshot;
        if (snapshot.IsEmpty)
        {
            Clear();
            var message = new Label { Text = shown is null ? ChartsText.LoadFailed : ChartsText.NoTurns, Name = "Empty" };
            _body.AddChild(message);
            return;
        }

        if (!_built)
        {
            Build();
        }

        FillTimelines(snapshot);
        _legend.Fill(snapshot);
        foreach ((LineChartDefinition definition, LineChartView view, OptionButton? select, ImmutableArray<ChartSelectorOption> options) in _lines)
        {
            UnitTypeChoice(definition, select, options, view);
        }

        ResizeBlocks();
    }

    private void UnitTypeChoice(LineChartDefinition definition, OptionButton? select, ImmutableArray<ChartSelectorOption> options, LineChartView view)
    {
        int at = select is null ? 0 : Math.Max(0, select.Selected);
        view.SetData(LineCharts.Data(_snapshot, definition.Kind, options.IsEmpty ? null : options[at].Type));
    }

    private void Build()
    {
        Clear();
        BuildTimelines();
        _body.AddChild(_legend);
        foreach (LineChartDefinition definition in LineCharts.Definitions)
        {
            var titleRow = new HBoxContainer();
            titleRow.AddThemeConstantOverride("separation", 10);
            var title = new Label { Text = definition.Title };
            title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            title.AddThemeFontSizeOverride("font_size", 15);
            titleRow.AddChild(title);
            OptionButton? select = null;
            if (!definition.Options.IsEmpty)
            {
                var pick = new OptionPick<ChartSelectorOption>(definition.Options, definition.Options[0], option => option.Label, _ => { });
                select = pick.Button;
                select.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
                select.CustomMinimumSize = new Vector2(150f, 26f);
                select.SetTip(ChartsText.UnitTypeTip(definition.Title));
                titleRow.AddChild(select);
            }

            var view = new LineChartView { Name = definition.Kind.ToString(), NameOf = NameOf, Decimals = definition.Decimals, Tooltip = _tooltip, Host = this, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            LineChartDefinition captured = definition;
            if (select is not null)
            {
                select.ItemSelected += _ => UnitTypeChoice(captured, select, captured.Options, view);
            }

            var block = new PanelContainer { Name = definition.Kind + "Block" };
            var column = new VBoxContainer();
            column.AddChild(titleRow);
            column.AddChild(view);
            block.AddChild(column);
            _body.AddChild(block);
            _blocks.Add((block, titleRow, view));
            _lines.Add((definition, view, select, definition.Options));
        }

        _built = true;
    }

    private PanelContainer Block(string title, Control content, params Control[] titleControls)
    {
        var titleRow = new HBoxContainer();
        titleRow.AddThemeConstantOverride("separation", 10);
        var label = new Label { Text = title };
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeFontSizeOverride("font_size", 15);
        titleRow.AddChild(label);
        foreach (Control control in titleControls)
        {
            titleRow.AddChild(control);
        }

        var block = new PanelContainer { Name = title + "Block" };
        var column = new VBoxContainer();
        column.AddChild(titleRow);
        column.AddChild(content);
        block.AddChild(column);
        if (content is StripView strip)
        {
            _strips.Add((strip, titleRow));
        }

        return block;
    }

    private static OptionButton Dropdown(string caption, string tip, Action<int> chosen)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ShrinkBegin, FocusMode = FocusModeEnum.None, FitToLongestItem = false, ClipText = true, Name = caption, CustomMinimumSize = new Vector2(150f, 26f) };
        pick.SetTip(tip);
        pick.ItemSelected += index => chosen((int)index);
        return pick;
    }

    private static Label Caption(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 13);
        return label;
    }

    private void BuildTimelines()
    {
        _stacks = new VBoxContainer { Name = "Stacks" };
        _stacks.AddThemeConstantOverride("separation", 16);
        _body.AddChild(Block(ChartsText.RelationshipsBlock, _stacks));
        _subjectSelect = Dropdown("Subject", ChartsText.SubjectTip, _ => RefreshStance());
        _stance = new StanceStripView { Name = "StanceStrip", NameOf = NameOf, Tooltip = _tooltip, Host = this, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _body.AddChild(Block(ChartsText.StanceBlock, _stance, Caption(ChartsText.HowTheySee), _subjectSelect));
        _kindSelect = Dropdown("Kind", ChartsText.KindTip, _ => RefreshAgreements());
        _kindSelect.AddItem("All");
        foreach (AgentWars.Core.Diplomacy.AgreementKind kind in AgentWars.Core.Diplomacy.AgreementNames.Kinds)
        {
            _kindSelect.AddItem(AgentWars.Core.Diplomacy.AgreementNames.Label(kind));
        }

        _withSelect = Dropdown("With", ChartsText.WithTip, _ => RefreshAgreements());
        _agreements = new AgreementStripView { Name = "AgreementStrip", NameOf = NameOf, Tooltip = _tooltip, Host = this, SizeFlagsHorizontal = SizeFlags.ExpandFill, DisplayText = DisplayText };
        PanelContainer agreementBlock = Block(ChartsText.AgreementsBlock, _agreements, Caption("Kind"), _kindSelect, Caption("With"), _withSelect);
        _body.AddChild(agreementBlock);
        _body.AddChild(KeyLine(ChartsText.AgreementLegend));
        _postures = new PostureStripView { Name = "PostureStrip", NameOf = NameOf, Tooltip = _tooltip, Host = this, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _body.AddChild(Block(ChartsText.PostureBlock, _postures));
        _body.AddChild(PostureKey());
    }

    private static Label KeyLine(string text, bool wrap = true)
    {
        var label = new Label { Text = text, AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    private static HFlowContainer PostureKey()
    {
        var key = new HFlowContainer();
        key.AddThemeConstantOverride("h_separation", 6);
        foreach (AgentWars.Core.Campaigns.Posture posture in Enum.GetValues<AgentWars.Core.Campaigns.Posture>())
        {
            key.AddChild(new ColorRect { Color = ChromeTheme.ToColor(ChartColors.PostureColor(posture)), CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            key.AddChild(KeyLine(AgentWars.Core.Campaigns.Postures.Name(posture), false));
        }

        key.AddChild(KeyLine(ChartsText.PostureLegend, false));
        return key;
    }

    private string DisplayText(string text) =>
        SideCodeText.Replace(text, SideCodeText.Names([.. _snapshot.Seats.Select(seat => (seat.Code.Kind, seat.Name))]));

    private void FillTimelines(ChartsSnapshot snapshot)
    {
        if (_stacks is null || _subjectSelect is null || _withSelect is null)
        {
            return;
        }

        foreach (Node child in _stacks.GetChildren())
        {
            _stacks.RemoveChild(child);
            child.QueueFree();
        }

        _subjects = RelationshipRules.Subjects(snapshot);
        if (_subjects.IsEmpty)
        {
            _stacks.AddChild(KeyLine(ChartsText.NoReporterOnAnySide));
        }

        var grid = new HFlowContainer();
        grid.AddThemeConstantOverride("h_separation", 28);
        grid.AddThemeConstantOverride("v_separation", 16);
        foreach (SeatId subject in _subjects)
        {
            var stack = new RelationshipStackView { Tooltip = _tooltip, Host = this };
            stack.Fill(snapshot, snapshot.Seats.First(seat => seat.Seat == subject), Viewer == subject);
            grid.AddChild(stack);
        }

        _stacks.AddChild(grid);
        int subjectAt = Math.Max(0, _subjectSelect.Selected);
        string? subjectKept = subjectAt < _subjectSelect.ItemCount && _subjectSelect.Selected >= 0 ? _subjectSelect.GetItemText(subjectAt) : null;
        _subjectSelect.Clear();
        foreach (SeatId subject in _subjects)
        {
            _subjectSelect.AddItem(NameOf(subject));
        }

        if (_subjectSelect.ItemCount > 0)
        {
            _subjectSelect.Selected = Math.Max(0, Enumerable.Range(0, _subjects.Length).FirstOrDefault(index => NameOf(_subjects[index]) == subjectKept));
        }
        int withAt = _withSelect.Selected;
        SeatId? withKept = withAt > 0 && withAt - 1 < _withSeats.Length ? _withSeats[withAt - 1] : null;
        _withSeats = [.. snapshot.Seats.OrderBy(seat => seat.Seat.Number).Select(seat => seat.Seat)];
        _withSelect.Clear();
        _withSelect.AddItem("All sides");
        foreach (SeatId seat in _withSeats)
        {
            _withSelect.AddItem(NameOf(seat));
        }

        _withSelect.Selected = withKept is { } kept && _withSeats.IndexOf(kept) >= 0 ? _withSeats.IndexOf(kept) + 1 : 0;
        RefreshStance();
        RefreshAgreements();
        _postures?.SetSnapshot(snapshot);
    }

    private void RefreshStance()
    {
        if (_stance is null || _subjectSelect is null || _subjects.IsEmpty || _subjectSelect.Selected < 0)
        {
            _stance?.SetStrip(new StanceStrip([], []));
            return;
        }

        _stance.SetStrip(RelationshipRules.Strip(_snapshot, _subjects[_subjectSelect.Selected]));
    }

    private void RefreshAgreements()
    {
        if (_agreements is null || _kindSelect is null || _withSelect is null)
        {
            return;
        }

        AgentWars.Core.Diplomacy.AgreementKind? kind = _kindSelect.Selected > 0 ? AgentWars.Core.Diplomacy.AgreementNames.Kinds[_kindSelect.Selected - 1] : null;
        SeatId? with = _withSelect.Selected > 0 && _withSelect.Selected - 1 < _withSeats.Length ? _withSeats[_withSelect.Selected - 1] : null;
        _agreements.SetStrip(AgreementStripRules.Build(_snapshot, new AgreementStripFilter(kind, with), DisplayText));
    }

    private void ResizeBlocks()
    {
        float dialogHeight = _panel.Size.Y;
        foreach ((StripView strip, HBoxContainer row) in _strips)
        {
            strip.PlotHeight = ChartsLayout.PlotHeight((int)dialogHeight, (int)row.GetCombinedMinimumSize().Y);
        }

        foreach ((PanelContainer _, HBoxContainer titleRow, Control plot) in _blocks)
        {
            plot.CustomMinimumSize = new Vector2(0f, ChartsLayout.PlotHeight((int)dialogHeight, (int)titleRow.GetCombinedMinimumSize().Y));
        }
    }

    private void Clear()
    {
        foreach (Node child in _body.GetChildren())
        {
            _body.RemoveChild(child);
            if (child != _legend)
            {
                child.QueueFree();
            }
        }

        _blocks.Clear();
        _strips.Clear();
        _lines.Clear();
        _stacks = null;
        _stance = null;
        _agreements = null;
        _postures = null;
        _subjectSelect = null;
        _kindSelect = null;
        _withSelect = null;
        _built = false;
    }
}
