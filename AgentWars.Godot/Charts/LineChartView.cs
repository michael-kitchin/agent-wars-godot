using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>One line chart of a side statistic by turn.</summary>
/// <remarks>
/// <para>Purpose: Draws the axes and the lines of a <see cref="LineChartData"/>, zooms with the wheel around the pointer, pans by dragging, resets on a double click, and shows a tooltip for the turn nearest the pointer. Every rule of the window, the zoom, the data and the words comes from Presentation.</para>
/// <para>When to use: One for each of the nine charts of the dialog.</para>
/// <para>Expected outcome: A control that redraws itself when its data, size or view changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LineChartView : Control
{
    /// <summary>The width, in pixels, left of the plot for the value labels.</summary>
    private const float LeftMargin = 46f;

    /// <summary>The gap, in pixels, right of the plot.</summary>
    private const float RightMargin = 10f;

    /// <summary>The gap, in pixels, above the plot.</summary>
    private const float TopMargin = 8f;

    /// <summary>The height, in pixels, below the plot for the turn labels.</summary>
    private const float BottomMargin = 20f;

    /// <summary>The number of horizontal grid steps, so the grid has one more line than this.</summary>
    private const int GridLines = 4;

    /// <summary>The turns and each side's series that the chart draws.</summary>
    private LineChartData _data = new([], []);

    /// <summary>The zoomed or panned turn window, or null to follow the newest window.</summary>
    private TurnRange? _view;

    /// <summary>The index of the turn under the pointer, or -1 when none.</summary>
    private int _hover = -1;

    /// <summary>Whether the left button is held for a pan.</summary>
    private bool _dragging;

    /// <summary>The pointer position where the pan began.</summary>
    private Vector2 _dragStart;

    /// <summary>The turn window when the pan began, which the pan offsets.</summary>
    private TurnRange _dragRange;

    /// <summary>Names a side.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip's lines.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: A name for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<SeatId, string> NameOf { get; set; } = seat => "Side " + seat.Number;

    /// <summary>The decimals of the axis and the tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Model cost shows two.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: 0 unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Decimals { get; set; }

    /// <summary>The shared tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Where the hover text appears.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Null shows no tooltip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartTooltip? Tooltip { get; set; }

    /// <summary>The dialog whose coordinates the tooltip uses.</summary>
    /// <remarks>
    /// <para>Purpose: Places the tooltip.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Null shows no tooltip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Control? Host { get; set; }

    /// <summary>Builds a chart that takes the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the hover and clipping behavior.</para>
    /// <para>When to use: Once for each chart.</para>
    /// <para>Expected outcome: Empty chart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LineChartView()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        MouseExited += ClearHover;
    }

    /// <summary>Replaces the data.</summary>
    /// <remarks>
    /// <para>Purpose: A refresh keeps a narrower zoom and follows the newest window otherwise.</para>
    /// <para>When to use: When the dialog opens and when statistics arrive.</para>
    /// <para>Expected outcome: Redrawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="data">The new data.</param>
    public void SetData(LineChartData data)
    {
        _view = ChartTurnWindow.RefreshedTurnView(_view, _data.Turns, data.Turns, ChartTurnWindow.MinZoomSpanTurns);
        _data = data;
        _hover = -1;
        QueueRedraw();
    }

    /// <summary>Draws the chart.</summary>
    /// <remarks>
    /// <para>Purpose: Grid, axis labels, lines with gaps for missing values, and the hovered turn.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A plot inside the margins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        Font font = GetThemeDefaultFont();
        Color muted = ChromeTheme.ToColor(ChromeColors.MutedText);
        Color grid = ChromeTheme.ToColor(ChromeColors.Divider);
        Rect2 plot = PlotRect();
        if (plot.Size.X <= 0f || plot.Size.Y <= 0f)
        {
            return;
        }

        TurnRange range = Current();
        (double min, double max) = ValueBounds(range);
        DrawGrid(font, muted, grid, plot, min, max);
        DrawTurnLabels(font, muted, plot, range);
        foreach (LineSeries series in _data.Series)
        {
            DrawSeries(series, plot, range, min, max);
        }

        if (_hover >= 0 && _hover < _data.Turns.Length)
        {
            float x = XOf(_data.Turns[_hover], plot, range);
            DrawLine(new Vector2(x, plot.Position.Y), new Vector2(x, plot.End.Y), muted, 1f);
        }
    }

    /// <summary>Handles the wheel, the drag, the double click and the hover.</summary>
    /// <remarks>
    /// <para>Purpose: Zoom, pan, reset and tooltip.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The view changes through the Presentation rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel when _data.Turns.Length > 0:
                Zoom(wheel.Position.X, wheel.ButtonIndex == MouseButton.WheelUp ? ChartTurnWindow.WheelZoomInFactor : 1d / ChartTurnWindow.WheelZoomInFactor);
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } press:
                if (press.DoubleClick)
                {
                    _view = null;
                    QueueRedraw();
                }

                _dragging = press.Pressed;
                _dragStart = press.Position;
                _dragRange = Current();
                break;
            case InputEventMouseMotion motion:
                if (_dragging && (motion.ButtonMask & MouseButtonMask.Left) != 0)
                {
                    Pan(motion.Position.X);
                }
                else
                {
                    Hover(motion.Position);
                }

                break;
            default:
                break;
        }
    }

    /// <summary>The turn window drawn now.</summary>
    /// <remarks>
    /// <para>Purpose: Every drawing and pointer rule works in this window.</para>
    /// <para>When to use: Whenever the chart maps turns to pixels.</para>
    /// <para>Expected outcome: The zoomed or panned window, or the Presentation's initial window when the view follows the data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The window.</returns>
    private TurnRange Current() => _view ?? ChartTurnWindow.InitialTurnWindow(_data.Turns);

    /// <summary>The widest turn window that zoom and pan may reach.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the zoom and the pan with the Presentation's extent rule.</para>
    /// <para>When to use: When zooming or panning.</para>
    /// <para>Expected outcome: The zoom extent of the recorded turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The window.</returns>
    private TurnRange Full() => ChartTurnWindow.ZoomExtentTurnRange(_data.Turns);

    /// <summary>The plot's rectangle inside the margins.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves room for the value labels on the left and the turn labels below.</para>
    /// <para>When to use: Before drawing or mapping the pointer.</para>
    /// <para>Expected outcome: A rectangle that is never negative in size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The rectangle.</returns>
    private Rect2 PlotRect() => new(LeftMargin, TopMargin, Math.Max(0f, Size.X - LeftMargin - RightMargin), Math.Max(0f, Size.Y - TopMargin - BottomMargin));

    /// <summary>Maps a turn to a horizontal pixel.</summary>
    /// <remarks>
    /// <para>Purpose: Places lines, labels and the hover mark in the current window.</para>
    /// <para>When to use: When drawing or finding the turn under the pointer.</para>
    /// <para>Expected outcome: The x coordinate, scaled across the plot's width, with a tiny floor on the window's span so it never divides by zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="plot">The plot's rectangle.</param>
    /// <param name="range">The window drawn.</param>
    /// <returns>The x coordinate.</returns>
    private static float XOf(double turn, Rect2 plot, TurnRange range) => plot.Position.X + (float)((turn - range.Min) / Math.Max(0.0001, range.Max - range.Min) * plot.Size.X);

    /// <summary>Zooms the window around the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the turn under the pointer in place while the wheel narrows or widens the window, through the Presentation's zoom rules.</para>
    /// <para>When to use: On a wheel step over a chart with turns.</para>
    /// <para>Expected outcome: The new window, snapped to the whole range when the zoom reaches it, and a redraw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pointerX">The pointer's x in the chart.</param>
    /// <param name="factor">Below 1 zooms in, above 1 zooms out.</param>
    private void Zoom(float pointerX, double factor)
    {
        Rect2 plot = PlotRect();
        TurnRange range = Current();
        double anchor = range.Min + (pointerX - plot.Position.X) / Math.Max(1f, plot.Size.X) * (range.Max - range.Min);
        TurnRange zoomed = ChartTurnWindow.ZoomedTurnRange(range, Full(), anchor, factor, ChartTurnWindow.MinZoomSpanTurns);
        TurnRange whole = ChartTurnWindow.WholeTurnRange(zoomed, Full());
        _view = ChartTurnWindow.SameTurnRange(whole, range) ? zoomed : whole;
        QueueRedraw();
    }

    /// <summary>Pans the window with the drag.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the window the started drag's distance, converted to turns, within the full range.</para>
    /// <para>When to use: While the left button is held and the pointer moves.</para>
    /// <para>Expected outcome: The window shifted opposite to the drag, and a redraw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pointerX">The pointer's x in the chart.</param>
    private void Pan(float pointerX)
    {
        Rect2 plot = PlotRect();
        double perPixel = (_dragRange.Max - _dragRange.Min) / Math.Max(1f, plot.Size.X);
        _view = ChartTurnWindow.PannedTurnRange(_dragRange, Full(), -(pointerX - _dragStart.X) * perPixel);
        QueueRedraw();
    }

    /// <summary>Finds the turn under the pointer and shows its tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the visible turn nearest the pointer, marks it, and shows each side's value with its color and the total.</para>
    /// <para>When to use: When the pointer moves without a drag.</para>
    /// <para>Expected outcome: The hover mark and tooltip follow the pointer, and the tooltip hides when no turn is near or there is no host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="at">The pointer in the chart.</param>
    private void Hover(Vector2 at)
    {
        Rect2 plot = PlotRect();
        TurnRange range = Current();
        int best = -1;
        float bestGap = float.MaxValue;
        for (int index = 0; index < _data.Turns.Length; index++)
        {
            float gap = Math.Abs(XOf(_data.Turns[index], plot, range) - at.X);
            if (gap < bestGap && _data.Turns[index] >= range.Min - 0.5 && _data.Turns[index] <= range.Max + 0.5)
            {
                best = index;
                bestGap = gap;
            }
        }

        if (best != _hover)
        {
            _hover = best;
            QueueRedraw();
        }

        if (best < 0 || Tooltip is null || Host is null)
        {
            Tooltip?.Hide();
            return;
        }

        ChartTooltipText text = LineCharts.Tooltip(_data, best, NameOf, Decimals);
        Tooltip.ShowAt(text.Heading, _data.Series.Select(series => (text.Lines[_data.Series.IndexOf(series)], (Color?)SeatColor(series.Seat))), text.Total, GetGlobalMousePosition() - Host.GetGlobalPosition(), Host.Size);
    }

    /// <summary>Forgets the hover and the drag.</summary>
    /// <remarks>
    /// <para>Purpose: The pointer left the chart.</para>
    /// <para>When to use: When the mouse exits.</para>
    /// <para>Expected outcome: No hover mark, no drag, a hidden tooltip and a redraw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ClearHover()
    {
        _hover = -1;
        _dragging = false;
        Tooltip?.Hide();
        QueueRedraw();
    }

    /// <summary>The value range of the visible turns.</summary>
    /// <remarks>
    /// <para>Purpose: Scales the vertical axis to the values in the window, always including zero.</para>
    /// <para>When to use: Before drawing.</para>
    /// <para>Expected outcome: The lowest and highest values, with a span of at least one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="range">The window drawn.</param>
    /// <returns>The lowest and highest values.</returns>
    private (double Min, double Max) ValueBounds(TurnRange range)
    {
        double max = 0d;
        double min = 0d;
        for (int index = 0; index < _data.Turns.Length; index++)
        {
            if (_data.Turns[index] < range.Min || _data.Turns[index] > range.Max)
            {
                continue;
            }

            foreach (LineSeries series in _data.Series)
            {
                if (series.Values[index] is { } value)
                {
                    max = Math.Max(max, value);
                    min = Math.Min(min, value);
                }
            }
        }

        return (min, max <= min ? min + 1d : max);
    }

    /// <summary>Draws the horizontal grid lines and their value labels.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the values a scale. A label equal to the one below it is left out.</para>
    /// <para>When to use: From the drawing, before the lines.</para>
    /// <para>Expected outcome: Evenly spaced lines with right-aligned labels at the chart's decimals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="font">The label font.</param>
    /// <param name="muted">The label color.</param>
    /// <param name="grid">The line color.</param>
    /// <param name="plot">The plot's rectangle.</param>
    /// <param name="min">The lowest value.</param>
    /// <param name="max">The highest value.</param>
    private void DrawGrid(Font font, Color muted, Color grid, Rect2 plot, double min, double max)
    {
        string previous = string.Empty;
        for (int line = 0; line <= GridLines; line++)
        {
            float y = plot.End.Y - plot.Size.Y * line / GridLines;
            DrawLine(new Vector2(plot.Position.X, y), new Vector2(plot.End.X, y), grid, 1f);
            double value = min + (max - min) * line / GridLines;
            string text = value.ToString("F" + Decimals, System.Globalization.CultureInfo.InvariantCulture);
            if (!string.Equals(text, previous, StringComparison.Ordinal))
            {
                DrawString(font, new Vector2(2f, y + 4f), text, HorizontalAlignment.Right, LeftMargin - 6f, 11, muted);
            }

            previous = text;
        }
    }

    /// <summary>Draws the turn numbers under the plot.</summary>
    /// <remarks>
    /// <para>Purpose: Labels the turns, skipping some so labels stay about 40 pixels apart.</para>
    /// <para>When to use: From the drawing.</para>
    /// <para>Expected outcome: The first whole turn of the window and every turn on the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="font">The label font.</param>
    /// <param name="muted">The label color.</param>
    /// <param name="plot">The plot's rectangle.</param>
    /// <param name="range">The window drawn.</param>
    private void DrawTurnLabels(Font font, Color muted, Rect2 plot, TurnRange range)
    {
        int step = Math.Max(1, (int)Math.Ceiling(40d / Math.Max(1d, plot.Size.X / Math.Max(1d, range.Max - range.Min))));
        for (int turn = (int)Math.Ceiling(range.Min); turn <= range.Max; turn++)
        {
            if (turn % step != 0 && turn != (int)Math.Ceiling(range.Min))
            {
                continue;
            }

            float x = XOf(turn, plot, range);
            DrawString(font, new Vector2(x - 16f, plot.End.Y + 14f), turn.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment.Center, 32f, 11, muted);
        }
    }

    /// <summary>Draws one side's line.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the side's values in runs and breaks the line at a missing value, then marks the hovered turn.</para>
    /// <para>When to use: From the drawing, once for each series.</para>
    /// <para>Expected outcome: The side's line in its color, and a dot on the hovered value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="series">The side's values.</param>
    /// <param name="plot">The plot's rectangle.</param>
    /// <param name="range">The window drawn.</param>
    /// <param name="min">The lowest value.</param>
    /// <param name="max">The highest value.</param>
    private void DrawSeries(LineSeries series, Rect2 plot, TurnRange range, double min, double max)
    {
        Color color = SeatColor(series.Seat);
        var run = new List<Vector2>();
        for (int index = 0; index < _data.Turns.Length; index++)
        {
            if (series.Values[index] is not { } value)
            {
                Flush(run, color);
                continue;
            }

            run.Add(new Vector2(XOf(_data.Turns[index], plot, range), plot.End.Y - (float)((value - min) / (max - min) * plot.Size.Y)));
        }

        Flush(run, color);
        if (_hover >= 0 && _hover < series.Values.Length && series.Values[_hover] is { } hovered)
        {
            DrawCircle(new Vector2(XOf(_data.Turns[_hover], plot, range), plot.End.Y - (float)((hovered - min) / (max - min) * plot.Size.Y)), 3.5f, color);
        }
    }

    /// <summary>Draws a run of points and empties it.</summary>
    /// <remarks>
    /// <para>Purpose: A single point shows as a dot and a longer run as an antialiased polyline.</para>
    /// <para>When to use: When a series meets a gap and at its end.</para>
    /// <para>Expected outcome: The run is drawn and cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="run">The points of the run.</param>
    /// <param name="color">The side's color.</param>
    private void Flush(List<Vector2> run, Color color)
    {
        if (run.Count == 1)
        {
            DrawCircle(run[0], 2.5f, color);
        }
        else if (run.Count > 1)
        {
            DrawPolyline([.. run], color, 2f, true);
        }

        run.Clear();
    }

    /// <summary>The color of a side's line.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's bar color, which reads on the dark panel.</para>
    /// <para>When to use: By the charts, the legend and the tooltip.</para>
    /// <para>Expected outcome: One color for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <returns>The color.</returns>
    public static Color SeatColor(SeatId seat) => ChromeTheme.ToColor(SeatPalettes.Of(seat).Bar);
}
