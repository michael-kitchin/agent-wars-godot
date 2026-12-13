using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>An air strike that was flown.</summary>
/// <remarks>
/// <para>Purpose: Records who flew at which hex and whether the striker came back, for the loss notes of a commander.</para>
/// <para>When to use: In the combat ledger.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The striker.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Target">The hex it struck.</param>
/// <param name="Returned">False when the striker was lost.</param>
internal sealed record StrikeFlight(UnitId Unit, Owner Owner, HexCell Target, bool Returned);
