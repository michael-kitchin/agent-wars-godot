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
    private const float LeftMargin = 46f;

    private const float RightMargin = 10f;

    private const float TopMargin = 8f;

    private const float BottomMargin = 20f;

    private const int GridLines = 4;

    private LineChartData _data = new([], []);

    private TurnRange? _view;

    private int _hover = -1;

    private bool _dragging;

    private Vector2 _dragStart;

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

    private TurnRange Current() => _view ?? ChartTurnWindow.InitialTurnWindow(_data.Turns);

    private TurnRange Full() => ChartTurnWindow.ZoomExtentTurnRange(_data.Turns);

    private Rect2 PlotRect() => new(LeftMargin, TopMargin, Math.Max(0f, Size.X - LeftMargin - RightMargin), Math.Max(0f, Size.Y - TopMargin - BottomMargin));

    private static float XOf(double turn, Rect2 plot, TurnRange range) => plot.Position.X + (float)((turn - range.Min) / Math.Max(0.0001, range.Max - range.Min) * plot.Size.X);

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

    private void Pan(float pointerX)
    {
        Rect2 plot = PlotRect();
        double perPixel = (_dragRange.Max - _dragRange.Min) / Math.Max(1f, plot.Size.X);
        _view = ChartTurnWindow.PannedTurnRange(_dragRange, Full(), -(pointerX - _dragStart.X) * perPixel);
        QueueRedraw();
    }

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

    private void ClearHover()
    {
        _hover = -1;
        _dragging = false;
        Tooltip?.Hide();
        QueueRedraw();
    }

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
