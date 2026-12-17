namespace AgentWars.Presentation.Panels;

/// <summary>Tells when a point on the screen has stopped moving after a least time.</summary>
/// <remarks>
/// <para>Purpose: A camera glide eases in, so its first frames move a hex by well under a pixel. This waits for the glide's own length in frame time, and then for the hex's screen point to be still for two frames, so a popup opens where the hex really ends.</para>
/// <para>When to use: The build host feeds it the hex's screen point and the frame's delta each frame while it waits to open a popup.</para>
/// <para>Expected outcome: <see cref="Feed"/> is true once the least time has passed and the last two points are within one pixel on both axes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SettledPoint
{
    /// <summary>How far, in pixels, two points may differ and still count as the same.</summary>
    /// <remarks>
    /// <para>Purpose: A point that shakes by less than a pixel has stopped.</para>
    /// <para>When to use: When two fed points are compared.</para>
    /// <para>Expected outcome: One pixel on each axis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Tolerance = 1.0;

    /// <summary>The least time to wait, in seconds.</summary>
    /// <remarks>
    /// <para>Purpose: The glide eases in, so stillness counts only after its length.</para>
    /// <para>When to use: Set when the watcher is made.</para>
    /// <para>Expected outcome: The glide's length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _leastSeconds;

    /// <summary>The time waited so far.</summary>
    /// <remarks>
    /// <para>Purpose: Adds up the frames' time since the wait began.</para>
    /// <para>When to use: Raised by each feed and cleared by a reset.</para>
    /// <para>Expected outcome: The seconds waited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private double _waited;

    /// <summary>The point fed last, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The point that the next one is compared with.</para>
    /// <para>When to use: Replaced by each feed and cleared by a reset.</para>
    /// <para>Expected outcome: A screen point, or null when the hex was not on the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (double X, double Y)? _last;

    /// <summary>Makes a watcher.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the least time.</para>
    /// <para>When to use: Once, by the host.</para>
    /// <para>Expected outcome: A watcher that has waited no time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="leastSeconds">The least time to wait, in seconds.</param>
    public SettledPoint(double leastSeconds) => _leastSeconds = leastSeconds;

    /// <summary>Takes one frame.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the frame's time and compares the point with the one before.</para>
    /// <para>When to use: Each frame while waiting.</para>
    /// <para>Expected outcome: True when the wait is over. A null point forgets the last point and keeps the time waited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">Where the hex is on the screen, or null when it is not.</param>
    /// <param name="seconds">The frame's time in seconds.</param>
    public bool Feed((double X, double Y)? point, double seconds)
    {
        _waited += seconds;
        (double X, double Y)? before = _last;
        _last = point;
        return _waited >= _leastSeconds
            && point is { } now
            && before is { } prior
            && Math.Abs(now.X - prior.X) <= Tolerance
            && Math.Abs(now.Y - prior.Y) <= Tolerance;
    }

    /// <summary>Starts the wait again.</summary>
    /// <remarks>
    /// <para>Purpose: Forgets the point and the time waited.</para>
    /// <para>When to use: When a new wait begins or is dropped.</para>
    /// <para>Expected outcome: The next feed starts from nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        _waited = 0;
        _last = null;
    }
}
