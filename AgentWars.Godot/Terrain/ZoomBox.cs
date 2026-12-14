using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The rectangle that a Shift-drag draws on the map.</summary>
/// <remarks>
/// <para>Purpose: The reference's map is a Leaflet map, whose box zoom draws a dotted blue rectangle with a half-white fill while Shift is held and the pointer is dragged, and zooms to it on release. This draws the same rectangle.</para>
/// <para>When to use: The camera rig adds one in a canvas layer, shows it while the drag runs and hides it on release.</para>
/// <para>Expected outcome: A rectangle between two window positions, or nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ZoomBox : Control
{
    /// <summary>Leaflet's box color, #38f.</summary>
    private static readonly Color Edge = new(0.2f, 0.5333f, 1f);

    /// <summary>The rectangle on screen, or null when none is drawn.</summary>
    private Rect2? _rect;

    /// <summary>Lets the pointer through to the map.</summary>
    /// <remarks>
    /// <para>Purpose: The box is only a picture.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The box fills the window and takes no input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Draws the rectangle between two positions.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the pointer during the drag.</para>
    /// <para>When to use: On each motion of the drag.</para>
    /// <para>Expected outcome: The rectangle shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">Where the drag began.</param>
    /// <param name="to">Where the pointer is now.</param>
    public void Show(Vector2 from, Vector2 to)
    {
        _rect = new Rect2(from, Vector2.Zero).Expand(to);
        QueueRedraw();
    }

    /// <summary>Removes the rectangle.</summary>
    /// <remarks>
    /// <para>Purpose: The drag ended or was cancelled.</para>
    /// <para>When to use: On release and on Escape.</para>
    /// <para>Expected outcome: Nothing is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        if (_rect is not null)
        {
            _rect = null;
            QueueRedraw();
        }
    }

    /// <summary>Draws the rectangle.</summary>
    /// <remarks>
    /// <para>Purpose: A half-white fill and a dotted 2 px edge.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The box, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        if (_rect is not { } rect)
        {
            return;
        }

        DrawRect(rect, new Color(1f, 1f, 1f, 0.5f));
        Vector2 a = rect.Position;
        Vector2 b = rect.End;
        foreach ((Vector2 start, Vector2 end) in new[] { (a, new Vector2(b.X, a.Y)), (new Vector2(b.X, a.Y), b), (b, new Vector2(a.X, b.Y)), (new Vector2(a.X, b.Y), a) })
        {
            DrawDashedLine(start, end, Edge, 2f, 2f);
        }
    }
}
