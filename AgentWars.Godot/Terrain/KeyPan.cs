using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The pan keys of the map.</summary>
/// <remarks>
/// <para>Purpose: W, A, S, D and the arrow keys pan the camera in its own directions, as the reference's map pans with them, at a speed that covers the same share of the view at every zoom.</para>
/// <para>When to use: The camera rig calls <see cref="Step"/> each frame, unless a text field has focus, and without the arrow keys while a slider has it.</para>
/// <para>Expected outcome: The pose, moved by the held keys and kept inside the limits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class KeyPan
{
    /// <summary>The fraction of the camera's distance that a pan key moves the target each second.</summary>
    private const double PanSpeed = 0.9;

    /// <summary>Moves the target by the held pan keys.</summary>
    /// <remarks>
    /// <para>Purpose: Opposite keys cancel, and the move turns with the camera.</para>
    /// <para>When to use: Each frame, with the pose that the other keys produced.</para>
    /// <para>Expected outcome: The pose, moved and kept inside the limits, or unchanged when no pan key is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose so far.</param>
    /// <param name="limits">The camera's limits.</param>
    /// <param name="delta">The seconds since the last frame.</param>
    /// <param name="arrows">Whether the arrow keys pan too. A focused slider keeps them for itself.</param>
    public static CameraPose Step(CameraPose pose, CameraLimits limits, double delta, bool arrows = true)
    {
        double right = (Input.IsKeyPressed(Key.D) || (arrows && Input.IsKeyPressed(Key.Right)) ? 1.0 : 0.0) - (Input.IsKeyPressed(Key.A) || (arrows && Input.IsKeyPressed(Key.Left)) ? 1.0 : 0.0);
        double forward = (Input.IsKeyPressed(Key.W) || (arrows && Input.IsKeyPressed(Key.Up)) ? 1.0 : 0.0) - (Input.IsKeyPressed(Key.S) || (arrows && Input.IsKeyPressed(Key.Down)) ? 1.0 : 0.0);
        if (right == 0.0 && forward == 0.0)
        {
            return pose;
        }

        double step = pose.Distance * PanSpeed * delta;
        (double x, double z) = CameraPose.Rotate(right * step, -forward * step, pose.RotationDegrees);
        return (pose with { TargetX = pose.TargetX + x, TargetZ = pose.TargetZ + z }).ClampedTo(limits);
    }
}
