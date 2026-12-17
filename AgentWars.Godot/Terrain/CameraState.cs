using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>The camera state of a map, saved while a battle is open.</summary>
/// <remarks>
/// <para>Purpose: Lets the camera return to the same view of the strategic map.</para>
/// <para>When to use: <see cref="CameraRig.Capture"/> before a battle opens and <see cref="CameraRig.Restore"/> when it closes.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="WorldWidth">The map's width in world units.</param>
/// <param name="WorldDepth">The map's depth in world units.</param>
/// <param name="Wraps">Whether the map wraps.</param>
/// <param name="Home">The view that Home returns to.</param>
/// <param name="Pose">The pose when saved.</param>
internal readonly record struct CameraState(double WorldWidth, double WorldDepth, bool Wraps, CameraHome Home, CameraPose Pose);
