using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles;

/// <summary>One tactical cell as its pack classified it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalClassifiedCell</c>, the input of the override rows.</para>
/// <para>When to use: By <see cref="TerrainOverrides.Build"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The tactical cell.</param>
/// <param name="Parent">The strategic hex that holds the cell.</param>
/// <param name="Kind">The terrain kind that the pack gave the cell.</param>
/// <param name="IsUrban">Whether the cell is urban.</param>
public readonly record struct ClassifiedCell(HexCell Cell, HexCell Parent, TerrainKind Kind, bool IsUrban);
