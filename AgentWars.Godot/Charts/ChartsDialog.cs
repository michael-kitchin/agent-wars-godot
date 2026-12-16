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
    private readonly PanelContainer _panel = new() { Name = "Dialog" };

    private readonly VBoxContainer _body = new() { Name = "Body", SizeFlagsHorizontal = SizeFlags.ExpandFill };

    private readonly ScrollContainer _scroll = new() { Name = "Scroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };

    private readonly ChartTooltip _tooltip = new();

    private readonly List<(PanelContainer Block, HBoxContainer TitleRow, Control Plot)> _blocks = [];

    private readonly List<(LineChartDefinition Definition, LineChartView View, OptionButton? Select, ImmutableArray<ChartSelectorOption> Options)> _lines = [];

    private readonly ChartLegend _legend = new();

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
    /// <param name="snapshot">The snapshot to show.</param>
    public void Open(ChartsSnapshot snapshot)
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
    /// <param name="snapshot">The new snapshot.</param>
    public void Refresh(ChartsSnapshot snapshot)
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

    private void Apply(ChartsSnapshot snapshot)
    {
        _snapshot = snapshot;
        if (snapshot.IsEmpty)
        {
            Clear();
            var message = new Label { Text = ChartsText.NoTurns, Name = "Empty" };
            _body.AddChild(message);
            return;
        }

        if (!_built)
        {
            Build();
        }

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

    private void ResizeBlocks()
    {
        float dialogHeight = _panel.Size.Y;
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
        _lines.Clear();
        _built = false;
    }
}
