using System.Collections.Immutable;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Air;

/// <summary>One air drop as the playback shows it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AirDropAnimationMove</c>.</para>
/// <para>When to use: In the air phase of a beat.</para>
/// <para>Expected outcome: A drop that was shot down does not return to base and lists no infantry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air sub-unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">The cell it flew from.</param>
/// <param name="Target">The cell the infantry should land on.</param>
/// <param name="ReturnsToBase">False when anti-air fire shot the air unit down.</param>
/// <param name="Infantry">The infantry that landed, in id order.</param>
public sealed record AirDropMove(SubUnitId Unit, Owner Owner, HexCell From, HexCell Target, bool ReturnsToBase, ImmutableArray<SubUnitId> Infantry);

/// <summary>What the drops of a beat did to the sub-units.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalAirDropResolution</c>.</para>
/// <para>When to use: After <see cref="BattleAirDrops.Resolve"/>.</para>
/// <para>Expected outcome: The sub-units that are left, those that were lost in the order they were lost, the moves, and the anti-air kills.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Units">The live sub-units after the drops.</param>
/// <param name="Removed">The sub-units that anti-air fire shot down, with their cargo.</param>
/// <param name="Moves">One row for each drop that was played.</param>
/// <param name="ReturnFireKills">The losses that anti-air fire caused.</param>
public sealed record AirDropResult(ImmutableArray<SubUnit> Units, ImmutableArray<SubUnit> Removed, ImmutableArray<AirDropMove> Moves, ImmutableArray<BattleKill> ReturnFireKills);
