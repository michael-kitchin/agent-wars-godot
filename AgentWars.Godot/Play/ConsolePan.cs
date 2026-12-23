using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Play;

/// <summary>Moves a map camera's target sideways as the console opens and folds, and turns pixels into ground.</summary>
/// <remarks>
/// <para>Purpose: The reference's map container shrinks when the console opens, so what was in the middle of the window is in the middle of the part that stays visible. The target moves sideways by half the change of the console's width, as the picture is a ground pan.</para>
/// <para>When to use: The match map makes one when it builds its camera, calls <see cref="Follow"/> each frame, and sets <see cref="Shifted"/> to 0 when it frames the camera anew.</para>
/// <para>Expected outcome: The camera's target follows the shift, and <see cref="UnitsPerPixel"/> gives the ground under one pixel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="rig">The camera rig.</param>
internal sealed class ConsolePan(CameraRig rig)
{
    /// <summary>The shift of the picture, in pixels, that the camera's target has been moved for.</summary>
    /// <remarks>
    /// <para>Purpose: Only a change of the shift moves the target. A camera that was framed anew, or restored with its own shift, sets it.</para>
    /// <para>When to use: Read by a capture of the view, set by a framing or a restore.</para>
    /// <para>Expected outcome: 0 at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float Shifted { get; set; }

    /// <summary>Moves the camera's target when the shift changed.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the map's middle in the part of the window that the console does not cover.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The target follows <paramref name="shift"/>. Nothing moves for a change under half a pixel or before the camera has a pose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shift">How far the picture is moved left now, in pixels.</param>
    public void Follow(float shift)
    {
        if (Math.Abs(shift - Shifted) < 0.5f || rig.Pose.Distance <= 0.0)
        {
            return;
        }

        double unitsPerPixel = UnitsPerPixel(Math.Max(1.0, rig.GetViewport().GetVisibleRect().Size.Y));
        (double x, double z) = CameraPose.Rotate((shift - Shifted) * unitsPerPixel, 0.0, rig.Pose.RotationDegrees);
        rig.Nudge(x, z);
        Shifted = shift;
    }

    /// <summary>Gives the world units that one pixel covers at the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: The borders, the pan that follows the console and the scale bar all turn pixels into ground.</para>
    /// <para>When to use: After the camera has a pose.</para>
    /// <para>Expected outcome: World units per pixel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewportHeight">The window's height in pixels, above zero.</param>
    public double UnitsPerPixel(double viewportHeight) => 2.0 * rig.Pose.Distance * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0) / viewportHeight;
}
