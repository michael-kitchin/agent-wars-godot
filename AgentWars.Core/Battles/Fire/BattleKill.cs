using System.Collections.Immutable;

namespace AgentWars.Core.Battles.Fire;

/// <summary>One casualty of a phase and the sub-units that caused it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>KillEdge</c> for a battle. The playback and the loss lines read it.</para>
/// <para>When to use: In the kill ledgers of the air, ranged and melee phases.</para>
/// <para>Expected outcome: An empty killer list is a loss that no unit caused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Victim">The sub-unit that was lost.</param>
/// <param name="Killers">The sub-units that caused it.</param>
public readonly record struct BattleKill(SubUnitId Victim, ImmutableArray<SubUnitId> Killers);
