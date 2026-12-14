using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>An air unit that flew at a target.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's strike and drop moves. A unit that was shot down on the way or over the target does not return.</para>
/// <para>When to use: By the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Type">Its type.</param>
/// <param name="Target">The hex it flew to.</param>
/// <param name="ReturnsToBase">False when the unit was lost.</param>
internal sealed record StrikeMove(UnitId Unit, Owner Owner, UnitType Type, HexCell Target, bool ReturnsToBase);
