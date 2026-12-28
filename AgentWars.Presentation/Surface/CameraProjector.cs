namespace AgentWars.Presentation.Surface;

/// <summary>Turns a point of the world into a point of the screen, as the map's camera does.</summary>
/// <remarks>
/// <para>Purpose: The placement of names works on screen pixels, off the main thread, so it cannot ask the engine's camera. This does the same arithmetic from the camera's pose: a pinhole at the pose's position, looking at the target with the world's up, a vertical field of view of 45 degrees and a near plane of 1 unit.</para>
/// <para>When to use: Once for each frame of names, built from the pose, the aspect and the viewport's height.</para>
/// <para>Expected outcome: Pixels from the viewport's top left, or nothing for a point behind the near plane.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CameraProjector
{
    /// <summary>The camera's near plane, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: A point nearer than this along the view direction is not drawn.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: 1, as the rig sets it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double NearPlane = 1.0;

    /// <summary>The camera's position.</summary>
    /// <remarks>
    /// <para>Purpose: The origin of every view vector.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: The pose's position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly (double X, double Y, double Z) _position;

    /// <summary>The view direction, unit length.</summary>
    /// <remarks>
    /// <para>Purpose: Depth along it decides what is in front.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: From the camera to the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly (double X, double Y, double Z) _forward;

    /// <summary>The camera's right direction, unit length.</summary>
    /// <remarks>
    /// <para>Purpose: Screen x grows along it.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: Forward crossed with the world's up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly (double X, double Y, double Z) _right;

    /// <summary>The camera's up direction, unit length.</summary>
    /// <remarks>
    /// <para>Purpose: Screen y shrinks along it.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: Right crossed with forward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly (double X, double Y, double Z) _up;

    /// <summary>The tangent of half the vertical field of view.</summary>
    /// <remarks>
    /// <para>Purpose: Scales the view vector to normalized screen coordinates.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: tan(22.5 degrees).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _halfTan = Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0);

    /// <summary>The viewport's width in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Normalized x becomes pixels with it.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: The aspect times the height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _width;

    /// <summary>The viewport's height in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Normalized y becomes pixels with it.</para>
    /// <para>When to use: By <see cref="Project"/>.</para>
    /// <para>Expected outcome: The height that the caller gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _height;

    /// <summary>Makes a projector for a camera pose.</summary>
    /// <remarks>
    /// <para>Purpose: Works out the camera's axes once.</para>
    /// <para>When to use: Once for each frame of names.</para>
    /// <para>Expected outcome: A projector for that pose and viewport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="width">The viewport's width in pixels.</param>
    /// <param name="height">The viewport's height in pixels.</param>
    public CameraProjector(CameraPose pose, double width, double height)
    {
        _position = pose.Position();
        _width = width;
        _height = height;
        double fx = pose.TargetX - _position.X;
        double fy = -_position.Y;
        double fz = pose.TargetZ - _position.Z;
        double length = Math.Sqrt((fx * fx) + (fy * fy) + (fz * fz));
        _forward = (fx / length, fy / length, fz / length);
        // right is level and turns with the camera, which also holds when the camera looks straight down; up = right x forward.
        (double rx, double rz) = CameraPose.Rotate(1.0, 0.0, pose.RotationDegrees);
        _right = (rx, 0.0, rz);
        _up = ((_right.Y * _forward.Z) - (_right.Z * _forward.Y), (_right.Z * _forward.X) - (_right.X * _forward.Z), (_right.X * _forward.Y) - (_right.Y * _forward.X));
    }

    /// <summary>Gives the screen point of a world point.</summary>
    /// <remarks>
    /// <para>Purpose: The camera's own arithmetic. The scale is the pixels that one world unit spans across the view at the point's depth.</para>
    /// <para>When to use: For each anchor and each city cell.</para>
    /// <para>Expected outcome: Pixels from the top left, and the scale in pixels for each unit, or null when the point is nearer than the near plane along the view direction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world x.</param>
    /// <param name="y">The world height.</param>
    /// <param name="z">The world z.</param>
    public (double X, double Y, double Scale)? Project(double x, double y, double z)
    {
        double vx = x - _position.X;
        double vy = y - _position.Y;
        double vz = z - _position.Z;
        double depth = (vx * _forward.X) + (vy * _forward.Y) + (vz * _forward.Z);
        if (depth < NearPlane)
        {
            return null;
        }

        double right = (vx * _right.X) + (vy * _right.Y) + (vz * _right.Z);
        double up = (vx * _up.X) + (vy * _up.Y) + (vz * _up.Z);
        double scale = _height / (2.0 * _halfTan * depth);
        return ((_width / 2.0) + (right * scale), (_height / 2.0) - (up * scale), scale);
    }
}
