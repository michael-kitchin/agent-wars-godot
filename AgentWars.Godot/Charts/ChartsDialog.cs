using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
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
    /// <summary>The framed panel inset from the window edges, whose height sizes every plot.</summary>
    private readonly PanelContainer _panel = new() { Name = "Dialog" };

    /// <summary>The column of blocks inside the scroll area, emptied by <see cref="Clear"/>.</summary>
    private readonly VBoxContainer _body = new() { Name = "Body", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The vertical scroll area that holds the body below the header.</summary>
    private readonly ScrollContainer _scroll = new() { Name = "Scroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

    /// <summary>The one tooltip that every chart, strip and stack of the dialog shares.</summary>
    private readonly ChartTooltip _tooltip = new();

    /// <summary>Each line chart's block, title row and plot, resized together by <see cref="ResizeBlocks"/>.</summary>
    private readonly List<(PanelContainer Block, HBoxContainer TitleRow, Control Plot)> _blocks = [];

    /// <summary>Each strip with its title row, so a resize can give the strip its plot height.</summary>
    private readonly List<(StripView Strip, HBoxContainer TitleRow)> _strips = [];

    /// <summary>Each line chart with its definition, its unit type dropdown when it has one, and that dropdown's options.</summary>
    private readonly List<(LineChartDefinition Definition, LineChartView View, OptionButton? Select, ImmutableArray<ChartSelectorOption> Options)> _lines = [];

    /// <summary>The color key of the line charts, kept out of the tree while the dialog is closed and reused.</summary>
    private readonly ChartLegend _legend = new();

    /// <summary>The relationship stacks and the stance, agreement and posture strips, or null before the body is built.</summary>
    private ChartTimelines? _timelines;

    /// <summary>The snapshot shown now, which names the sides for every chart.</summary>
    private ChartsSnapshot _snapshot = new([], [], 1, []);

    /// <summary>Whether the body's blocks exist, so a refresh fills them and does not build them again.</summary>
    private bool _built;

    /// <summary>The header's Close button, which takes the focus when the dialog opens.</summary>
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

    /// <summary>The snapshot the dialog shows now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the timelines read the same snapshot as the line charts when a dropdown changes or a tooltip names a side.</para>
    /// <para>When to use: Read by <see cref="ChartTimelines"/> after the dialog has applied a snapshot.</para>
    /// <para>Expected outcome: The last snapshot applied, or an empty one before the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ChartsSnapshot Snapshot => _snapshot;

    /// <summary>Names a side for the charts.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the names the Presentation texts need.</para>
    /// <para>When to use: Read at each refresh.</para>
    /// <para>Expected outcome: The name from the seat list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side to name.</param>
    internal string NameOf(SeatId seat) => _snapshot.Seats.FirstOrDefault(candidate => candidate.Seat == seat)?.Name ?? "Side " + seat.Number;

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

    /// <summary>Takes every key while the dialog is open.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog is in front, so it sees a key before the new-game screen, the game menu or the map. Escape closes it, and so does C unless text is being typed, and a held key's repeats do not. C closes it with Shift held but not with Ctrl, Alt or Meta, while <see cref="AgentWars.Godot.Play.ChartsHost"/> opens it only with no modifier: the reference's key handler checks the two cases the same way. Every other key but Tab is taken, so no map key acts.</para>
    /// <para>When to use: Called by the engine for each input event.</para>
    /// <para>Expected outcome: Nothing behind the dialog sees a key while it is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (!Visible || @event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        bool typing = GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;
        bool closes = key.Keycode == Key.Escape || (key is { Keycode: Key.C, CtrlPressed: false, AltPressed: false, MetaPressed: false } && !typing);
        if (closes && !key.Echo)
        {
            Close();
        }

        if (key.Keycode != Key.Tab)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Frees the legend when the dialog goes.</summary>
    /// <remarks>
    /// <para>Purpose: A closed dialog keeps its legend out of the tree to reuse it, so the legend is not freed with the dialog.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The legend is freed when it has no parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        if (IsInstanceValid(_legend) && _legend.GetParent() is null)
        {
            _legend.QueueFree();
        }
    }

    /// <summary>Wraps a content control in a titled block and registers a strip for resizing.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the relationship, stance, agreement and posture blocks the same title row as the line charts: a semibold title followed by its dropdowns and captions.</para>
    /// <para>When to use: By <see cref="ChartTimelines"/> while it builds the body. The caller adds the returned block to the body.</para>
    /// <para>Expected outcome: A panel named after the title holding the title row over the content. A <see cref="StripView"/> content is added to the strips that <see cref="ResizeBlocks"/> sizes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The block's title, which also names the panel.</param>
    /// <param name="content">The control under the title row.</param>
    /// <param name="titleControls">Captions and dropdowns placed after the title, in order.</param>
    /// <returns>The block, not yet in the tree.</returns>
    internal PanelContainer Block(string title, Control content, params Control[] titleControls)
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

    /// <summary>Builds the header row with the dialog's title and its Close button.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the title and the way out above the scroll area, so they stay in view while the body scrolls.</para>
    /// <para>When to use: Once, from the constructor.</para>
    /// <para>Expected outcome: A row whose Close button closes the dialog and is kept in <c>_close</c> for focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The header row.</returns>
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

    /// <summary>Builds a padded button in the chrome's modal style.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the dialog's button the button face at rest and in focus, and the hover face when hovered or pressed.</para>
    /// <para>When to use: For a button in the dialog's header.</para>
    /// <para>Expected outcome: A button 30 pixels tall named after its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The button's text and name.</param>
    /// <returns>The button.</returns>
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

    /// <summary>Shows a snapshot in the body.</summary>
    /// <remarks>
    /// <para>Purpose: An empty or unreadable snapshot replaces the body with one message. Otherwise it builds the blocks once, then fills the timelines, the legend and every line chart, and sizes the plots.</para>
    /// <para>When to use: By <see cref="Open"/> and <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: The body shows the snapshot, keeping the dropdowns' choices and the charts' zoom across refreshes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The snapshot, or null when it could not be read.</param>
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

        _timelines?.Fill(snapshot);
        _legend.Fill(snapshot);
        foreach ((LineChartDefinition definition, LineChartView view, OptionButton? select, ImmutableArray<ChartSelectorOption> options) in _lines)
        {
            UnitTypeChoice(definition, select, options, view);
        }

        ResizeBlocks();
    }

    /// <summary>Gives a line chart the data for its chosen unit type.</summary>
    /// <remarks>
    /// <para>Purpose: A chart with a unit type dropdown shows the series of the chosen type. A chart without one shows all units.</para>
    /// <para>When to use: When a snapshot is applied and when the chart's dropdown changes.</para>
    /// <para>Expected outcome: The view holds the Presentation data for the current snapshot and choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="definition">The chart's definition.</param>
    /// <param name="select">The chart's unit type dropdown, or null when it has none.</param>
    /// <param name="options">The dropdown's options, empty when it has none.</param>
    /// <param name="view">The chart to fill.</param>
    private void UnitTypeChoice(LineChartDefinition definition, OptionButton? select, ImmutableArray<ChartSelectorOption> options, LineChartView view)
    {
        int at = select is null ? 0 : Math.Max(0, select.Selected);
        view.SetData(LineCharts.Data(_snapshot, definition.Kind, options.IsEmpty ? null : options[at].Type));
    }

    /// <summary>Builds the body's blocks in their fixed order.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the relationship and strip blocks, then the legend, then one block for each line chart with its title and, when it has options, its unit type dropdown.</para>
    /// <para>When to use: Once after the body was cleared, the first time a non-empty snapshot is applied.</para>
    /// <para>Expected outcome: Empty blocks registered for filling and resizing, and the dialog marked as built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Build()
    {
        Clear();
        _timelines = new ChartTimelines(this, _tooltip);
        _timelines.Build(_body);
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

    /// <summary>Sizes every strip and line chart plot to the dialog's height.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="ChartsLayout.PlotHeight"/> to each plot, less its own title row, so a block fits the panel.</para>
    /// <para>When to use: When the panel resizes and after each snapshot is applied.</para>
    /// <para>Expected outcome: Each strip's plot height and each line chart's minimum height follow the panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Empties the body and forgets every block.</summary>
    /// <remarks>
    /// <para>Purpose: Frees every block but the legend, which is only taken out of the tree to be reused, and drops the timelines so the next snapshot builds afresh.</para>
    /// <para>When to use: On close, before an empty-snapshot message, and before a build.</para>
    /// <para>Expected outcome: An empty body and a dialog marked as not built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
        _timelines = null;
        _built = false;
    }
}
