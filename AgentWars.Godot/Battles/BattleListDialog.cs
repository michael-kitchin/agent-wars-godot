using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The Tactical Battles list: choose one battle to fight, or ignore them all.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's melee intercept dialog. One row for each offered hex with a radio, the hex, the player's units and the enemy, then the hexes that resolve on the world map. Fight is disabled until a row is picked. Ignore, Escape and a click on the dimmed area all ignore the list, and Escape then does nothing else. It answers once.</para>
/// <para>When to use: When a battle offer arrives for a player and the "Offer tactical battles" tick is on.</para>
/// <para>Expected outcome: <see cref="Answered"/> is raised once, with the chosen hex or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleListDialog : ModalDialog
{
    /// <summary>The space kept free above and below the panel, in pixels, as in the reference.</summary>
    private const float Inset = 12f;

    /// <summary>The least height of the rows in pixels, so that a small window still shows one.</summary>
    private const float LeastRows = 60f;

    /// <summary>The space left of the radios in pixels, so that the scrolled area does not cut the focus outline.</summary>
    private const int FocusRoom = 4;

    /// <summary>The padding inside a table cell, in pixels.</summary>
    private const float CellPad = 6f;

    /// <summary>The padding above and below a header cell, in pixels, as the reference's 4 px.</summary>
    private const float HeadPad = 4f;

    private readonly Label _title = PlainHeading();

    private readonly Label _intro = ChromeLabels.Muted(string.Empty, 12);

    private readonly GridContainer _table = new() { Columns = 4 };

    /// <summary>The cells of each column, to give them the width of the layout.</summary>
    private readonly List<Control>[] _columns = { new(), new(), new(), new() };

    /// <summary>The width of the visible map that the columns were last set for.</summary>
    private float _laidOutFor = -1f;

    private readonly VBoxContainer _world = new();

    private readonly VBoxContainer _rows = new();

    private readonly ScrollContainer _scroll = new() { Name = "BattleRows", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };

    private readonly Button _fight = DialogButton("Fight", "Fight");

    private readonly Button _ignore = DialogButton("Ignore", "Ignore");

    /// <summary>The line that says how long the offer stays open, shown only with the turn timer on.</summary>
    private readonly Label _clock = new() { Name = "OfferClock", Visible = false };

    private FlagAtlas? _flags;

    private HexCell? _picked;

    private bool _answered = true;

    /// <summary>Makes the dialog and its parts.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the title, the intro, the table, the world-map part and the two buttons.</para>
    /// <para>When to use: Once, with the end dialogs.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleListDialog()
    {
        Name = "BattleList";
        _table.AddThemeConstantOverride("h_separation", 0);
        _table.AddThemeConstantOverride("v_separation", 0);
        _intro.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_title);
        Body.AddChild(_clock);
        Body.AddChild(_intro);
        _rows.AddThemeConstantOverride("separation", ChromeMetrics.FrameGap);
        _rows.AddChild(TableBox());
        _rows.AddChild(_world);
        var room = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        room.AddThemeConstantOverride("margin_left", FocusRoom);
        room.AddChild(_rows);
        _scroll.AddChild(room);
        Body.AddChild(_scroll);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(_fight);
        row.AddChild(_ignore);
        Body.AddChild(row);
        _fight.Disabled = true;
        _fight.SetTip(BattleControlTips.Fight);
        _ignore.SetTip(BattleControlTips.Ignore);
        _fight.Pressed += () => Answer(_picked);
        _ignore.Pressed += () => Answer(null);
    }

    /// <summary>Raised once for each list, with the chosen hex to fight or null to ignore.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the player's answer to the host.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell?>? Answered;

    /// <summary>Shows the list.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the rows from the model and opens the dialog.</para>
    /// <para>When to use: When the list is offered.</para>
    /// <para>Expected outcome: The dialog is open with nothing picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="flags">The flag atlas for the tips' flag chips, or null.</param>
    public void Offer(BattleListModel model, FlagAtlas? flags = null)
    {
        _flags = flags;
        _picked = null;
        _answered = false;
        _title.Text = model.Title;
        _intro.Text = model.Intro;
        foreach (Node child in _table.GetChildren())
        {
            child.QueueFree();
        }

        foreach (Node child in _world.GetChildren())
        {
            child.QueueFree();
        }

        foreach (List<Control> column in _columns)
        {
            column.Clear();
        }

        string[] heads = { string.Empty, "Hex", "Yours", "Enemy" };
        for (int column = 0; column < heads.Length; column++)
        {
            Label head = ChromeLabels.Muted(heads[column], 12);
            head.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            AddCell(column, head, true);
        }

        // The theme draws no focus on check boxes, and the keyboard needs to see which row it is on.
        var focus = new StyleBoxFlat { DrawCenter = false, BorderColor = ChromeTheme.ToColor(ChromeColors.ButtonBorder) };
        focus.SetBorderWidthAll(1);
        focus.SetCornerRadiusAll(2);
        focus.SetExpandMarginAll(FocusRoom - 1f);
        var group = new ButtonGroup();
        CheckBox? first = null;
        foreach (BattleListRow row in model.Rows)
        {
            var radio = new CheckBox { ButtonGroup = group, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            radio.AddThemeStyleboxOverride("focus", focus);
            radio.Toggled += on =>
            {
                if (on)
                {
                    _picked = row.Hex;
                    _fight.Disabled = false;
                }
            };
            // As the reference's table, a line parts each row from the one above it.
            bool lineAbove = first is not null;
            first ??= radio;
            AddCell(0, radio, false, lineAbove);
            AddCell(1, HexCell(row), false, lineAbove);
            AddCell(2, Wrapped(row.Yours), false, lineAbove);
            AddCell(3, EnemyCell(row), false, lineAbove);
        }

        if (model.WorldMapHeading is { } heading)
        {
            _world.AddChild(new Label { Text = heading });
            foreach (WorldMapLine line in model.WorldMap)
            {
                _world.AddChild(WorldRow(line));
            }
        }

        _fight.Disabled = true;
        _world.Visible = model.WorldMapHeading is not null;
        _laidOutFor = -1f;
        Open();
        ApplyLayout();
        FitRows();
        _scroll.ScrollVertical = 0;

        // The first row has the focus as in the reference, so that Enter or Space cannot ignore the list by accident.
        // Following it here would scroll the headings away, because the rows are not laid out yet.
        _scroll.FollowFocus = false;
        ((Control?)first ?? _ignore).GrabFocus();
        _scroll.FollowFocus = true;
    }

    /// <summary>Keeps the panel inside the window.</summary>
    /// <remarks>
    /// <para>Purpose: The window can change its size while the list is open, and the rows of an earlier list leave only at the end of a frame.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The rows have the right height while the list is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (Visible)
        {
            PlaceInArea();
            ApplyLayout();
            FitRows();
        }
    }

    /// <summary>Gives the panel and its columns the widths of the reference's list.</summary>
    /// <remarks>
    /// <para>Purpose: The panel is up to 655 px wide in the visible map, and the table's columns are 44 px, the rest, 20% and 20%.</para>
    /// <para>When to use: When the list opens and while it is open, which sets the widths only when the visible map's width changed.</para>
    /// <para>Expected outcome: Every cell of a column has the column's width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyLayout()
    {
        float area = AreaWidth();
        if (Mathf.IsEqualApprox(area, _laidOutFor))
        {
            return;
        }

        _laidOutFor = area;
        BattleListLayout layout = BattleListLayout.Of(area);
        Body.CustomMinimumSize = new Vector2((float)(layout.Panel - (2 * ChromeMetrics.FrameInset)), 0f);
        double[] widths = { layout.Radio, layout.Hex, layout.Yours, layout.Enemy };
        for (int column = 0; column < widths.Length; column++)
        {
            foreach (Control cell in _columns[column])
            {
                cell.CustomMinimumSize = new Vector2((float)widths[column], 0f);
            }
        }
    }

    /// <summary>Makes the raised, bordered box that holds the table.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's rows stand in a table with a 1 px border and a raised background.</para>
    /// <para>When to use: Once, by the constructor.</para>
    /// <para>Expected outcome: A box that holds the table with no padding of its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PanelContainer TableBox()
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Raised), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(2);
        box.SetContentMarginAll(0f);
        var frame = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        frame.AddThemeStyleboxOverride("panel", box);
        frame.AddChild(_table);
        return frame;
    }

    /// <summary>Adds a padded cell to a column of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Each cell has 6 px of padding, a header cell has 4 px above and below and a 1 px line under it, and a row after the first has a 1 px line above it. A row's content sits at the top of its cell and a header's at the bottom.</para>
    /// <para>When to use: For every cell of <see cref="Offer"/>.</para>
    /// <para>Expected outcome: The cell is in the grid and in its column's list, which sets its width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The column, from 0.</param>
    /// <param name="content">The cell's content.</param>
    /// <param name="head">Whether it is a header cell.</param>
    /// <param name="lineAbove">Whether a 1 px line parts the cell from the row above it.</param>
    private void AddCell(int column, Control content, bool head, bool lineAbove = false)
    {
        var cell = new PanelContainer();
        var box = new StyleBoxFlat { BgColor = Colors.Transparent };
        box.SetContentMarginAll(CellPad);
        if (head)
        {
            box.BorderColor = ChromeTheme.ToColor(ChromeColors.Border);
            box.BorderWidthBottom = 1;
            box.ContentMarginTop = HeadPad;
            box.ContentMarginBottom = HeadPad;
        }
        else if (lineAbove)
        {
            box.BorderColor = ChromeTheme.ToColor(ChromeColors.Border);
            box.BorderWidthTop = 1;
        }

        // As the reference's table, a header sits at the bottom of its cell and a row's cells at the top, so a tall hex tip leaves the other columns on its first line.
        content.SizeFlagsVertical = head ? SizeFlags.ShrinkEnd : SizeFlags.ShrinkBegin;
        cell.AddThemeStyleboxOverride("panel", box);
        cell.AddChild(content);
        _columns[column].Add(cell);
        _table.AddChild(cell);
    }

    /// <summary>Makes a label that wraps inside its column.</summary>
    /// <param name="text">The text.</param>
    private static Label Wrapped(string text) => new() { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>Gives the rows the height that the window leaves them.</summary>
    /// <remarks>
    /// <para>Purpose: As in the reference, the panel is as tall as its content up to the window's height, and only the rows scroll past that, so that Fight and Ignore can always be reached.</para>
    /// <para>When to use: When the list opens and in each frame while it is open.</para>
    /// <para>Expected outcome: The rows show in full when they fit, and scroll when they do not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FitRows()
    {
        float content = _rows.GetCombinedMinimumSize().Y;

        // The panel without its rows: the margins, the title, the intro and the buttons.
        float others = Body.GetParent<Control>().GetCombinedMinimumSize().Y - _scroll.GetCombinedMinimumSize().Y;
        float wanted = Math.Max(Math.Min(content, Size.Y - (2f * Inset) - others), LeastRows);
        if (!Mathf.IsEqualApprox(_scroll.CustomMinimumSize.Y, wanted))
        {
            _scroll.CustomMinimumSize = new Vector2(0f, wanted);
        }
    }

    /// <summary>Builds the Enemy cell: the owner's colored dot, the name and the unit summary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's list shows a dot in the owner's map color before the enemy's name.</para>
    /// <para>When to use: For each row of <see cref="Offer"/>.</para>
    /// <para>Expected outcome: A cell with the dot and name on one line and the summary under it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <summary>Builds a row's second column: the hex's tip as the map shows it, or the code when there is no tip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second column holds the hex tooltip of the strategic hex.</para>
    /// <para>When to use: For each row of the list.</para>
    /// <para>Expected outcome: A label that wraps inside the hex column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private Control HexCell(BattleListRow row)
    {
        if (row.Tip is not { } tip)
        {
            return Wrapped(row.Code);
        }

        var label = new RichTextLabel { BbcodeEnabled = false, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        label.AddThemeFontOverride("bold_font", ChromeTheme.Bold);
        TipTextWriter.Fill(label, tip, _flags);
        return label;
    }

    private static VBoxContainer EnemyCell(BattleListRow row)
    {
        var cell = new VBoxContainer();
        cell.AddChild(NamedSide(row.Enemy, row.EnemyOwner));
        cell.AddChild(Wrapped(row.EnemySummary));
        return cell;
    }

    /// <summary>Builds one line of the world-map part: the hex's code, and each side with its colored dot.</summary>
    /// <param name="line">The line.</param>
    private static HBoxContainer WorldRow(WorldMapLine line)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        row.AddChild(new Label { Text = line.Code + " " });
        foreach (WorldMapSide side in line.Sides)
        {
            if (side.Before.Length > 0)
            {
                row.AddChild(new Label { Text = side.Before });
            }

            row.AddChild(NamedSide(side.Name, side.Owner));
        }

        return row;
    }

    /// <summary>Builds a side's colored dot and its name. A side with no known owner gets the reference's fallback color.</summary>
    /// <param name="name">The name.</param>
    /// <param name="owner">The owner, or null.</param>
    private static HBoxContainer NamedSide(string name, AgentWars.Core.State.Owner? owner)
    {
        var dot = new Panel { CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var box = new StyleBoxFlat { BgColor = owner is { } known ? ChromeTheme.ToColor(SeatPalettes.Of(known).Map) : new Color("9D174D") };
        box.SetCornerRadiusAll(5);
        dot.AddThemeStyleboxOverride("panel", box);
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 6);
        line.AddChild(dot);
        line.AddChild(new Label { Text = name, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        return line;
    }

    /// <summary>Whether a list is open and waits for an answer.</summary>
    /// <remarks>
    /// <para>Purpose: A battle offer that arrives while one is open must wait or be answered.</para>
    /// <para>When to use: Read by the match.</para>
    /// <para>Expected outcome: True between <see cref="Offer"/> and the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Waiting => !_answered && Visible;

    /// <summary>Shows how long the offer stays open.</summary>
    /// <remarks>
    /// <para>Purpose: With the turn timer on, an unanswered offer counts as Ignore when its own clock ends.</para>
    /// <para>When to use: Each frame while the offer's clock runs.</para>
    /// <para>Expected outcome: The line shows the text, or hides when it is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence, or null for none.</param>
    public void ShowClock(string? text)
    {
        _clock.Visible = text is not null;
        _clock.Text = text ?? string.Empty;
    }

    /// <summary>Closes the list because the host counted the offer as Ignore.</summary>
    /// <remarks>
    /// <para>Purpose: The host answered for this player when the offer's clock ran out, so the dialog must not answer again.</para>
    /// <para>When to use: When the offer's clock ends while the list is open.</para>
    /// <para>Expected outcome: The list closes and sends nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void TimedOut()
    {
        if (Waiting)
        {
            _answered = true;
            _clock.Visible = false;
            Close();
        }
    }

    /// <summary>Takes Escape and a click on the dimmed area as Ignore.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two ways to ignore the list besides the button. Escape then does nothing else.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The list is answered with Ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (!Waiting)
        {
            return;
        }

        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Answer(null);
        }
    }

    /// <summary>Takes a click outside the panel as Ignore.</summary>
    /// <remarks>
    /// <para>Purpose: The dimmed area around the list is a click target in the reference. The panel stops its own clicks, so any click that reaches the dialog is outside it.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The list is answered with Ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The GUI event.</param>
    public override void _GuiInput(InputEvent @event)
    {
        if (Waiting && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Answer(null);
        }
    }

    private void Answer(HexCell? fight)
    {
        if (_answered)
        {
            return;
        }

        _answered = true;
        Close();
        Answered?.Invoke(fight);
    }
}
