namespace AgentWars.Core.Geometry;

/// <summary>The local grid coordinates of a cell, relative to an origin cell.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the reference's <c>cellToLocalIj</c> answer, which the geometry and its tests use to place cells around an origin.</para>
/// <para>When to use: Read it from <see cref="HexLines.ToLocalIj"/>. The numbers only mean something next to the origin they were made for.</para>
/// <para>Expected outcome: A value that compares by its two numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="I">The first local coordinate.</param>
/// <param name="J">The second local coordinate.</param>
public readonly record struct LocalIj(int I, int J);
