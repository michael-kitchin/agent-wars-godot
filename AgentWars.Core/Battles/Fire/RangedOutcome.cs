using System.Collections.Immutable;

namespace AgentWars.Core.Battles.Fire;

/// <summary>What one ranged phase of a battle did.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>CombatResolutionResult</c> as the ranged phase of a battle fills it.</para>
/// <para>When to use: As the result of <see cref="BattleRangedPhase.Run"/>.</para>
/// <para>Expected outcome: Lists in the order the reference builds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Removed">The sub-units that were lost, in the order they were lost.</param>
/// <param name="ByDirectFire">The kills of attackers' hits.</param>
/// <param name="ByReturnFire">The kills of the defenders' return fire.</param>
/// <param name="ShotLines">The connectors to draw, empty when no engagement had a defender.</param>
public sealed record RangedOutcome(ImmutableArray<SubUnitId> Removed, ImmutableArray<BattleKill> ByDirectFire, ImmutableArray<BattleKill> ByReturnFire, ImmutableArray<ShotLine> ShotLines);
