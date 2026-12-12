using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>A named strait or channel that ships can use.</summary>
/// <remarks>
/// <para>Purpose: Carries one row of a regional manifest.</para>
/// <para>When to use: Read it from a <see cref="RegionManifest"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The passage ID.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="Hexes">The hexes of the passage, in manifest order.</param>
public sealed record NavalPassage(string Id, string DisplayName, ImmutableArray<HexCell> Hexes);
