using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The Shift-drag zoom box of the map.</summary>
/// <remarks>
/// <para>Purpose: The reference's map is a Leaflet map, where holding Shift and dragging draws a box and zooms to it on release. This keeps that gesture's state for the camera rig: whether Shift was held at the press, the rectangle on screen, and the pose that the box asks for.</para>
/// <para>When to use: The camera rig builds one, arms it on a left press, feeds it the drag and the release, and cancels it on Escape.</para>
/// <para>Expected outcome: A box is drawn while the drag runs, and the release gives the pose that shows it, or nothing for a box under four pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ZoomBoxDrag
{
    /// <summary>The smallest box, in pixels along each side, that zooms.</summary>
    private const float MinPixels = 4f;

    /// <summary>The rectangle on screen.</summary>
    private readonly ZoomBox _box;

    /// <summary>Builds the gesture over a rectangle control.</summary>
    /// <remarks>
    /// <para>Purpose: The rig adds the control to a canvas layer.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: An idle gesture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The rectangle control.</param>
    public ZoomBoxDrag(ZoomBox box) => _box = box;

    /// <summary>Whether Shift was held at the press, so that a drag draws the box.</summary>
    public bool Armed { get; private set; }

    /// <summary>Notes a left press.</summary>
    /// <remarks>
    /// <para>Purpose: Only a press with Shift held starts a box.</para>
    /// <para>When to use: On each left press.</para>
    /// <para>Expected outcome: <see cref="Armed"/> follows Shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shift">Whether Shift was held.</param>
    public void Press(bool shift) => Armed = shift;

    /// <summary>Draws the box as the pointer moves.</summary>
    /// <remarks>
    /// <para>Purpose: Shows where the zoom will go.</para>
    /// <para>When to use: On each motion past the click distance while armed.</para>
    /// <para>Expected outcome: The rectangle shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">Where the drag began.</param>
    /// <param name="now">Where the pointer is.</param>
    public void Drag(Vector2 start, Vector2 now) => _box.Show(start, now);

    /// <summary>Stops the gesture and removes the rectangle.</summary>
    /// <remarks>
    /// <para>Purpose: Escape cancels it, and a release ends it.</para>
    /// <para>When to use: On Escape and after <see cref="Release"/>.</para>
    /// <para>Expected outcome: Nothing is armed or drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Cancel()
    {
        Armed = false;
        _box.Clear();
    }

    /// <summary>Ends the drag and gives the pose that shows the box.</summary>
    /// <remarks>
    /// <para>Purpose: The box is fitted into the window and its middle becomes the middle of the view.</para>
    /// <para>When to use: When the left button is released after a drag that was armed.</para>
    /// <para>Expected outcome: The pose, or null when the box is under four pixels, the window has no size or the box's middle shows no ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">Where the drag began.</param>
    /// <param name="to">Where it ended.</param>
    /// <param name="window">The window's size.</param>
    /// <param name="groundUnder">Gives the ground point under a window position, or null.</param>
    /// <param name="pose">The current pose.</param>
    /// <param name="limits">The camera's limits.</param>
    public CameraPose? Release(Vector2 from, Vector2 to, Vector2 window, Func<Vector2, Vector3?> groundUnder, CameraPose pose, CameraLimits limits)
    {
        Cancel();
        var box = new Rect2(from, Vector2.Zero).Expand(to);
        if (box.Size.X < MinPixels || box.Size.Y < MinPixels || window.X <= 0f || window.Y <= 0f || groundUnder(box.GetCenter()) is not Vector3 ground)
        {
            return null;
        }

        return pose.BoxZoomed(box.Size.X / window.X, box.Size.Y / window.Y, ground.X, ground.Z, limits);
    }
}
