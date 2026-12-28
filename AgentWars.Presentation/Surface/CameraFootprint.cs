using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The part of the ground plane that the camera sees.</summary>
/// <remarks>
/// <para>Purpose: The four points where the corners of the view meet the plane at height 0, for a pose and a window shape. At the lowest tilt, 55 degrees, the top of the view looks 32.5 degrees down, so all four exist. At one tilt the footprint grows in step with the distance, so it is worked out for distance 1 and scaled. The tilt itself follows the distance (<see cref="CameraPose.TiltAt"/>).</para>
/// <para>When to use: For the camera limits, for placing the columns of a wrapping map, and for tests.</para>
/// <para>Expected outcome: Four points in the order north-west, north-east, south-east, south-west of an unturned view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CameraFootprint
{
    /// <summary>Gives the corners of the footprint at distance 1 for an unturned camera that looks at the origin.</summary>
    /// <remarks>
    /// <para>Purpose: The base shape that every other footprint scales and turns.</para>
    /// <para>When to use: By <see cref="Corners"/> and <see cref="CameraLimits"/>.</para>
    /// <para>Expected outcome: Four (X, Z) points, where the far pair is north of the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="aspect">The window's width divided by its height.</param>
    /// <param name="tiltDegrees">The camera's tilt (<see cref="CameraPose.TiltAt"/>).</param>
    public static ImmutableArray<(double X, double Z)> Unit(double aspect, double tiltDegrees)
    {
        double half = Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0);
        (double X, double Z)[] corners = new (double, double)[4];
        int index = 0;
        foreach ((double sideY, double sideX) in new[] { (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0), (-1.0, -1.0) })
        {
            corners[index++] = UnitGround(tiltDegrees, sideX * half * aspect, sideY * half);
        }

        return [.. corners];
    }

    /// <summary>Gives the ground point of a view direction, for an unturned camera at distance 1 that looks at the origin.</summary>
    /// <remarks>
    /// <para>Purpose: The one piece of geometry behind the footprint and the pointer's ground. A direction is given by its tangents across and up the view, so the window's shape does not matter.</para>
    /// <para>When to use: By the footprint and by <see cref="CameraPose.AnchoredTarget"/>.</para>
    /// <para>Expected outcome: An (X, Z) point, where north is negative Z. The direction must be below the horizon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tiltDegrees">The camera's tilt.</param>
    /// <param name="across">The tangent of the direction's angle to the right of the middle.</param>
    /// <param name="up">The tangent of the direction's angle above the middle.</param>
    public static (double X, double Z) UnitGround(double tiltDegrees, double across, double up)
    {
        double tilt = tiltDegrees * Math.PI / 180.0;
        double sin = Math.Sin(tilt);
        double cos = Math.Cos(tilt);

        // View direction f = (0, -sin, -cos), right = (1, 0, 0), up = (0, cos, -sin).
        double t = sin / (sin - (up * cos));
        return (across * t, cos - (t * (cos + (up * sin))));
    }

    /// <summary>Gives the view direction that shows a ground point, the inverse of <see cref="UnitGround"/>.</summary>
    /// <remarks>
    /// <para>Purpose: A zoom toward the pointer finds the pointer's direction from the ground under it.</para>
    /// <para>When to use: By <see cref="CameraPose.AnchoredTarget"/>.</para>
    /// <para>Expected outcome: The tangents across and up the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tiltDegrees">The camera's tilt.</param>
    /// <param name="x">The ground X, for an unturned camera at distance 1 that looks at the origin.</param>
    /// <param name="z">The ground Z, on the same terms.</param>
    public static (double Across, double Up) TangentsOf(double tiltDegrees, double x, double z)
    {
        double tilt = tiltDegrees * Math.PI / 180.0;
        double sin = Math.Sin(tilt);
        double cos = Math.Cos(tilt);
        double up = -(z * sin) / (1.0 - (z * cos));
        double t = sin / (sin - (up * cos));
        return (x / t, up);
    }

    /// <summary>Gives the ground point that a pixel of the window shows.</summary>
    /// <remarks>
    /// <para>Purpose: The same geometry as the footprint's corners, for any point of the window. The tests use it to check that a zoom keeps the ground under the pointer, and the ground that a pixel shows lies at a distance from the target in proportion to the camera's distance.</para>
    /// <para>When to use: With a pose, the window's aspect and a pixel as shares from the middle,.</para>
    /// <para>Expected outcome: A world point on the ground plane. The pixel must be below the horizon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width over its height.</param>
    /// <param name="sideX">The pixel's share to the right of the middle, from -1 to 1.</param>
    /// <param name="sideY">The pixel's share above the middle, from -1 to 1.</param>
    public static (double X, double Z) GroundAt(CameraPose pose, double aspect, double sideX, double sideY)
    {
        double half = Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0);
        (double x, double z) = UnitGround(pose.Tilt, sideX * half * aspect, sideY * half);
        (double rx, double rz) = CameraPose.Rotate(x * pose.Distance, z * pose.Distance, pose.RotationDegrees);
        return (pose.TargetX + rx, pose.TargetZ + rz);
    }

    /// <summary>Gives the corners of the footprint of a pose.</summary>
    /// <remarks>
    /// <para>Purpose: Scales the unit footprint by the distance, turns it, and moves it to the target.</para>
    /// <para>When to use: Whenever the camera or the window changes.</para>
    /// <para>Expected outcome: Four world points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public static ImmutableArray<(double X, double Z)> Corners(CameraPose pose, double aspect)
    {
        ImmutableArray<(double X, double Z)>.Builder result = ImmutableArray.CreateBuilder<(double, double)>(4);
        foreach ((double x, double z) in Unit(aspect, pose.Tilt))
        {
            (double rx, double rz) = CameraPose.Rotate(x * pose.Distance, z * pose.Distance, pose.RotationDegrees);
            result.Add((pose.TargetX + rx, pose.TargetZ + rz));
        }

        return result.MoveToImmutable();
    }

    /// <summary>Gives the distance from the camera to the farthest corner of its footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Ground farther away than the far plane is not drawn, and the widest view of a large region in a tall window reaches more than 2,000 units. The camera sets its far plane from this, so it does not depend on a fixed number. The turn and the target do not change it.</para>
    /// <para>When to use: When the camera's distance or the window's shape changes.</para>
    /// <para>Expected outcome: A distance greater than the camera's own, in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public static double FarthestDistance(double distance, double aspect)
    {
        var pose = new CameraPose(0.0, 0.0, distance, 0.0);
        (double x, double y, double z) = pose.Position();
        return Corners(pose, aspect).Max(corner => Math.Sqrt(Math.Pow(corner.X - x, 2) + (y * y) + Math.Pow(corner.Z - z, 2)));
    }

    /// <summary>Gives the X halfway between the westernmost and easternmost corner.</summary>
    /// <remarks>
    /// <para>Purpose: The middle that endless scrolling centres on. The camera's target is the wrong choice, because a turned camera sees farther ahead of it than behind it.</para>
    /// <para>When to use: To place the columns of a wrapping map.</para>
    /// <para>Expected outcome: A world X.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    public static double MiddleX(CameraPose pose, double aspect)
    {
        ImmutableArray<(double X, double Z)> corners = Corners(pose, aspect);
        return (corners.Min(corner => corner.X) + corners.Max(corner => corner.X)) / 2.0;
    }
}
