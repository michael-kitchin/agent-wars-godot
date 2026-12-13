namespace AgentWars.Presentation.Surface;

/// <summary>A position on the ground plane of the 3D world.</summary>
/// <remarks>
/// <para>Purpose: World X runs east and Z runs south, with 0, 0 at the middle of the frame, in the units of <see cref="MapScale"/>.</para>
/// <para>When to use: As the result of <see cref="SurfaceFrame.WorldAt"/>.</para>
/// <para>Expected outcome: A value that compares by its two numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The distance east of the frame's middle.</param>
/// <param name="Z">The distance south of the frame's middle.</param>
public readonly record struct WorldPoint(double X, double Z);
