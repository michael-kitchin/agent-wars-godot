using AgentWars.Core.Geometry;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The invisible button over one offered build panel.</summary>
/// <remarks>
/// <para>Purpose: A panel is drawn in the world, and this button gives it a press, a tip and the hand of any button. It takes a point only on the panel's face where no piece and no other panel is nearer, and it passes a drag on to the camera, so the map still pans when the drag starts on a panel.</para>
/// <para>When to use: By <see cref="BuildMarkerLayer"/> for each marker.</para>
/// <para>Expected outcome: A press that was not a drag raises the engine's pressed signal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildMarkerButton : Button
{
    /// <summary>The hex that the button stands for.</summary>
    public HexCell Cell { get; set; }

    /// <summary>Tells whether a point of the window is on this button's panel.</summary>
    public Func<HexCell, Vector2, bool>? Takes { get; set; }

    /// <summary>The camera, which a drag that starts here moves.</summary>
    public CameraRig? Rig { get; set; }

    /// <summary>How far a press must move, in pixels, to be a drag and not a click, as on the map.</summary>
    private const float ClickPixels = 5f;

    /// <summary>Where the left button went down, or null while it is up.</summary>
    private Vector2? _from;

    /// <summary>The ground point that the press took hold of.</summary>
    private Vector2? _grabbed;

    /// <summary>Whether the press that is ending dragged the map, so it is no press of the panel.</summary>
    public bool Dragged { get; private set; }

    /// <summary>Tells Godot whether the button holds a point.</summary>
    /// <remarks>
    /// <para>Purpose: A press falls through where the panel's face is not the nearest thing. The engine asks every visible button on each mouse move, so the button's box is tested before the ray is cast.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: True only inside the box and where <see cref="Takes"/> agrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point, in the button's own coordinates.</param>
    public override bool _HasPoint(Vector2 point) => new Rect2(Vector2.Zero, Size).HasPoint(point) && Takes?.Invoke(Cell, GetGlobalTransform() * point) == true;

    /// <summary>Pans the map with a drag of the left button, so that the ground that was grabbed stays under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: The other mouse buttons and the wheel go on to the camera, so a right-click over a panel still clears the selection and the wheel still zooms.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A drag pans, and other buttons act as on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input.</param>
    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: not MouseButton.Left } other when Rig is { } rig:
                // The camera reads window positions, and a control's events carry its own.
                var copy = (InputEventMouseButton)other.Duplicate();
                copy.Position = other.GlobalPosition;
                AcceptEvent();
                rig._UnhandledInput(copy);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                _from = press.GlobalPosition;
                _grabbed = GroundUnder(press.GlobalPosition);
                Dragged = false;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left }:
                _from = null;
                break;
            case InputEventMouseMotion motion when _from is { } from && (Dragged || motion.GlobalPosition.DistanceTo(from) >= ClickPixels):
                Dragged = true;
                if (_grabbed is { } grabbed && GroundUnder(motion.GlobalPosition) is { } now)
                {
                    Rig?.Nudge(grabbed.X - now.X, grabbed.Y - now.Y);
                }

                break;
            default:
                break;
        }
    }

    /// <summary>The point of the ground plane, as world X and Z, under a point of the window.</summary>
    private Vector2? GroundUnder(Vector2 screen)
    {
        if (Rig is null)
        {
            return null;
        }

        GroundRayStart ray = Rig.RayAt(screen);
        if (ray.DirectionY >= 0.0)
        {
            return null;
        }

        double along = -ray.OriginY / ray.DirectionY;
        return new Vector2((float)(ray.OriginX + (ray.DirectionX * along)), (float)(ray.OriginZ + (ray.DirectionZ * along)));
    }
}
