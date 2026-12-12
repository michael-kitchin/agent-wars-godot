namespace AgentWars.Core.Terrain;

/// <summary>The cover a place gives against each kind of shooter.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>TerrainCoverPair</c>. Cover lowers the shooter's hit number by this much.</para>
/// <para>When to use: Read it from <see cref="TerrainCoverRules.PairFor"/>.</para>
/// <para>Expected outcome: Each value is 0, 1 or 2.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Surface">The cover against ground and naval fire.</param>
/// <param name="Air">The cover against air strikes.</param>
public readonly record struct TerrainCoverPair(int Surface, int Air);
