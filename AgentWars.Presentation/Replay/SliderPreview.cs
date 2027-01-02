namespace AgentWars.Presentation.Replay;

/// <summary>The schedule of the previews that a dragged slider shows.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>replaySliderPreview.ts</c> as a plain class that is told the time. At most one preview starts every 250 ms and only one runs at a time, and a new one always goes toward the latest position. Letting go drops the one that waits and keeps the running one to finish.</para>
/// <para>When to use: One for each open replay, driven from the frame loop.</para>
/// <para>Expected outcome: <see cref="Next"/> names the step to preview when one may start now.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="intervalMs">The shortest time between two starts.</param>
public sealed class SliderPreview(double intervalMs = SliderPreview.IntervalMs)
{
    /// <summary>The shortest time between two preview starts, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>REPLAY_SLIDER_PREVIEW_INTERVAL_MS</c>.</para>
    /// <para>When to use: By tests and as the default.</para>
    /// <para>Expected outcome: 250.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double IntervalMs = 250;

    /// <summary>The step that waits for its turn to start.</summary>
    private int? _pending;

    /// <summary>The step whose preview started last.</summary>
    private int? _lastShown;

    /// <summary>When the last preview started.</summary>
    private double? _lastStartMs;

    /// <summary>The step where the drag began.</summary>
    private int _origin;

    /// <summary>The step under the thumb now.</summary>
    private int _thumb;

    /// <summary>Whether the thumb is held down.</summary>
    private bool _dragging;

    /// <summary>Whether the thumb moved since it was pressed.</summary>
    private bool _moved;

    /// <summary>Tells whether the thumb is held down.</summary>
    /// <remarks>
    /// <para>Purpose: The thumb is pinned under the pointer while this holds, and the step field is not overwritten.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: True between <see cref="Press"/> and the release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDragging => _dragging;

    /// <summary>Tells whether the thumb moved during this drag.</summary>
    /// <remarks>
    /// <para>Purpose: The first move of a drag closes what the last turn left open.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: True after the first <see cref="Move"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasMoved => _moved;

    /// <summary>Tells whether a preview is running.</summary>
    /// <remarks>
    /// <para>Purpose: Only one runs at a time.</para>
    /// <para>When to use: By the client, to wait for it.</para>
    /// <para>Expected outcome: True between a start and <see cref="Finished"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRunning { get; private set; }

    /// <summary>Starts a drag.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the turn where the drag began, which a cancelled drag goes back to.</para>
    /// <para>When to use: When the thumb is pressed.</para>
    /// <para>Expected outcome: A drag that has not moved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step under the thumb.</param>
    public void Press(int step)
    {
        _dragging = true;
        _moved = false;
        _origin = step;
        _thumb = step;
    }

    /// <summary>Moves the thumb to a step.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for a preview of the step. A step that is already the last one asked for or shown does nothing.</para>
    /// <para>When to use: Each time the thumb passes to another step.</para>
    /// <para>Expected outcome: The step waits for its turn to start, replacing an earlier one that waited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step under the thumb.</param>
    public void Move(int step)
    {
        _moved = true;
        _thumb = step;
        if (step != (_pending ?? _lastShown))
        {
            _pending = step;
        }
    }

    /// <summary>Names the step whose preview may start now.</summary>
    /// <remarks>
    /// <para>Purpose: The first request starts at once, later ones when 250 ms have passed since the last start and no preview runs.</para>
    /// <para>When to use: On each tick while a drag runs, and after a preview finished.</para>
    /// <para>Expected outcome: A step to preview, which is now running, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="nowMs">The current time in milliseconds.</param>
    public int? Next(double nowMs)
    {
        if (_pending is not { } step || IsRunning || (_lastStartMs is { } last && last + intervalMs > nowMs))
        {
            return null;
        }

        _pending = null;
        if (step == _lastShown)
        {
            return null;
        }

        _lastShown = step;
        _lastStartMs = nowMs;
        IsRunning = true;
        return step;
    }

    /// <summary>Tells the schedule that the running preview ended, whether it worked or not.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the next preview start.</para>
    /// <para>When to use: When the read of a preview finished or failed.</para>
    /// <para>Expected outcome: No preview runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Finished() => IsRunning = false;

    /// <summary>Ends the drag by letting go.</summary>
    /// <remarks>
    /// <para>Purpose: Drops the preview that waits and says which step to show.</para>
    /// <para>When to use: When the thumb is released.</para>
    /// <para>Expected outcome: Nothing after a press without a move, otherwise the step under the thumb, also when that is where the drag began.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SliderRelease Release() => End(_thumb);

    /// <summary>Ends the drag by cancelling it.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the turn where the drag began again.</para>
    /// <para>When to use: When the pointer is cancelled.</para>
    /// <para>Expected outcome: Nothing after a press without a move, otherwise the step where the drag began.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SliderRelease Cancel() => End(_origin);

    /// <summary>Forgets everything that waits and says what the end of the drag asks for.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>settle</c> and <c>cancel</c>. After it the next request starts at once, also for the same step.</para>
    /// <para>When to use: By <see cref="Release"/> and <see cref="Cancel"/>.</para>
    /// <para>Expected outcome: The release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step to show when the thumb moved.</param>
    private SliderRelease End(int step)
    {
        bool moved = _moved;
        _dragging = false;
        _moved = false;
        _pending = null;
        _lastShown = null;
        _lastStartMs = null;
        return new SliderRelease(moved ? step : null, IsRunning);
    }
}
