namespace AgentWars.Presentation.Surface;

/// <summary>Where the map camera looks and from how far.</summary>
/// <remarks>
/// <para>Purpose: The whole state of the camera, with no Godot type, so the rules for changing it can be tested. The camera looks at a point on the ground plane (height 0) from a distance, turned by an angle around the vertical axis. The tilt is fixed: the view makes an angle of 55 degrees with the ground, and the vertical field of view is 45 degrees. World X runs east and Z south, and a rotation of 0 looks north.</para>
/// <para>When to use: Hold one in the camera rig, and change it with the methods below, which return new poses.</para>
/// <para>Expected outcome: An immutable value that compares by its numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TargetX">The X of the ground point in view's middle.</param>
/// <param name="TargetZ">The Z of the ground point in view's middle.</param>
/// <param name="Distance">The distance from the camera to the target in world units.</param>
/// <param name="RotationDegrees">The turn around the vertical axis, counter-clockwise seen from above.</param>
public readonly record struct CameraPose(double TargetX, double TargetZ, double Distance, double RotationDegrees)
{
    /// <summary>The angle between the view and the ground, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Fixed by design.</para>
    /// <para>When to use: By the footprint and the rig.</para>
    /// <para>Expected outcome: 55.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double TiltDegrees = 55.0;

    /// <summary>The vertical field of view, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Fixed by design.</para>
    /// <para>When to use: By the footprint and the rig.</para>
    /// <para>Expected outcome: 45.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double FieldOfViewDegrees = 45.0;

    /// <summary>The smallest distance, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the camera above the ground.</para>
    /// <para>When to use: By <see cref="WithDistance"/>.</para>
    /// <para>Expected outcome: 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MinDistance = 20.0;

    /// <summary>The factor of one wheel step.</summary>
    /// <remarks>
    /// <para>Purpose: Each step in multiplies the distance by 1/1.15 and each step out by 1.15.</para>
    /// <para>When to use: By <see cref="Zoomed"/>.</para>
    /// <para>Expected outcome: 1.15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WheelFactor = 1.15;

    /// <summary>The distance of the close view.</summary>
    /// <remarks>
    /// <para>Purpose: <c>view=close</c> and a battle's starting view.</para>
    /// <para>When to use: By <see cref="ForView"/>.</para>
    /// <para>Expected outcome: 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CloseDistance = 60.0;

    /// <summary>Gives the pose of a named view.</summary>
    /// <remarks>
    /// <para>Purpose: Wide is the widest distance, middle is half of it, start (where a match opens) is the map fitted and one level closer, as the reference opens, within the limits, close is 60 units, and closest is the nearest distance the camera allows (20 units), where the detail view shows. The limit wins when it is below the name's distance.</para>
    /// <para>When to use: At the start and on Home.</para>
    /// <para>Expected outcome: A pose looking at the target, not turned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">One of <c>wide</c>, <c>middle</c>, <c>start</c>, <c>close</c> or <c>closest</c>.</param>
    /// <param name="limits">The limits.</param>
    /// <param name="targetX">The X to look at.</param>
    /// <param name="targetZ">The Z to look at.</param>
    public static CameraPose ForView(string view, CameraLimits limits, double targetX, double targetZ)
    {
        double distance = view switch
        {
            "wide" => limits.MaxDistance,
            "middle" => limits.MaxDistance / 2.0,
            "start" => CameraFit.Opening(limits),
            "closest" => MinDistance,
            _ => CloseDistance,
        };
        return new CameraPose(targetX, targetZ, 0, 0).WithDistance(distance, limits).ClampedTo(limits);
    }

    /// <summary>Gives the pose at another distance, inside the limits.</summary>
    /// <remarks>
    /// <para>Purpose: The distance runs from 20 units to the widest one. The limit wins when it is below 20.</para>
    /// <para>When to use: After a wheel step or a change of the window's shape.</para>
    /// <para>Expected outcome: The distance within the range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The wanted distance.</param>
    /// <param name="limits">The limits.</param>
    public CameraPose WithDistance(double distance, CameraLimits limits) =>
        this with { Distance = Math.Min(Math.Max(distance, MinDistance), limits.MaxDistance) };

    /// <summary>Gives the pose after wheel steps.</summary>
    /// <remarks>
    /// <para>Purpose: A step out multiplies the distance by 1.15, and a step in divides it. It stops at the limits.</para>
    /// <para>When to use: On the wheel.</para>
    /// <para>Expected outcome: The same pose when it is already at the limit and the step goes further out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">Positive steps zoom out, negative steps zoom in.</param>
    /// <param name="limits">The limits.</param>
    public CameraPose Zoomed(int steps, CameraLimits limits) => WithDistance(Distance * Math.Pow(WheelFactor, steps), limits);

    /// <summary>Gives the pose after zooming toward a point on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The wheel zooms toward the pointer, as the reference's map does. At a fixed tilt the ground that a pixel shows lies at a distance from the target in proportion to the camera's distance, so moving the target by the share of the zoom toward the point keeps that point under its pixel, at any tilt and turn.</para>
    /// <para>When to use: On a wheel step, with the ground point under the pointer in the camera's own unwrapped coordinates.</para>
    /// <para>Expected outcome: The zoomed pose. When the distance is already at a limit the pose does not move. The target stays inside the limits, and wraps across the date line on a map that wraps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">Negative zooms in, positive out.</param>
    /// <param name="limits">The limits.</param>
    /// <param name="groundX">The ground X under the pointer.</param>
    /// <param name="groundZ">The ground Z under the pointer.</param>
    public CameraPose ZoomedAt(int steps, CameraLimits limits, double groundX, double groundZ)
    {
        CameraPose zoomed = Zoomed(steps, limits);
        if (zoomed.Distance == Distance || Distance <= 0.0)
        {
            return zoomed;
        }

        double share = 1.0 - (zoomed.Distance / Distance);
        return (zoomed with { TargetX = TargetX + (share * (groundX - TargetX)), TargetZ = TargetZ + (share * (groundZ - TargetZ)) }).ClampedTo(limits);
    }

    /// <summary>Gives the pose that shows a box that was dragged on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The Shift-drag zoom box of the reference's map fits the box into the window. The ground under the box's middle becomes the target, and the distance shrinks in proportion to the larger of the box's two shares of the window.</para>
    /// <para>When to use: When a Shift-drag is released.</para>
    /// <para>Expected outcome: A pose within the limits. A box with no size changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="widthShare">The box's width as a share of the window's width.</param>
    /// <param name="heightShare">The box's height as a share of the window's height.</param>
    /// <param name="groundX">The ground X under the box's middle.</param>
    /// <param name="groundZ">The ground Z under the box's middle.</param>
    /// <param name="limits">The limits.</param>
    public CameraPose BoxZoomed(double widthShare, double heightShare, double groundX, double groundZ, CameraLimits limits)
    {
        double share = Math.Max(widthShare, heightShare);
        if (!(share > 0.0) || !double.IsFinite(share))
        {
            return this;
        }

        return (this with { TargetX = groundX, TargetZ = groundZ }).WithDistance(Distance * Math.Min(share, 1.0), limits).ClampedTo(limits);
    }

    /// <summary>Gives the pose turned by an angle.</summary>
    /// <remarks>
    /// <para>Purpose: Rotation changes neither the distance nor the footprint's size.</para>
    /// <para>When to use: While Q or E is held.</para>
    /// <para>Expected outcome: A rotation kept between 0 and 360.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="degrees">The angle to add.</param>
    public CameraPose Rotated(double degrees) => this with { RotationDegrees = Mod(RotationDegrees + degrees, 360.0) };

    /// <summary>Gives the pose with its target moved inside the map.</summary>
    /// <remarks>
    /// <para>Purpose: A region keeps its target inside the map. The global map keeps Z inside the map, and wraps X into one world width.</para>
    /// <para>When to use: After every move of the target.</para>
    /// <para>Expected outcome: A target inside the allowed area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limits">The limits, which hold the map's size.</param>
    public CameraPose ClampedTo(CameraLimits limits)
    {
        double halfDepth = limits.WorldDepth / 2.0;
        double halfWidth = limits.WorldWidth / 2.0;
        double x = limits.Wraps
            ? Mod(TargetX + halfWidth, limits.WorldWidth) - halfWidth
            : Math.Min(Math.Max(TargetX, -halfWidth), halfWidth);
        return this with { TargetX = x, TargetZ = Math.Min(Math.Max(TargetZ, -halfDepth), halfDepth) };
    }

    /// <summary>Gives the camera's position in the world.</summary>
    /// <remarks>
    /// <para>Purpose: The camera sits behind the target, at the tilt, turned by the rotation.</para>
    /// <para>When to use: By the rig.</para>
    /// <para>Expected outcome: A point above the plane.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (double X, double Y, double Z) Position()
    {
        double tilt = TiltDegrees * Math.PI / 180.0;
        (double x, double z) = Rotate(0.0, Distance * Math.Cos(tilt), RotationDegrees);
        return (TargetX + x, Distance * Math.Sin(tilt), TargetZ + z);
    }

    /// <summary>Turns a horizontal offset by an angle around the vertical axis.</summary>
    /// <remarks>
    /// <para>Purpose: Turns an offset of rotation 0 into the pose's own. A positive angle is counter-clockwise seen from above, with X east and Z south.</para>
    /// <para>When to use: By the position and the footprint.</para>
    /// <para>Expected outcome: The rotated offset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The X of the offset.</param>
    /// <param name="z">The Z of the offset.</param>
    /// <param name="degrees">The angle.</param>
    public static (double X, double Z) Rotate(double x, double z, double degrees)
    {
        double angle = degrees * Math.PI / 180.0;
        double sin = Math.Sin(angle);
        double cos = Math.Cos(angle);
        return ((x * cos) + (z * sin), (-x * sin) + (z * cos));
    }

    /// <summary>Gives a remainder that is never negative.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps an angle or an X.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: A value from 0 up to <paramref name="modulus"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    /// <param name="modulus">The modulus.</param>
    private static double Mod(double value, double modulus) => value - (modulus * Math.Floor(value / modulus));
}
