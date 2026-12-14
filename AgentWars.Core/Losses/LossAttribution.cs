using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Losses;

/// <summary>Who is to blame for a lost unit.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's LossAttribution. The owners that were responsible may be unknown, and a loss with no fight has no killer units.</para>
/// <para>When to use: In the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The owner of the lost unit.</param>
/// <param name="LossHex">The hex where it was lost, or null when unknown.</param>
/// <param name="Responsible">The owners responsible, or null when unknown. An empty array means no other owner.</param>
/// <param name="Killers">The foreign units that killed it, in order.</param>
public sealed record LossAttribution(Owner Owner, HexCell? LossHex, ImmutableArray<Owner>? Responsible, ImmutableArray<LossKiller> Killers);
