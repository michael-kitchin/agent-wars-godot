using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The common drawing of a strip: rows of sides against a row of turns.</summary>
/// <remarks>
/// <para>Purpose: Lays out the label column, one cell for each turn, the turn axis and the tooltip for the turn under the pointer. The size rules come from <see cref="ChartsLayout"/>. A subclass says what is in each cell.</para>
/// <para>When to use: As the base of the stance, agreement and posture strips.</para>
/// <para>Expected outcome: A control that redraws when its data changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal abstract partial class StripView : Control
{
    /// <summary>The column under the pointer, highlighted when drawn, or -1 when none.</summary>
    private int _hoverColumn = -1;

    /// <summary>The height the plot may use, behind <see cref="PlotHeight"/>.</summary>
    private int _plotHeight;

    /// <summary>The shared tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Where the hover text appears.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Null shows no tooltip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartTooltip? Tooltip { get; set; }

    /// <summary>The control whose coordinates the tooltip uses.</summary>
    /// <remarks>
    /// <para>Purpose: Places the tooltip.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Null shows no tooltip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Control? Host { get; set; }

    /// <summary>Names a side.</summary>
    /// <remarks>
    /// <para>Purpose: The row labels and the tooltips.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: A name for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<SeatId, string> NameOf { get; set; } = seat => "Side " + seat.Number;

    /// <summary>The height that the plot may use.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the rows. Set by the dialog from <see cref="ChartsLayout.PlotHeight"/>.</para>
    /// <para>When to use: At each resize.</para>
    /// <para>Expected outcome: The control is at least as tall as its rows need.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int PlotHeight
    {
        get => _plotHeight;
        set
        {
            if (value != _plotHeight)
            {
                _plotHeight = value;
                Relayout();
            }
        }
    }

    /// <summary>The number of rows.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the rows.</para>
    /// <para>When to use: By the layout.</para>
    /// <para>Expected outcome: Zero when there is nothing to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected abstract int RowCount { get; }

    /// <summary>The recorded turns, in order.</summary>
    /// <remarks>
    /// <para>Purpose: One column for each.</para>
    /// <para>When to use: By the layout.</para>
    /// <para>Expected outcome: The turn numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected abstract IReadOnlyList<int> Turns { get; }

    /// <summary>The side of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The label and its color.</para>
    /// <para>When to use: By the drawing.</para>
    /// <para>Expected outcome: A seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <returns>The seat.</returns>
    protected abstract SeatId SeatOf(int row);

    /// <summary>Paints one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Each strip's own look.</para>
    /// <para>When to use: By the drawing.</para>
    /// <para>Expected outcome: The cell is drawn inside the rectangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell's rectangle.</param>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    protected abstract void PaintCell(Rect2 cell, int row, int column);

    /// <summary>The tooltip of a column.</summary>
    /// <remarks>
    /// <para>Purpose: The heading and lines for the turn under the pointer.</para>
    /// <para>When to use: On hover.</para>
    /// <para>Expected outcome: Lines with no swatch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row under the pointer.</param>
    /// <param name="column">The column.</param>
    /// <returns>The heading and lines.</returns>
    protected abstract (string Heading, IEnumerable<string> Lines) TooltipAt(int row, int column);

    /// <summary>Builds a strip that takes the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the hover behavior.</para>
    /// <para>When to use: Once for each strip.</para>
    /// <para>Expected outcome: Empty strip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected StripView()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        MouseExited += () =>
        {
            _hoverColumn = -1;
            Tooltip?.Hide();
            QueueRedraw();
        };
    }

    /// <summary>Resizes the strip to its rows.</summary>
    /// <remarks>
    /// <para>Purpose: A strip is as tall as its rows and its axis, so a match with few commanders leaves no empty band below them. The rows share the plot's height up to 22 px each, and a strip with no row keeps the height of one.</para>
    /// <para>When to use: After data or plot height changes.</para>
    /// <para>Expected outcome: The minimum size is set and the strip redraws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected void Relayout()
    {
        int rows = Math.Max(1, RowCount);
        CustomMinimumSize = new Vector2(0f, ChartsLayout.AxisHeight + (rows * ChartsLayout.StripRowHeight(PlotHeight, rows)));
        QueueRedraw();
    }

    /// <summary>Draws the rows, the cells and the axis.</summary>
    /// <remarks>
    /// <para>Purpose: Names each row, paints its cells and labels the turns.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A grid inside the control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        IReadOnlyList<int> turns = Turns;
        if (RowCount == 0 || turns.Count == 0)
        {
            return;
        }

        Font font = GetThemeDefaultFont();
        Color muted = ChromeTheme.ToColor(ChromeColors.MutedText);
        float rowHeight = ChartsLayout.StripRowHeight(PlotHeight, RowCount);
        float cellWidth = Math.Max(1f, (Size.X - ChartsLayout.LabelWidth) / turns.Count);
        for (int row = 0; row < RowCount; row++)
        {
            float y = row * rowHeight;
            DrawRect(new Rect2(2f, y + rowHeight / 2f - 4f, 8f, 8f), ChromeTheme.ToColor(SeatPalettes.Of(SeatOf(row)).Bar));
            DrawString(font, new Vector2(14f, y + rowHeight / 2f + 4f), NameOf(SeatOf(row)), HorizontalAlignment.Left, ChartsLayout.LabelWidth - 18f, 12, ChromeTheme.ToColor(ChromeColors.Text));
            for (int column = 0; column < turns.Count; column++)
            {
                PaintCell(new Rect2(ChartsLayout.LabelWidth + column * cellWidth, y, Math.Max(1f, cellWidth - 1f), rowHeight), row, column);
            }
        }

        int step = Math.Max(1, (int)Math.Ceiling(40d / cellWidth));
        float axisY = RowCount * rowHeight + 13f;
        for (int column = 0; column < turns.Count; column += step)
        {
            DrawString(font, new Vector2(ChartsLayout.LabelWidth + column * cellWidth - 8f, axisY), turns[column].ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment.Center, cellWidth + 16f, 11, muted);
        }

        if (_hoverColumn >= 0 && _hoverColumn < turns.Count)
        {
            DrawRect(new Rect2(ChartsLayout.LabelWidth + _hoverColumn * cellWidth, 0f, cellWidth, RowCount * rowHeight), new Color(1f, 1f, 1f, 0.12f));
        }
    }

    /// <summary>Follows the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the tooltip of the turn under the pointer.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The tooltip names every row's cell for that turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseMotion motion || Turns.Count == 0 || RowCount == 0)
        {
            return;
        }

        float cellWidth = Math.Max(1f, (Size.X - ChartsLayout.LabelWidth) / Turns.Count);
        int column = (int)Math.Floor((motion.Position.X - ChartsLayout.LabelWidth) / cellWidth);
        int row = (int)Math.Floor(motion.Position.Y / ChartsLayout.StripRowHeight(PlotHeight, RowCount));
        if (column < 0 || column >= Turns.Count || row < 0 || row >= RowCount || Tooltip is null || Host is null)
        {
            _hoverColumn = -1;
            Tooltip?.Hide();
            QueueRedraw();
            return;
        }

        _hoverColumn = column;
        QueueRedraw();
        (string heading, IEnumerable<string> lines) = TooltipAt(row, column);
        Tooltip.ShowAt(heading, lines.Select(line => (line, (Color?)null)), null, GetGlobalMousePosition() - Host.GetGlobalPosition(), Host.Size);
    }

    /// <summary>Draws a hollow rectangle inside a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The outline of an empty cell.</para>
    /// <para>When to use: By the subclasses.</para>
    /// <para>Expected outcome: A line one pixel wide, or two when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="color">The line color.</param>
    /// <param name="width">The line width.</param>
    protected void Outline(Rect2 cell, Color color, float width) =>
        DrawRect(new Rect2(cell.Position + new Vector2(width / 2f, width / 2f), cell.Size - new Vector2(width, width + 1f)), color, false, width);
}
