using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>One cargo slot of a ship or air unit.</summary>
/// <remarks>
/// <para>Purpose: Shows who sits in a slot, and which slot a two-slot armor unit also covers.</para>
/// <para>When to use: Read from <see cref="CargoSlots.Layout"/>.</para>
/// <para>Expected outcome: At most one of the two fields is set. A free slot has neither.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit that sits in this slot, or null.</param>
/// <param name="CoveredBy">The armor unit in the slot before this one that fills it too, or null.</param>
public readonly record struct CargoSlot(UnitId? Unit, UnitId? CoveredBy);
