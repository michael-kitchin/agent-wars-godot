using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>A home region that a side may start in.</summary>
/// <remarks>
/// <para>Purpose: Holds the hexes of a region's side group, or of a country group on the global map. Global homes may overlap.</para>
/// <para>When to use: By seat resolution and opening placement.</para>
/// <para>Expected outcome: An immutable value with sorted hexes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The ID that a match stores. On the global map it is the name.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="Hexes">The strategic hexes of the home, sorted.</param>
public sealed record HomeRegion(string Id, string DisplayName, ImmutableArray<HexCell> Hexes);
