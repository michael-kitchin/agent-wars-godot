using AgentWars.Core.Geometry;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Follows the pointer over the ground and reports the hex under it.</summary>
/// <remarks>
/// <para>Purpose: Picks the hex under the mouse once for each new pointer position, so a still pointer costs nothing. A pointer over a panel counts as no hex.</para>
/// <para>When to use: <see cref="MapInput"/> owns one and calls <see cref="Update"/> each frame. Tooltips listen to <see cref="Changed"/> later.</para>
/// <para>Expected outcome: <see cref="Changed"/> is raised only when the hex changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MapHover
{
    /// <summary>The camera rig, which turns a pixel into a ray.</summary>
    private readonly CameraRig _rig;

    /// <summary>The terrain scene, for picking the ground.</summary>
    private readonly MapScene _scene;

    /// <summary>Picks the piece under a ray, or null.</summary>
    private readonly Func<GroundRayStart, HexCell?>? _piece;

    /// <summary>The mouse position that was last tested.</summary>
    private Vector2 _lastMouse = new(-1f, -1f);

    /// <summary>Whether no panel covered the pointer when it was last tested.</summary>
    private bool _lastFree;

    /// <summary>Joins the hover to one match map.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what the pick needs.</para>
    /// <para>When to use: Once, when the input is built.</para>
    /// <para>Expected outcome: A hover with no hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="scene">The terrain scene.</param>
    /// <param name="piece">Picks the piece under a ray, or null when the hover has no use for pieces.</param>
    public MapHover(CameraRig rig, MapScene scene, Func<GroundRayStart, HexCell?>? piece = null)
    {
        _rig = rig;
        _scene = scene;
        _piece = piece;
    }

    /// <summary>Raised when the hex under the pointer changes.</summary>
    /// <remarks>
    /// <para>Purpose: The order input shows the route that a double-click would order, and tooltips show a hex.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the new hex, or null when none applies, and the pointer's position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell?, Vector2>? Changed;

    /// <summary>The hex under the pointer, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The order input rebuilds the preview from it after the selection changes.</para>
    /// <para>When to use: Read at any time.</para>
    /// <para>Expected outcome: Null while no hover applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Hex { get; private set; }

    /// <summary>The hex whose piece is under the pointer, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A piece floats above the ground, so the hex under it may be another hex than the piece's.</para>
    /// <para>When to use: Read at any time.</para>
    /// <para>Expected outcome: Null while the pointer is off every piece or over a panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Piece { get; private set; }

    /// <summary>Follows the pointer for one frame.</summary>
    /// <remarks>
    /// <para>Purpose: With the hover active, the hex under the pointer is reported once per new hex. A pointer over a panel counts as no hex.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: <see cref="Changed"/> is raised only when the hex changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The viewport that holds the pointer.</param>
    /// <param name="active">Whether a hover applies now.</param>
    public void Update(Viewport viewport, bool active)
    {
        HexCell? hex = Hex;
        Vector2 mouse = viewport.GetMousePosition();
        bool free = viewport.GuiGetHoveredControl() is null;
        if (!active)
        {
            hex = null;
            Piece = null;
            _lastMouse = new Vector2(-1f, -1f);
        }
        else if (mouse != _lastMouse || free != _lastFree)
        {
            // A panel can come or go under a pointer that stands still, and a hover can start there, so either one picks again.
            _lastMouse = mouse;
            _lastFree = free;
            hex = free ? _scene.PickAt(_rig.RayAt(mouse)) : null;
            Piece = free && _piece is not null ? _piece(_rig.RayAt(mouse)) : null;
        }

        if (hex != Hex)
        {
            Hex = hex;
            Changed?.Invoke(hex, mouse);
        }
    }
}
