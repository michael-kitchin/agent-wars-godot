using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>A unit that left the match in a turn.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's removed unit snapshots: who it was and where it was lost.</para>
/// <para>When to use: By the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Type">Its type.</param>
/// <param name="Cell">The hex where it was lost.</param>
internal sealed record RemovedUnit(UnitId Unit, Owner Owner, UnitType Type, HexCell Cell);
