using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>A hit that cost a unit a step without destroying it.</summary>
/// <remarks>
/// <para>Purpose: Lets reports say which units were damaged, where and by whom.</para>
/// <para>When to use: Written by <see cref="CombatHits"/> when a hit leaves a unit standing.</para>
/// <para>Expected outcome: One record for each such hit, so a unit hit twice has two.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The damaged unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Cell">The hex where the hit landed.</param>
/// <param name="Cause">What hit it.</param>
/// <param name="By">The owner that hit it, or null when no owner did.</param>
public sealed record UnitDamage(UnitId Unit, Owner Owner, HexCell Cell, LossCause Cause, Owner? By);
