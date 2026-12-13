namespace AgentWars.Presentation.Surface;

/// <summary>A position on a frame, in texels.</summary>
/// <remarks>
/// <para>Purpose: Column and row as fractions, where texel (i, j) covers i to i+1 and j to j+1.</para>
/// <para>When to use: As the result of <see cref="SurfaceFrame.TexelAt"/>.</para>
/// <para>Expected outcome: A value that compares by its two numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The distance from the west edge, in texels.</param>
/// <param name="Row">The distance from the north edge, in texels.</param>
public readonly record struct TexelPoint(double Column, double Row);
