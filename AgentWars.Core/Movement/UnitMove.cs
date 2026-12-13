using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Movement;

/// <summary>A unit that is ordered to a hex this turn.</summary>
/// <remarks>
/// <para>Purpose: Names the unit and the hex it moves to, so that control, fog and the turn can all work from one list of moves.</para>
/// <para>When to use: When a turn is resolved, from explicit orders and from standing orders.</para>
/// <para>Expected outcome: A value with the unit and its destination.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit that moves.</param>
/// <param name="To">The hex it moves to.</param>
public readonly record struct UnitMove(UnitId Unit, HexCell To);
