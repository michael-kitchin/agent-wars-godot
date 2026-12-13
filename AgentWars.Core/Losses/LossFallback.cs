using System.Collections.Immutable;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Who to blame for a loss that no kill edge explains.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's LossAttributionFallback.</para>
/// <para>When to use: When a unit was lost to an air strike, a missile, a lost air base or a shot-down flight.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Responsible">The owners responsible, or null when unknown.</param>
/// <param name="Killers">The units to blame.</param>
internal sealed record LossFallback(ImmutableArray<Owner>? Responsible, ImmutableArray<UnitId> Killers);
