using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The map camera and its input.</summary>
/// <remarks>
/// <para>Purpose: Applies a <see cref="CameraPose"/> to a <c>Camera3D</c> and changes it from input: the wheel zooms, dragging with the left button pans so that the grabbed ground point stays under the pointer (on the plane at height 0), Q and E rotate while held, and Home resets. A press that moves less than 5 pixels is a click. The limits are worked out again whenever the viewport changes shape, and the distance is brought inside them in the same frame.</para>
/// <para>When to use: Add one under the map view, call <see cref="Configure"/> after a map loads, and read <see cref="Pose"/> and <see cref="Aspect"/> each frame.</para>
/// <para>Expected outcome: The camera looks at the target from the pose's distance at the pose's tilt (55 degrees up close, straight down at the widest views), with a near plane of 1 unit and a far plane just beyond the farthest ground in view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class CameraRig : Node3D
{
    /// <summary>The movement in pixels below which a press is a click.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a click from the start of a drag.</para>
    /// <para>When to use: By the input handler.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float ClickPixels = 5f;

    /// <summary>Whether Q and E turn the camera.</summary>
    /// <remarks>
    /// <para>Purpose: The player's Rotation setting. Home still resets when it is off.</para>
    /// <para>When to use: Set by the client from the settings.</para>
    /// <para>Expected outcome: True by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RotationOn { get; set; } = true;

    /// <summary>Tells whether a dialog takes the keyboard from the map.</summary>
    /// <remarks>
    /// <para>Purpose: While the charts dialog is open, Q, E and the pan keys do nothing.</para>
    /// <para>When to use: Set once by the match screen.</para>
    /// <para>Expected outcome: Null leaves the keys on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? KeysBlocked { get; set; }

    /// <summary>The rotation speed while Q or E is held, in degrees a second.</summary>
    /// <remarks>
    /// <para>Purpose: The player's Rotation speed setting.</para>
    /// <para>When to use: Set by the client from the settings.</para>
    /// <para>Expected outcome: 60 by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double DegreesPerSecond { get; set; } = AgentWars.Presentation.Settings.RotationSteps.NormalDegreesPerSecond;

    /// <summary>The camera node.</summary>
    /// <remarks>
    /// <para>Purpose: The engine camera that the pose drives.</para>
    /// <para>When to use: By the handlers.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Camera3D _camera = null!;

    /// <summary>The limits for the current map and window shape.</summary>
    /// <remarks>
    /// <para>Purpose: Clamp the pose.</para>
    /// <para>When to use: By every change of the pose.</para>
    /// <para>Expected outcome: Null before <see cref="Configure"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CameraLimits? _limits;

    /// <summary>The view that Home returns to.</summary>
    /// <remarks>
    /// <para>Purpose: The starting view.</para>
    /// <para>When to use: On Home.</para>
    /// <para>Expected outcome: Set by <see cref="Configure"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CameraHome _home;

    /// <summary>The ground point that a drag grabbed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps it under the pointer while dragging.</para>
    /// <para>When to use: By the drag handler.</para>
    /// <para>Expected outcome: Null when not dragging.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Vector3? _grabbed;

    /// <summary>Where the left button went down, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Measures how far a press moved.</para>
    /// <para>When to use: By the click test.</para>
    /// <para>Expected outcome: Null when the button is up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Vector2? _pressedAt;

    /// <summary>Whether the press has moved far enough to be a drag.</summary>
    /// <remarks>
    /// <para>Purpose: A drag is not a click.</para>
    /// <para>When to use: By the click test.</para>
    /// <para>Expected outcome: False after a release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _moved;

    /// <summary>The window's width divided by its height at the last check.</summary>
    /// <remarks>
    /// <para>Purpose: Detects a change of shape. Kept while the window has no size.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 16:9 until a size is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private double _aspect = 16.0 / 9.0;

    /// <summary>Whether the press that is held was the second press of a double-click.</summary>
    /// <remarks>
    /// <para>Purpose: The release that follows reports the double-click to the map input.</para>
    /// <para>When to use: Set on a left press and read on its release.</para>
    /// <para>Expected outcome: False when no button is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _pressedTwice;

    /// <summary>The glide that is running, with its clock.</summary>
    /// <remarks>
    /// <para>Purpose: The wheel, Home, the box zoom and the fit to units glide to their pose. A drag, the arrow keys, <see cref="Configure"/> and <see cref="Restore"/> drop it.</para>
    /// <para>When to use: By <see cref="_Process"/> and the moves that glide.</para>
    /// <para>Expected outcome: Not running when the camera is still.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CameraGlider _glider = new() { IsInstant = static () => Chrome.MotionSetting.Reduced };

    /// <summary>The Shift-drag zoom box.</summary>
    private ZoomBoxDrag _boxDrag = null!;

    /// <summary>The canvas layer that holds the zoom box's rectangle.</summary>
    private readonly CanvasLayer _boxLayer = new() { Layer = 2, Name = "ZoomBoxLayer" };

    /// <summary>When and where the last left press was, unless it was itself a double-click.</summary>
    /// <remarks>
    /// <para>Purpose: Injected and fast presses do not always carry the engine's double-click flag, so the rig also treats a press within 400 ms and 6 pixels of the last as the second of a double-click.</para>
    /// <para>When to use: Set and read on each left press.</para>
    /// <para>Expected outcome: Null after a double-click.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (long Ms, Vector2 At)? _lastPress;

    /// <summary>Raised when the left button goes down.</summary>
    /// <remarks>
    /// <para>Purpose: The map input keeps the gesture's snapshot from the press, before it is known whether the press is a click or a drag.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the position, modifier and time of the press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal event Action<MapPress>? Pressed;

    /// <summary>Raised when a left press ends without becoming a drag.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the map input the click with its modifier and its double-click flag. <see cref="Clicked"/> stays for the map proof.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the facts of the press that started the click.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal event Action<MapPress>? ClickedWith;

    /// <summary>Raised when the right button goes down.</summary>
    /// <remarks>
    /// <para>Purpose: A right-click on the map clears the selection.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the position of the press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<Vector2>? RightClicked;

    /// <summary>Raised when a press ends without moving more than 5 pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the map view select a hex.</para>
    /// <para>When to use: Subscribe in the map view and unsubscribe in <c>_ExitTree</c>.</para>
    /// <para>Expected outcome: The pointer position in the viewport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<Vector2>? Clicked;

    /// <summary>The pose now.</summary>
    /// <remarks>
    /// <para>Purpose: Read by the terrain scroll and the light.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A pose inside the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CameraPose Pose { get; private set; }

    /// <summary>The window's width divided by its height.</summary>
    /// <remarks>
    /// <para>Purpose: Read by the footprint.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Aspect => _aspect;

    /// <summary>Creates the camera.</summary>
    /// <remarks>
    /// <para>Purpose: A vertical field of view of 45 degrees and a near plane of 1 unit. The far plane is set by <see cref="Apply"/>.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A current camera under this node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _camera = new Camera3D { Name = "Camera", Near = 1f, Fov = (float)CameraPose.FieldOfViewDegrees, KeepAspect = Camera3D.KeepAspectEnum.Height, Current = true };
        AddChild(_camera);
        var zoomBox = new ZoomBox { Name = "ZoomBox" };
        _boxLayer.AddChild(zoomBox);
        AddChild(_boxLayer);
        _boxDrag = new ZoomBoxDrag(zoomBox);
    }

    /// <summary>Sets the map's size and the first pose.</summary>
    /// <remarks>
    /// <para>Purpose: Works out the limits for the window and applies the pose.</para>
    /// <para>When to use: After a map or battle loads.</para>
    /// <para>Expected outcome: The pose is inside the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The map's width in world units.</param>
    /// <param name="worldDepth">The map's depth in world units.</param>
    /// <param name="wraps">Whether the map wraps.</param>
    /// <param name="view">The view name: wide, middle or close.</param>
    /// <param name="target">The ground point to look at, X then Z.</param>
    /// <param name="turn">The starting rotation in degrees.</param>
    public void Configure(double worldWidth, double worldDepth, bool wraps, string view, (double X, double Z) target, double turn)
    {
        UpdateAspect();
        _limits = new CameraLimits(worldWidth, worldDepth, wraps, _aspect);
        _home = new CameraHome(view, target.X, target.Z, turn);
        _glider.Cancel();
        Apply(_home.PoseIn(_limits));
    }

    /// <summary>Saves the camera state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the strategic view while a battle uses the camera.</para>
    /// <para>When to use: Before a battle opens.</para>
    /// <para>Expected outcome: The state of the map's limits, home and pose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal CameraState Capture() => new(_limits!.WorldWidth, _limits.WorldDepth, _limits.Wraps, _home, Pose);

    /// <summary>Restores a saved camera state.</summary>
    /// <remarks>
    /// <para>Purpose: Returns to the same view of the strategic map. The limits are worked out again for the window's current shape.</para>
    /// <para>When to use: When a battle closes.</para>
    /// <para>Expected outcome: The saved pose, brought inside the current limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The saved state.</param>
    internal void Restore(CameraState state)
    {
        UpdateAspect();
        _limits = new CameraLimits(state.WorldWidth, state.WorldDepth, state.Wraps, _aspect);
        _home = state.Home;
        _glider.Cancel();
        Apply(state.Pose.WithDistance(state.Pose.Distance, _limits).ClampedTo(_limits));
    }

    /// <summary>Glides back to a saved camera state.</summary>
    /// <remarks>
    /// <para>Purpose: The same end as <see cref="Restore"/>, reached by a glide.</para>
    /// <para>When to use: When playback leaves a past battle.</para>
    /// <para>Expected outcome: The camera glides to the saved pose, inside the current limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The saved state.</param>
    internal void GlideBack(CameraState state)
    {
        UpdateAspect();
        _limits = new CameraLimits(state.WorldWidth, state.WorldDepth, state.Wraps, _aspect);
        _home = state.Home;
        GlideTo(state.Pose.WithDistance(state.Pose.Distance, _limits).ClampedTo(_limits));
    }

    /// <summary>Ends a glide that runs at its target, at once.</summary>
    /// <remarks>
    /// <para>Purpose: A move that must start where another would have ended.</para>
    /// <para>When to use: Right after a move that glides.</para>
    /// <para>Expected outcome: The camera stands at the glide's end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal void Settle()
    {
        if (_limits is not null)
        {
            Apply(_glider.Step(Pose, CameraGlide.FitSeconds * 2.0, 0.0, _limits));
        }
    }

    /// <summary>Glides the camera to show a fitted area, keeping its turn.</summary>
    /// <remarks>
    /// <para>Purpose: The automatic frame of an observer's turn shows the box around the units inside the part of the window that the chrome leaves open, and glides there. <see cref="OutlineFit"/> projects the box through the tilted camera, so its near corners stay on the screen too. With keepZoom only the target moves, to the box's middle.</para>
    /// <para>When to use: When the map frames the units or goes to a hex.</para>
    /// <para>Expected outcome: The camera glides by the shortest way to the pose that shows the whole box, within the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fit">The area to show.</param>
    /// <param name="area">The part of the window to show it in.</param>
    /// <param name="keepZoom">Whether to keep the camera's distance and only move its target.</param>
    internal void FitTo(UnitFit fit, VisibleMapArea area, bool keepZoom = false)
    {
        Vector2 window = GetViewport().GetVisibleRect().Size;
        if (_limits is { } limits && (keepZoom ? Pose with { TargetX = fit.X, TargetZ = fit.Z } : OutlineFit.PoseFor(fit.Outline, fit.Cells, Pose.RotationDegrees, (window.X, window.Y), area, limits)) is { } pose)
        {
            GlideTo(pose.ClampedTo(limits));
        }
    }

    /// <summary>Starts a glide to a pose by the shortest way.</summary>
    /// <remarks>
    /// <para>Purpose: Home, the box zoom and the fit to units glide for 0.45 seconds, easing in and out.</para>
    /// <para>When to use: By those moves.</para>
    /// <para>Expected outcome: The camera reaches the pose, inside the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose to reach.</param>
    private void GlideTo(CameraPose pose)
    {
        if (_limits is not null)
        {
            _glider.Start(CameraGlide.Between(Pose, pose, CameraGlide.FitSeconds, CameraEase.EaseInOut, _limits));
        }
    }

    /// <summary>Moves the camera's target on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the frame time measurement pan the view without a mouse.</para>
    /// <para>When to use: Each frame during a measurement.</para>
    /// <para>Expected outcome: The target moves by the amounts, kept inside the limits. A glide that runs moves with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The world X to add.</param>
    /// <param name="z">The world Z to add.</param>
    public void Nudge(double x, double z)
    {
        if (_limits is not null)
        {
            _glider.Shift(x, z);
            Apply((Pose with { TargetX = Pose.TargetX + x, TargetZ = Pose.TargetZ + z }).ClampedTo(_limits));
        }
    }

    /// <summary>Handles the keys that turn the camera and the changes of the window's shape.</summary>
    /// <remarks>
    /// <para>Purpose: Q and E rotate while held, and a new window shape gives new limits.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The pose follows the keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_limits is null)
        {
            return;
        }

        bool reshaped = UpdateAspect();
        CameraPose pose = Pose;
        if (reshaped)
        {
            _limits = new CameraLimits(_limits.WorldWidth, _limits.WorldDepth, _limits.Wraps, _aspect);
            pose = pose.WithDistance(pose.Distance, _limits).ClampedTo(_limits);
        }

        Control? focus = GetViewport().GuiGetFocusOwner();
        bool typing = focus is LineEdit or TextEdit || KeysBlocked?.Invoke() == true;
        double turn = typing || !RotationOn ? 0.0 : (Input.IsKeyPressed(Key.E) ? 1.0 : 0.0) - (Input.IsKeyPressed(Key.Q) ? 1.0 : 0.0);
        pose = _glider.Step(pose, delta, turn * DegreesPerSecond * delta, _limits);
        CameraPose panned = typing ? pose : KeyPan.Step(pose, _limits, delta, focus is not global::Godot.Range);
        if (panned != pose)
        {
            _glider.Cancel();
            pose = panned;
        }

        if (pose != Pose || reshaped)
        {
            Apply(pose);
        }
    }

    /// <summary>Handles the wheel, the drag, the click and Home.</summary>
    /// <remarks>
    /// <para>Purpose: The camera's input.</para>
    /// <para>When to use: Called by the engine for input that nothing else used.</para>
    /// <para>Expected outcome: The pose changes, or <see cref="Clicked"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_limits is null)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } wheel:
                ZoomAt(-1, wheel.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } wheel:
                ZoomAt(1, wheel.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                HandleButton(button);
                break;
            case InputEventMouseMotion motion when _pressedAt is Vector2 start:
                HandleDrag(motion, start);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } right:
                RightClicked?.Invoke(right.Position);
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Escape } when _boxDrag.Armed:
                _boxDrag.Cancel();
                _pressedAt = null;
                _moved = false;
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Home }:
                GlideTo(_home.PoseIn(_limits));
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Equal or Key.Plus or Key.KpAdd }:
                ZoomAt(-1, null);
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Minus or Key.KpSubtract }:
                ZoomAt(1, null);
                break;
            default:
                break;
        }
    }

    /// <summary>Glides one wheel step toward the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: The ground point under the pointer stays under it, as in the reference, while the zoom eases over 0.18 seconds. A pointer above the horizon, or none, zooms on the middle of the view. A step during a wheel glide starts from the pose now and adds to where that glide was going, so quick steps add up.</para>
    /// <para>When to use: On a wheel step.</para>
    /// <para>Expected outcome: The camera is closer or farther, within its limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">Negative zooms in, positive out.</param>
    /// <param name="pointer">The window position of the pointer, or null for the keys.</param>
    private void ZoomAt(int steps, Vector2? pointer)
    {
        if (_limits is null)
        {
            return;
        }

        double from = _glider.ZoomEnd ?? Pose.Distance;
        (double x, double z) = pointer is Vector2 at && GroundUnder(at) is Vector3 ground ? (ground.X, ground.Z) : (Pose.TargetX, Pose.TargetZ);
        _glider.Start(CameraGlide.ZoomAround(Pose, from * Math.Pow(CameraPose.WheelFactor, steps), x, z, CameraGlide.WheelSeconds, _limits));
    }

    /// <summary>Gives the ray under a viewport position, in world space.</summary>
    /// <remarks>
    /// <para>Purpose: Layers pick hexes with it. The numbers are doubles, and the picker accepts any X on a wrapping map.</para>
    /// <para>When to use: On a click.</para>
    /// <para>Expected outcome: The ray from the camera through the position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The position in the viewport.</param>
    public GroundRayStart RayAt(Vector2 screen)
    {
        Vector3 origin = _camera.ProjectRayOrigin(screen);
        Vector3 direction = _camera.ProjectRayNormal(screen);
        return new GroundRayStart(origin.X, origin.Y, origin.Z, direction.X, direction.Y, direction.Z);
    }

    /// <summary>The distance of the opening view.</summary>
    /// <remarks>
    /// <para>Purpose: The battle markers on contested hexes show once the camera is a zoom level closer than the opening view.</para>
    /// <para>When to use: Each frame that the markers are placed.</para>
    /// <para>Expected outcome: The opening distance, or the largest number before the map is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double OpeningDistance => _limits is null ? double.MaxValue : CameraFit.Opening(_limits);

    /// <summary>Gives where a world point is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips and markers follow their hex on the screen.</para>
    /// <para>When to use: Each frame that a chip or marker shows.</para>
    /// <para>Expected outcome: The viewport position, or null when the point is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The point in world space.</param>
    public Vector2? ScreenOf(Vector3 world) => _camera.IsPositionBehind(world) ? null : _camera.UnprojectPosition(world);

    /// <summary>The camera's up direction in world space.</summary>
    /// <remarks>
    /// <para>Purpose: Its level part, turned back, points from the ground toward the camera, which gives the near edge of a piece's underside.</para>
    /// <para>When to use: When something is placed under a piece.</para>
    /// <para>Expected outcome: A unit vector.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Vector3 Up => _camera.GlobalTransform.Basis.Y;

    /// <summary>Starts or ends a press of the left button.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the grabbed ground point, and raises <see cref="Clicked"/> on a release that did not move.</para>
    /// <para>When to use: By <see cref="_UnhandledInput"/>.</para>
    /// <para>Expected outcome: The press state is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button event.</param>
    private void HandleButton(InputEventMouseButton button)
    {
        if (button.Pressed)
        {
            _pressedAt = button.Position;
            long now = (long)Time.GetTicksMsec();
            _pressedTwice = button.DoubleClick || (_lastPress is { } last && now - last.Ms <= 400 && Math.Abs(button.Position.X - last.At.X) <= 6f && Math.Abs(button.Position.Y - last.At.Y) <= 6f);
            _lastPress = _pressedTwice ? null : (now, button.Position);
            _moved = false;
            _boxDrag.Press(button.ShiftPressed);
            Pressed?.Invoke(PressOf(button));
            _grabbed = GroundUnder(button.Position);
            return;
        }

        if (_boxDrag.Armed && _moved && _pressedAt is Vector2 from && _limits is not null && _boxDrag.Release(from, button.Position, GetViewport().GetVisibleRect().Size, GroundUnder, Pose, _limits) is { } boxed)
        {
            GlideTo(boxed);
        }

        _boxDrag.Cancel();
        bool click = _pressedAt is not null && !_moved;
        _pressedAt = null;
        _grabbed = null;
        _moved = false;
        if (click)
        {
            Clicked?.Invoke(button.Position);
            ClickedWith?.Invoke(PressOf(button) with { DoubleClick = _pressedTwice });
        }

        _pressedTwice = false;
    }

    /// <summary>Pans so that the grabbed point stays under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: Dragging moves the ground with the pointer.</para>
    /// <para>When to use: By <see cref="_UnhandledInput"/> while the button is down.</para>
    /// <para>Expected outcome: The target moves by the difference of the two ground points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="motion">The motion event.</param>
    /// <param name="start">Where the press began.</param>
    private void HandleDrag(InputEventMouseMotion motion, Vector2 start)
    {
        if (!_moved && motion.Position.DistanceTo(start) < ClickPixels)
        {
            return;
        }

        _moved = true;
        _glider.Cancel();
        if (_boxDrag.Armed)
        {
            _boxDrag.Drag(start, motion.Position);
            return;
        }

        if (_grabbed is not Vector3 grabbed || GroundUnder(motion.Position) is not Vector3 now || _limits is null)
        {
            return;
        }

        CameraPose pose = Pose with { TargetX = Pose.TargetX + grabbed.X - now.X, TargetZ = Pose.TargetZ + grabbed.Z - now.Z };
        Apply(pose.ClampedTo(_limits));
    }

    /// <summary>Describes a left button event for the map input.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the position, Shift, time and double-click flag of an event in one value.</para>
    /// <para>When to use: On a press and on its release.</para>
    /// <para>Expected outcome: A press with the engine's tick count as its time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button event.</param>
    private static MapPress PressOf(InputEventMouseButton button) => new(button.Position, button.ShiftPressed, (long)Time.GetTicksMsec(), button.DoubleClick);

    /// <summary>Finds the point on the plane at height 0 under a viewport position.</summary>
    /// <remarks>
    /// <para>Purpose: The ground point for panning.</para>
    /// <para>When to use: By the drag handlers.</para>
    /// <para>Expected outcome: The point, or null when the ray misses the plane.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The viewport position.</param>
    private Vector3? GroundUnder(Vector2 screen) => new Plane(Vector3.Up, 0f).IntersectsRay(_camera.ProjectRayOrigin(screen), _camera.ProjectRayNormal(screen));

    /// <summary>Reads the viewport's shape, keeping the last one when it has no size.</summary>
    /// <remarks>
    /// <para>Purpose: A minimized window has no size, and the limit must not be worked out for it.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: <c>_aspect</c> holds the shape, and the result tells whether it changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool UpdateAspect()
    {
        double previous = _aspect;
        Vector2 size = GetViewport().GetVisibleRect().Size;
        _aspect = size.X > 0f && size.Y > 0f ? size.X / size.Y : _aspect;
        return Math.Abs(previous - _aspect) > 1e-9;
    }

    /// <summary>Applies a pose to the camera node.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the camera to the pose's position, looks at the target with the level direction ahead as its up, which also holds when it looks straight down, and puts the far plane 10 percent beyond the farthest corner of the view, so the widest view of any map in any window shape is drawn to its edge.</para>
    /// <para>When to use: After every change of the pose.</para>
    /// <para>Expected outcome: <see cref="Pose"/> equals the pose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose.</param>
    private void Apply(CameraPose pose)
    {
        Pose = pose;
        (double x, double y, double z) = pose.Position();
        _camera.Position = new Vector3((float)x, (float)y, (float)z);
        _camera.LookAt(new Vector3((float)pose.TargetX, 0f, (float)pose.TargetZ), new Vector3(-Mathf.Sin(Mathf.DegToRad((float)pose.RotationDegrees)), 0f, -Mathf.Cos(Mathf.DegToRad((float)pose.RotationDegrees))));
        _camera.Far = (float)(CameraFootprint.FarthestDistance(pose.Distance, _aspect) * 1.1);
    }
}
