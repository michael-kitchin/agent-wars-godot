using System.Collections.Immutable;

namespace AgentWars.Core.Maps;

/// <summary>The land mass data of one strategic hex.</summary>
/// <remarks>
/// <para>Purpose: Says how watery a hex is and which continents and islands it touches.</para>
/// <para>When to use: By movement and by the terrain rules.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="WaterPercent">The share of the hex that is water, from 0 to 100.</param>
/// <param name="ContinentIds">The continents the hex belongs to.</param>
/// <param name="IslandIds">The islands the hex belongs to.</param>
public sealed record LandMass(double WaterPercent, ImmutableArray<int> ContinentIds, ImmutableArray<int> IslandIds);
