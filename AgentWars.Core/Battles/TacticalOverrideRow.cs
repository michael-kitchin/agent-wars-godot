using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles;

/// <summary>A tactical cell that differs from its strategic hex.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalOverrideRow</c>. The reference stores only these cells, and every other cell takes the kind of its strategic hex.</para>
/// <para>When to use: As the result of <see cref="TerrainOverrides.Build"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The tactical cell.</param>
/// <param name="Kind">The cell's own terrain kind.</param>
/// <param name="IsUrban">Whether the cell is urban.</param>
public readonly record struct TacticalOverrideRow(HexCell Cell, TerrainKind Kind, bool IsUrban);
