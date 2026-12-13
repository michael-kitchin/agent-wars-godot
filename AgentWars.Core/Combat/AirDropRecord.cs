using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>What one air drop did.</summary>
/// <remarks>
/// <para>Purpose: One row of the drop list: the air unit, its base, the target, whether it came back, and the infantry that landed.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="AirDrops"/>.</para>
/// <para>Expected outcome: An immutable value. A drop that was shot down has no landed infantry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">Its base.</param>
/// <param name="Target">The target hex.</param>
/// <param name="ReturnsToBase">Whether the air unit survived and returns to its base.</param>
/// <param name="Infantry">The infantry that landed, in text order, or empty when the drop was shot down.</param>
public sealed record AirDropRecord(UnitId Unit, Owner Owner, HexCell From, HexCell Target, bool ReturnsToBase, ImmutableArray<UnitId> Infantry);
