using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Godot.Chrome;

/// <summary>What a hex tip is about: a hex, and whether it speaks of the order the pointer aims.</summary>
/// <remarks>
/// <para>Purpose: The dwell restarts when the pointer moves to another hex, and also when Shift turns an order tip into a hex tip.</para>
/// <para>When to use: Returned by <see cref="IHexTipSource.Candidate"/> and given back to <see cref="IHexTipSource.Describe"/>.</para>
/// <para>Expected outcome: Two targets are equal when the hex, the kind of tip and the unit are.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Ordering">True for the blocked and effects tips of an order that is being aimed.</param>
/// <param name="Unit">The unit whose Bonuses tip this is, when the pointer rests on the coin of a hex's only unit.</param>
internal readonly record struct HexTipTarget(HexCell Cell, bool Ordering, UnitId? Unit = null);
