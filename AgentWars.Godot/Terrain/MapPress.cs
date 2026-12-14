using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>A left press or click on the map, with where, with which key and when.</summary>
/// <remarks>
/// <para>Purpose: Carries what the map input needs from the camera rig: the position, Shift, the time in milliseconds and whether the press was the second of a double-click.</para>
/// <para>When to use: Raised by <see cref="CameraRig"/> on a press and on a click.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Position">The position in the window.</param>
/// <param name="Shift">Whether Shift was held.</param>
/// <param name="TimeMs">The engine's tick count when the event arrived.</param>
/// <param name="DoubleClick">Whether the press was the second of a double-click.</param>
internal readonly record struct MapPress(Vector2 Position, bool Shift, long TimeMs, bool DoubleClick);
