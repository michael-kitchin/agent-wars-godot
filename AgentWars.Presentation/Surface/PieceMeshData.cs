using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The triangles of a part of a piece.</summary>
/// <remarks>
/// <para>Purpose: A mesh without an engine type, so that the shape can be tested.</para>
/// <para>When to use: Made by <see cref="PieceMesh"/> and turned into an engine mesh by the client.</para>
/// <para>Expected outcome: One normal for each position, and three indices for each triangle, wound clockwise seen from the side the normal faces, which the engine draws as a front face.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Positions">The vertices, in world units.</param>
/// <param name="Normals">The unit normals.</param>
/// <param name="Indices">The triangles.</param>
public sealed record PieceMeshData(
    ImmutableArray<(double X, double Y, double Z)> Positions,
    ImmutableArray<(double X, double Y, double Z)> Normals,
    ImmutableArray<int> Indices);
