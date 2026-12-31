using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Fire;

/// <summary>One step that a hit took from a battle sub-unit.</summary>
/// <remarks>
/// <para>Purpose: The record of a beat names the sub-units that were damaged and not destroyed, so that a client can show them and a commander is told.</para>
/// <para>When to use: In the results and the playback of a beat.</para>
/// <para>Expected outcome: One row for each step lost.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The sub-unit.</param>
/// <param name="Owner">The side that owns it.</param>
/// <param name="Cell">The cell that it stood on.</param>
public readonly record struct SubUnitDamage(SubUnitId Unit, Owner Owner, HexCell Cell);
