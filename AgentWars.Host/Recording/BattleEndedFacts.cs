using System.Collections.Immutable;
using AgentWars.Core.Battles;

namespace AgentWars.Host.Recording;

/// <summary>The facts of a battle's end.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>battle_ended</c>.</para>
/// <para>When to use: Written with the step that ended the battle.</para>
/// <para>Expected outcome: The id, the reason (null for an exit) and the parents that the battle destroyed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle's id.</param>
/// <param name="Reason">Why the battle ended, or null when a party left.</param>
/// <param name="Destroyed">The strategic units that the battle destroyed.</param>
public sealed record BattleEndedFacts(BattleId Battle, BattleEndReason? Reason, ImmutableArray<DestroyedBattleParent> Destroyed);
