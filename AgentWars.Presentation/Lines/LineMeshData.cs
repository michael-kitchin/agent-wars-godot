namespace AgentWars.Presentation.Lines;

/// <summary>The arrays of a ribbon mesh for the lines of one tile.</summary>
/// <remarks>
/// <para>Purpose: A line is drawn as a ribbon that keeps its width in pixels, so the shader widens it. Every point has two vertices at the same place, with a side of -1 or 1 and the direction of the line on the ground, and the shader moves them apart across the line.</para>
/// <para>When to use: Built by <see cref="LineMesh.Build"/> and copied into a mesh by the engine side.</para>
/// <para>Expected outcome: Arrays of the same vertex count. Pieces are separate ribbons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Positions">Three floats for each vertex: X, height and Z.</param>
/// <param name="Along">The distance along the whole line for each vertex, in world units.</param>
/// <param name="Sides">-1 or 1 for each vertex.</param>
/// <param name="Directions">Two floats for each vertex: the X and Z of the line's direction, a unit vector averaged at corners.</param>
/// <param name="Indices">Triangles, three indices each.</param>
/// <param name="PointCounts">The number of points of each piece, in order. A point has two vertices.</param>
public sealed record LineMeshData(float[] Positions, float[] Along, float[] Sides, float[] Directions, int[] Indices, int[] PointCounts);
