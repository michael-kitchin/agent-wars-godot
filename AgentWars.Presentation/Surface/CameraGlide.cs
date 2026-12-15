namespace AgentWars.Presentation.Surface;

/// <summary>A move of the camera from one pose to another over a short time.</summary>
/// <remarks>
/// <para>Purpose: The user chose a wheel zoom that eases, and Home, the box zoom and the fit to units that glide. This holds the two ends and works out the pose at any moment, with no Godot type. The distance moves along a straight line in its logarithm, so a zoom feels even. A glide made by <see cref="ZoomAround"/> keeps a ground point under the pointer at every moment, by the rule of <see cref="CameraPose.ZoomedAt"/>. Any other glide moves the target in a straight line, and takes the shortest way across the seam of a map that wraps and the shorter arc of a turn.</para>
/// <para>When to use: The rig makes one when the wheel, Home, the box zoom or the fit to units moves the camera, and reads <see cref="At"/> each frame.</para>
/// <para>Expected outcome: An immutable record. At or after its duration it gives exactly its end pose, inside the limits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The pose at the start. Its target is inside the limits.</param>
/// <param name="To">The pose at the end. Its turn may be outside 0 to 360 so that the glide takes the shorter arc, and its target may be a world width away so that the glide takes the shorter way.</param>
/// <param name="Seconds">The duration.</param>
/// <param name="Ease">The curve of the speed.</param>
/// <param name="Anchor">The ground point that stays under the pointer, or null for a plain glide.</param>
public sealed record CameraGlide(CameraPose From, CameraPose To, double Seconds, CameraEase Ease, (double X, double Z)? Anchor)
{
    /// <summary>The duration of a wheel step's glide, in seconds.</summary>
    /// <remarks>
    /// <para>Purpose: Inside the 150 to 250 ms that the user chose.</para>
    /// <para>When to use: By the rig.</para>
    /// <para>Expected outcome: 0.18.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WheelSeconds = 0.18;

    /// <summary>The duration of Home, the box zoom and the fit to units, in seconds.</summary>
    /// <remarks>
    /// <para>Purpose: A longer move stays readable.</para>
    /// <para>When to use: By the rig.</para>
    /// <para>Expected outcome: 0.45.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double FitSeconds = 0.45;

    /// <summary>The distance at the end of the glide.</summary>
    /// <remarks>
    /// <para>Purpose: A wheel step during a wheel glide adds to where the glide is going, so quick steps add up.</para>
    /// <para>When to use: By the rig, on a wheel step.</para>
    /// <para>Expected outcome: The end pose's distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double EndDistance => To.Distance;

    /// <summary>Makes a plain glide between two poses by the shortest way.</summary>
    /// <remarks>
    /// <para>Purpose: Home, the box zoom and the fit to units. On a map that wraps, the target moves by whole world widths so that its change in X is at most half a width. The turn takes the shorter arc.</para>
    /// <para>When to use: When one of those moves starts.</para>
    /// <para>Expected outcome: A glide that ends at <paramref name="to"/> inside the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The pose now.</param>
    /// <param name="to">The pose to reach.</param>
    /// <param name="seconds">The duration.</param>
    /// <param name="ease">The curve.</param>
    /// <param name="limits">The limits, which hold the world's width.</param>
    public static CameraGlide Between(CameraPose from, CameraPose to, double seconds, CameraEase ease, CameraLimits limits)
    {
        double dx = to.TargetX - from.TargetX;
        if (limits.Wraps)
        {
            dx -= Math.Round(dx / limits.WorldWidth) * limits.WorldWidth;
        }

        double turn = ((to.RotationDegrees - from.RotationDegrees) % 360.0) + 540.0;
        turn = (turn % 360.0) - 180.0;
        CameraPose end = new(from.TargetX + dx, to.TargetZ, to.Distance, from.RotationDegrees + turn);
        return new CameraGlide(from, end, seconds, ease, null);
    }

    /// <summary>Makes the glide of a wheel step, which keeps a ground point under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: The target moves as in <see cref="CameraPose.ZoomedAt"/> at every moment, so the ground under the pointer stays under it while the distance eases.</para>
    /// <para>When to use: On a wheel step, a plus or minus key (with the target as the ground point), or a step during a wheel glide.</para>
    /// <para>Expected outcome: A glide whose end equals the pose that <c>ZoomedAt</c> gives for the same distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The pose now.</param>
    /// <param name="toDistance">The wanted distance, brought inside the limits.</param>
    /// <param name="groundX">The ground X under the pointer.</param>
    /// <param name="groundZ">The ground Z under the pointer.</param>
    /// <param name="seconds">The duration.</param>
    /// <param name="limits">The limits.</param>
    public static CameraGlide ZoomAround(CameraPose from, double toDistance, double groundX, double groundZ, double seconds, CameraLimits limits)
    {
        CameraPose end = from.WithDistance(toDistance, limits);
        if (from.Distance > 0.0)
        {
            double share = 1.0 - (end.Distance / from.Distance);
            end = end with { TargetX = from.TargetX + (share * (groundX - from.TargetX)), TargetZ = from.TargetZ + (share * (groundZ - from.TargetZ)) };
        }

        return new CameraGlide(from, end.ClampedTo(limits), seconds, CameraEase.EaseOut, (groundX, groundZ));
    }

