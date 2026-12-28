namespace AgentWars.Presentation.Surface;

/// <summary>Holds the camera glide that is running and its clock.</summary>
/// <remarks>
/// <para>Purpose: The rig has one glide at a time. This keeps it with the seconds it has run, so the rules for starting, shifting, turning and dropping it can be tested and the rig stays small.</para>
/// <para>When to use: One for each camera rig. Call <see cref="Step"/> each frame.</para>
/// <para>Expected outcome: Not running until <see cref="Start"/>, and not running again once the glide is done or dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraGlider
{
    /// <summary>The glide that is running, or null.</summary>
    private CameraGlide? _glide;

    /// <summary>Tells whether a glide jumps to its end at once.</summary>
    /// <remarks>
    /// <para>Purpose: Reduced motion makes the camera's glides jump. The client sets the answer, and it is asked each frame so a change applies at once.</para>
    /// <para>When to use: Set when the glider is made.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool> IsInstant { get; init; } = static () => false;

    /// <summary>The seconds that the glide has run.</summary>
    private double _elapsed;

    /// <summary>The distance that the running wheel glide is going to, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A wheel step during a wheel glide adds to where that glide was going, so quick steps add up.</para>
    /// <para>When to use: On a wheel step.</para>
    /// <para>Expected outcome: Null when no glide runs or the running one is not a wheel glide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? ZoomEnd => _glide is { Anchor: not null } running ? running.EndDistance : null;

    /// <summary>Makes a glide the running one.</summary>
    /// <remarks>
    /// <para>Purpose: Starts its clock at 0 and replaces any glide that ran.</para>
    /// <para>When to use: When the wheel, Home, the box zoom or the fit to units moves the camera.</para>
    /// <para>Expected outcome: <see cref="Step"/> follows the new glide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="glide">The glide.</param>
    public void Start(CameraGlide glide)
    {
        _glide = glide;
        _elapsed = 0.0;
    }

    /// <summary>Drops the running glide, if any.</summary>
    /// <remarks>
    /// <para>Purpose: A drag, the arrow keys, a new map and a return from a battle end a glide where the camera is.</para>
    /// <para>When to use: By those moves.</para>
    /// <para>Expected outcome: Nothing runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Cancel() => _glide = null;

    /// <summary>Moves the running glide with a move of the target.</summary>
    /// <remarks>
    /// <para>Purpose: A console that folds during a glide must not fight it.</para>
    /// <para>When to use: When the rig is nudged.</para>
    /// <para>Expected outcome: Both ends and the anchor move. Nothing changes when no glide runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dx">The X to add.</param>
    /// <param name="dz">The Z to add.</param>
    public void Shift(double dx, double dz) => _glide = _glide?.Shifted(dx, dz);

    /// <summary>Advances the clock and gives the pose for this frame.</summary>
    /// <remarks>
    /// <para>Purpose: With a glide it follows the glide, turned by the key's share, and drops it when done. Without one, it turns the pose and brings it in when the new rotation allows less distance (<see cref="CameraLimits.MaxDistanceAt"/>).</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The pose, inside the limits when a glide ran or the pose turned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose now.</param>
    /// <param name="seconds">The seconds since the last frame.</param>
    /// <param name="turnDegrees">The angle that Q or E turns this frame, or 0.</param>
    /// <param name="limits">The current limits.</param>
    public CameraPose Step(CameraPose pose, double seconds, double turnDegrees, CameraLimits limits)
    {
        if (_glide is null)
        {
            return turnDegrees == 0.0 ? pose : pose.Rotated(turnDegrees).WithDistance(pose.Distance, limits);
        }

        _glide = turnDegrees == 0.0 ? _glide : _glide.Rotated(turnDegrees);
        _elapsed += IsInstant() ? _glide.Seconds : seconds;
        CameraPose next = _glide.At(_elapsed, limits);
        _glide = _glide.IsDone(_elapsed) ? null : _glide;
        return next;
    }
}
