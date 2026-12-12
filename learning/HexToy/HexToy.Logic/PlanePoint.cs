namespace HexToy.Logic;

/// <summary>A point on the flat ground plane of the board.</summary>
/// <remarks>
/// <para>Purpose: Carries positions between the engine-free logic and the client without a Godot vector.</para>
/// <para>When to use: For hex centers, corners and clicked positions.</para>
/// <para>Expected outcome: An immutable value; the board lies at height zero, so only X and Z are kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">Position along the plane's X axis, toward the right.</param>
/// <param name="Z">Position along the plane's Z axis, toward the viewer.</param>
public readonly record struct PlanePoint(double X, double Z);
