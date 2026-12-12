using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>What a seat asks to hire.</summary>
/// <remarks>
/// <para>Purpose: Holds the members of one place-hire request, so that the rules take one argument for them.</para>
/// <para>When to use: When placing a hire order.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Whether to raise a new unit or rehire a Neutral one.</param>
/// <param name="Cell">The city for a raise. A rehire takes the hex where the unit stands and ignores this.</param>
/// <param name="Type">The unit type to raise. A rehire ignores this.</param>
/// <param name="Count">How many units to raise. A rehire ignores this.</param>
/// <param name="NeutralUnit">The Neutral unit to rehire, or null for a raise.</param>
public sealed record HireRequest(HireKind Kind, HexCell Cell, UnitType Type, int Count, UnitId? NeutralUnit);
