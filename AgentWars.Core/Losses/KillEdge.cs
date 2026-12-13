using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Who killed one unit.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's kill edges: a victim and every unit of the hitting side in the fight.</para>
/// <para>When to use: By the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Victim">The unit that was lost.</param>
/// <param name="Killers">The units of the hitting side, in the order of the fight.</param>
internal sealed record KillEdge(UnitId Victim, ImmutableArray<UnitId> Killers);
