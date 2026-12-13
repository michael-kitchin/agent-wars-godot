using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>One hire order of a seat.</summary>
/// <remarks>
/// <para>Purpose: Holds what the seat wants to hire, where, how many and how many credits are set aside for it.</para>
/// <para>When to use: In a seat while it plans, until the end of the turn fills the orders.</para>
/// <para>Expected outcome: An immutable value. The number counts for each seat, not for the match, so a gap in it tells a seat nothing about another seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The order's number among the orders of its seat, from 1.</param>
/// <param name="Kind">Whether the order raises a new unit or hires a Neutral one.</param>
/// <param name="Cell">The city where a unit is raised, or the hex of the Neutral unit.</param>
/// <param name="Type">The unit type.</param>
/// <param name="Count">How many units to raise, 1 for a rehire.</param>
/// <param name="ReservedCredits">The credits set aside when the order was placed.</param>
/// <param name="NeutralUnit">The Neutral unit to hire, or null for a raise.</param>
public sealed record HireOrder(int Number, HireKind Kind, HexCell Cell, UnitType Type, int Count, int ReservedCredits, UnitId? NeutralUnit);
