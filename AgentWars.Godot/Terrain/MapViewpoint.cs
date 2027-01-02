namespace AgentWars.Godot.Terrain;

/// <summary>The camera of a map together with the console shift that it holds, saved and brought back as one.</summary>
/// <remarks>
/// <para>Purpose: A battle and playback take a map's camera away and give it back, and the shift is part of the pose, so it must not be applied twice.</para>
/// <para>When to use: Before a camera is moved that has to come back, on the world map or a battle's map.</para>
/// <para>Expected outcome: The camera stands as it was saved.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="rig">The map's camera rig.</param>
/// <param name="pan">The map's console shift.</param>
internal sealed class MapViewpoint(CameraRig rig, ConsolePan pan)
{
    /// <summary>Saves the camera and the shift.</summary>
    /// <returns>The state that <see cref="Restore"/> and <see cref="GlideBack"/> take.</returns>
    public (CameraState Camera, float Shifted) Capture() => (rig.Capture(), pan.Shifted);

    /// <summary>Brings back a saved camera at once.</summary>
    /// <param name="saved">The saved view.</param>
    public void Restore((CameraState Camera, float Shifted) saved)
    {
        rig.Restore(saved.Camera);
        pan.Shifted = saved.Shifted;
    }

    /// <summary>Glides to a saved camera, and ends where <see cref="Restore"/> does. It cuts there with reduced motion.</summary>
    /// <param name="saved">The saved view.</param>
    public void GlideBack((CameraState Camera, float Shifted) saved)
    {
        pan.Shifted = saved.Shifted;
        rig.Restore(saved.Camera, glides: true);
    }
}
