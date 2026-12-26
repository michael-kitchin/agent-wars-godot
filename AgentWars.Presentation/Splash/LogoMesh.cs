using System.Collections.Immutable;

namespace AgentWars.Presentation.Splash;

/// <summary>The triangles of a part of the splash logo, as plain numbers.</summary>
/// <remarks>
/// <para>Purpose: The ring and the letters without the engine, so their shapes and winding are tested and both are built the same way.</para>
/// <para>When to use: Returned by <see cref="HexRingGeometry.Build"/> and <see cref="ChamferedLetters.Build"/>.</para>
/// <para>Expected outcome: One normal for each vertex, and three indices for each triangle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Vertices">The corners.</param>
/// <param name="Normals">The outward direction of each corner's face, of length 1.</param>
/// <param name="Indices">The triangles, wound clockwise seen from the side the normal points to.</param>
public sealed record LogoMesh(
    ImmutableArray<(double X, double Y, double Z)> Vertices,
    ImmutableArray<(double X, double Y, double Z)> Normals,
    ImmutableArray<int> Indices);
