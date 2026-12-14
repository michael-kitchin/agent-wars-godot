using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Panels;

/// <summary>One cargo slot of a carrier in the Transport tab.</summary>
/// <remarks>
/// <para>Purpose: What a slot's choice list and landing button show: who sits in it, whether it only continues an armor unit, whether it may change, and the units that may go in.</para>
/// <para>When to use: In <see cref="TransportRow.Slots"/>.</para>
/// <para>Expected outcome: An immutable value. Slots count from 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Slot">The slot's number, from 1.</param>
/// <param name="Unit">The unit in the slot, or null when it is empty or covered.</param>
/// <param name="CoveredBy">The armor unit in the slot before it that fills this one as well, or null.</param>
/// <param name="Disabled">Whether the choice list is off.</param>
/// <param name="DebarkEnabled">Whether the landing button shows.</param>
/// <param name="Options">The units that may be chosen, in list order, besides "(none)".</param>
public sealed record TransportSlotRow(int Slot, UnitId? Unit, UnitId? CoveredBy, bool Disabled, bool DebarkEnabled, ImmutableArray<UnitId> Options);
