namespace AgentWars.Presentation.Surface;

/// <summary>Where the map camera looks and from how far.</summary>
/// <remarks>
/// <para>Purpose: The whole state of the camera, with no Godot type, so the rules for changing it can be tested. The camera looks at a point on the ground plane (height 0) from a distance, turned by an angle around the vertical axis. The tilt follows the distance (<see cref="TiltAt"/>): the view makes an angle of 55 degrees with the ground up close and looks straight down at the widest views, and the vertical field of view is 45 degrees. World X runs east and Z south, and a rotation of 0 looks north.</para>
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
    /// <summary>The angle between the view and the ground up close, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The tilt of every view up to <see cref="TopDownFromDistance"/>.</para>
    /// <para>When to use: By <see cref="TiltAt"/>, and by a mark that leans toward the camera at the usual views.</para>
    /// <para>Expected outcome: 55.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double TiltDegrees = 55.0;

    /// <summary>The distance up to which the camera keeps its tilt of 55 degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The close and middle views of a region keep the tilted look of the lit map. The close view's distance is 60.</para>
    /// <para>When to use: By <see cref="TiltAt"/>.</para>
    /// <para>Expected outcome: 120.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double TopDownFromDistance = 120.0;

    /// <summary>The distance from which the camera looks straight down.</summary>
    /// <remarks>
    /// <para>Purpose: The widest views of the global map, which stand near 250 units, look straight down like the reference's flat map.</para>
    /// <para>When to use: By <see cref="TiltAt"/>.</para>
    /// <para>Expected outcome: 200.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double TopDownDistance = 200.0;

    /// <summary>Gives the camera's tilt at a distance.</summary>
    /// <remarks>
    /// <para>Purpose: A tilted view shows far more ground at its top than at its foot, so at the widest views of the global map it could not show sides spread around the world, and its fits leaned toward the near edge. From <see cref="TopDownFromDistance"/> the camera rises smoothly until it looks straight down from <see cref="TopDownDistance"/> on, on the owner's request of December 28, 2026. The rise follows the logarithm of the distance, as the wheel steps do, eased at both ends.</para>
    /// <para>When to use: Wherever the camera's direction matters: its position, its footprint, its limits and its projection.</para>
    /// <para>Expected outcome: 55 up close, 90 at the widest views, and a smooth, rising curve between. A distance that is not a number gives 55.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    public static double TiltAt(double distance)
    {
        if (!(distance > TopDownFromDistance))
        {
            return TiltDegrees;
        }

        double share = Math.Min(1.0, Math.Log(distance / TopDownFromDistance) / Math.Log(TopDownDistance / TopDownFromDistance));
        double eased = share * share * (3.0 - (2.0 * share));
        return TiltDegrees + ((90.0 - TiltDegrees) * eased);
    }

    /// <summary>The camera's tilt at this pose's distance, in degrees (<see cref="TiltAt"/>).</summary>
    /// <remarks>
    /// <para>Purpose: One name for the tilt that the position, the footprint and the projection use.</para>
    /// <para>When to use: Wherever a pose's direction matters.</para>
    /// <para>Expected outcome: 55 to 90.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Tilt => TiltAt(Distance);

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
            "wide" => limits.MaxDistanceAt(0.0),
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
        this with { Distance = Math.Min(Math.Max(distance, MinDistance), limits.MaxDistanceAt(RotationDegrees)) };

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

        (double x, double z) = AnchoredTarget(this, zoomed.Distance, groundX, groundZ);
        return (zoomed with { TargetX = x, TargetZ = z }).ClampedTo(limits);
    }

    /// <summary>Gives the target at another distance that keeps a ground point under the same pixel.</summary>
    /// <remarks>
    /// <para>Purpose: A zoom toward the pointer must not slide the ground under it, also while the tilt changes with the distance. The point's pixel is worked out at the starting pose, and the target is moved so that the same pixel shows the point at the new distance and tilt. At a fixed tilt this is the target moved by the share of the zoom toward the point.</para>
    /// <para>When to use: For each step and each frame of a zoom toward a point.</para>
    /// <para>Expected outcome: The new target, which is not clamped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The pose at the start of the zoom.</param>
    /// <param name="distance">The new distance.</param>
    /// <param name="groundX">The ground X that stays under its pixel.</param>
    /// <param name="groundZ">The ground Z that stays under its pixel.</param>
    public static (double X, double Z) AnchoredTarget(CameraPose from, double distance, double groundX, double groundZ)
    {
        if (!(from.Distance > 0.0))
        {
            return (from.TargetX, from.TargetZ);
        }

        (double localX, double localZ) = Rotate(groundX - from.TargetX, groundZ - from.TargetZ, -from.RotationDegrees);
        (double across, double up) = CameraFootprint.TangentsOf(from.Tilt, localX / from.Distance, localZ / from.Distance);
        (double nowX, double nowZ) = CameraFootprint.UnitGround(TiltAt(distance), across, up);
        (double offsetX, double offsetZ) = Rotate(nowX * distance, nowZ * distance, from.RotationDegrees);
        return (groundX - offsetX, groundZ - offsetZ);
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
        double tilt = Tilt * Math.PI / 180.0;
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