    /// <summary>Gives the pose after some time.</summary>
    /// <remarks>
    /// <para>Purpose: The distance is <c>exp(lerp(ln d0, ln d1, e))</c> with <c>e</c> the eased share of the time. The target of an anchored glide is <c>from + (1 - d / d0) * (ground - from)</c>, and otherwise a straight line. The turn is a straight line, then kept between 0 and 360.</para>
    /// <para>When to use: Each frame while the glide runs.</para>
    /// <para>Expected outcome: The start pose at 0, and exactly the end pose, brought inside the limits, at or after the duration.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsedSeconds">The seconds since the glide began.</param>
    /// <param name="limits">The current limits, which may have changed with the window's shape.</param>
    public CameraPose At(double elapsedSeconds, CameraLimits limits)
    {
        if (IsDone(elapsedSeconds))
        {
            return End(limits);
        }

        if (!(elapsedSeconds > 0.0))
        {
            return From.WithDistance(From.Distance, limits).ClampedTo(limits);
        }

        double e = CameraEasing.Apply(Ease, elapsedSeconds / Seconds);
        double d0 = From.Distance;
        double distance = Math.Exp(Math.Log(d0) + (e * (Math.Log(To.Distance) - Math.Log(d0))));
        double x;
        double z;
        if (Anchor is { } ground && d0 > 0.0)
        {
            double share = 1.0 - (distance / d0);
            x = From.TargetX + (share * (ground.X - From.TargetX));
            z = From.TargetZ + (share * (ground.Z - From.TargetZ));
        }
        else
        {
            x = From.TargetX + (e * (To.TargetX - From.TargetX));
            z = From.TargetZ + (e * (To.TargetZ - From.TargetZ));
        }

        CameraPose pose = new CameraPose(x, z, distance, From.RotationDegrees + (e * (To.RotationDegrees - From.RotationDegrees))).Rotated(0.0);
        return pose.WithDistance(pose.Distance, limits).ClampedTo(limits);
    }

    /// <summary>Tells whether the glide has reached its end.</summary>
    /// <remarks>
    /// <para>Purpose: The rig drops a glide that is done.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True at or after the duration, and always for a duration of 0 or less.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsedSeconds">The seconds since the glide began.</param>
    public bool IsDone(double elapsedSeconds) => !(elapsedSeconds < Seconds);

    /// <summary>Gives the glide with both ends and the anchor moved on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The console folding moves the camera's target while a glide runs, and the glide must move with it instead of fighting it.</para>
    /// <para>When to use: When the rig is nudged during a glide.</para>
    /// <para>Expected outcome: The same glide, shifted. An anchored glide still keeps its anchor under the pointer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dx">The X to add.</param>
    /// <param name="dz">The Z to add.</param>
    public CameraGlide Shifted(double dx, double dz) => this with
    {
        From = From with { TargetX = From.TargetX + dx, TargetZ = From.TargetZ + dz },
        To = To with { TargetX = To.TargetX + dx, TargetZ = To.TargetZ + dz },
        Anchor = Anchor is { } a ? (a.X + dx, a.Z + dz) : null,
    };

    /// <summary>Gives the glide with both ends turned.</summary>
    /// <remarks>
    /// <para>Purpose: Q and E turn the camera during a glide, and the two combine.</para>
    /// <para>When to use: While a turn key is held during a glide.</para>
    /// <para>Expected outcome: The same glide with both turns moved by the angle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="degrees">The angle to add.</param>
    public CameraGlide Rotated(double degrees) => this with
    {
        From = From with { RotationDegrees = From.RotationDegrees + degrees },
        To = To with { RotationDegrees = To.RotationDegrees + degrees },
    };

    /// <summary>Gives the end pose inside the limits.</summary>
    /// <remarks>
    /// <para>Purpose: The last pose of a glide, which must not leave the limits of the window's current shape.</para>
    /// <para>When to use: By <see cref="At"/>.</para>
    /// <para>Expected outcome: The end pose with its turn kept between 0 and 360.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limits">The limits.</param>
    private CameraPose End(CameraLimits limits) => To.Rotated(0.0).WithDistance(To.Distance, limits).ClampedTo(limits);
}
