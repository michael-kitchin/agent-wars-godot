using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>A tilted camera on a rig that pans over the ground plane and zooms with the wheel.</summary>
/// <remarks>
/// <para>Purpose: Gives the player a view of the board and turns screen positions into plane positions.</para>
/// <para>When to use: It is a child of the main scene, with a <c>Camera</c> child; call <see cref="SetBounds"/> once the board size is known.</para>
/// <para>Expected outcome: WASD or the arrow keys pan the rig, the wheel zooms, and the rig never leaves the bounds.</para>
/// </remarks>
public sealed partial class CameraRig : Node3D
{
    /// <summary>Angle the camera looks down at, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the board at a slant, while every view ray still points at the ground.</para>
    /// <para>When to use: When placing the camera.</para>
    /// <para>Expected outcome: The same tilt at every distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float TiltDegrees = 55f;

    /// <summary>Extra room beyond the board's extent that the rig may pan into.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the edge hexes move toward the middle of the view.</para>
    /// <para>When to use: When the pan limit is set.</para>
    /// <para>Expected outcome: A limit a little beyond the outermost hex center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float PanMargin = 2f;

    /// <summary>The camera that does the viewing and the picking.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every zoom and click.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The rig's <c>Camera</c> child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Camera3D _camera = null!;

    /// <summary>How far the camera sits from the rig's origin along its line of sight.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the zoom level.</para>
    /// <para>When to use: Change it, then call <see cref="ApplyDistance"/>.</para>
    /// <para>Expected outcome: Between the nearest and farthest distance after each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float _distance;

    /// <summary>Farthest the rig may pan from the origin along each axis.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board in reach of the view.</para>
    /// <para>When to use: When the rig moves.</para>
    /// <para>Expected outcome: The margin alone until <see cref="SetBounds"/> adds the board's extent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private float _panLimit = PanMargin;

    /// <summary>How fast the rig pans, in units a second.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the pan speed adjustable in the editor.</para>
    /// <para>When to use: Set it in the scene, or leave the default.</para>
    /// <para>Expected outcome: The same speed at any frame rate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Export]
    public float PanSpeed { get; set; } = 8f;

    /// <summary>How much one wheel notch changes the camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the zoom speed adjustable in the editor.</para>
    /// <para>When to use: Set it in the scene, or leave the default.</para>
    /// <para>Expected outcome: One step closer or farther for each notch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Export]
    public float ZoomStep { get; set; } = 1f;

    /// <summary>Nearest the camera may come to the rig's origin.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the camera above the ground and the token.</para>
    /// <para>When to use: Set it in the scene, below <see cref="FarthestDistance"/>.</para>
    /// <para>Expected outcome: Zooming in stops here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Export]
    public float NearestDistance { get; set; } = 4f;

    /// <summary>Farthest the camera may sit from the rig's origin.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board from shrinking to a dot.</para>
    /// <para>When to use: Set it in the scene, above <see cref="NearestDistance"/>.</para>
    /// <para>Expected outcome: Zooming out stops here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Export]
    public float FarthestDistance { get; set; } = 20f;

    public override void _Ready()
    {
        _camera = GetNode<Camera3D>("Camera");
        _camera.Current = true;
        _distance = (NearestDistance + FarthestDistance) / 2f;
        ApplyDistance();
    }

    public override void _Process(double delta)
    {
        Vector2 direction = Vector2.Zero;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up))
        {
            direction.Y -= 1f;
        }

        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down))
        {
            direction.Y += 1f;
        }

        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left))
        {
            direction.X -= 1f;
        }

        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right))
        {
            direction.X += 1f;
        }

        if (direction == Vector2.Zero)
        {
            return;
        }

        Vector2 step = direction.Normalized() * PanSpeed * (float)delta;
        Position = new Vector3(
            Mathf.Clamp(Position.X + step.X, -_panLimit, _panLimit),
            Position.Y,
            Mathf.Clamp(Position.Z + step.Y, -_panLimit, _panLimit));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } click)
        {
            return;
        }

        if (click.ButtonIndex == MouseButton.WheelUp)
        {
            _distance -= ZoomStep;
        }
        else if (click.ButtonIndex == MouseButton.WheelDown)
        {
            _distance += ZoomStep;
        }
        else
        {
            return;
        }

        ApplyDistance();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Limits how far the rig may pan.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the player from panning away from the board without the rig knowing the board.</para>
    /// <para>When to use: Once after the board is built, with the largest distance of a hex center from the origin.</para>
    /// <para>Expected outcome: The rig clamps to the extent plus a fixed margin on each axis.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The extent is negative or not finite.</exception>
    public void SetBounds(double extent)
    {
        if (!double.IsFinite(extent) || extent < 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(extent), extent, "The extent must be finite and not negative.");
        }

        _panLimit = (float)extent + PanMargin;
        Position = new Vector3(
            Mathf.Clamp(Position.X, -_panLimit, _panLimit),
            Position.Y,
            Mathf.Clamp(Position.Z, -_panLimit, _panLimit));
    }

    /// <summary>Finds where a screen position meets the ground plane.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a click into a point the engine-free logic understands. It casts a ray from the camera and intersects it with the plane at height zero.</para>
    /// <para>When to use: On a mouse click, before asking the layout which hex was hit.</para>
    /// <para>Expected outcome: The plane point, or null when the ray misses the plane, such as when it points at the sky.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlanePoint? PickPlane(Vector2 screenPosition)
    {
        Vector3 origin = _camera.ProjectRayOrigin(screenPosition);
        Vector3 direction = _camera.ProjectRayNormal(screenPosition);
        Vector3? hit = new Plane(Vector3.Up, 0f).IntersectsRay(origin, direction);
        return hit is { } point ? new PlanePoint(point.X, point.Z) : null;
    }

    /// <summary>Clamps the distance and moves the camera to match.</summary>
    /// <remarks>
    /// <para>Purpose: Places the camera on its line of sight at the current distance, looking at the rig's origin.</para>
    /// <para>When to use: After the distance changes.</para>
    /// <para>Expected outcome: The camera sits between the nearest and farthest distances, tilted down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyDistance()
    {
        _distance = Mathf.Clamp(_distance, NearestDistance, FarthestDistance);
        float tilt = Mathf.DegToRad(TiltDegrees);
        _camera.Position = new Vector3(0f, _distance * Mathf.Sin(tilt), _distance * Mathf.Cos(tilt));
        _camera.RotationDegrees = new Vector3(-TiltDegrees, 0f, 0f);
    }
}
