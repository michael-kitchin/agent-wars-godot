using AgentWars.Godot.Terrain;

namespace AgentWars.Godot;

/// <summary>A screen whose frame times the measurement can take.</summary>
/// <remarks>
/// <para>Purpose: The measurement moves the camera to three views and times the frames, on the map proof and on a real match alike.</para>
/// <para>When to use: <see cref="MapView"/> and <see cref="Play.GameClient"/> implement it, and <see cref="MapMeasurement"/> reads it.</para>
/// <para>Expected outcome: The screen reports when it is drawn or has failed, and moves its camera on request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IMeasuredScreen
{
    /// <summary>Tells whether the map is drawn and the measurement can begin.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement waits for it.</para>
    /// <para>When to use: Each frame, until true.</para>
    /// <para>Expected outcome: True once the map has drawn its first board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool IsLoaded { get; }

    /// <summary>Tells whether the map or match could not be loaded.</summary>
    /// <remarks>
    /// <para>Purpose: A measurement must stop instead of waiting for a picture that never comes.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: False until a load fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool HasFailed { get; }

    /// <summary>The camera that the measurement moves.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement nudges it every frame so that the view is never still.</para>
    /// <para>When to use: After <see cref="IsLoaded"/> is true.</para>
    /// <para>Expected outcome: The screen's camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CameraRig Camera { get; }

    /// <summary>Moves the camera to a named test place.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the camera at the wide, middle or close view.</para>
    /// <para>When to use: At the start of each measured view.</para>
    /// <para>Expected outcome: The camera moves. An unknown name does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="command">The place: steep, flat, meridian, middle or widest.</param>
    void OnCommand(string command);
}
