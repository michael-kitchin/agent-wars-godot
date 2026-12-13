using System.Collections.Immutable;

namespace AgentWars.Core.Memories;

/// <summary>Which attackers and which targets a commander saw on one turn.</summary>
/// <remarks>
/// <para>Purpose: A callback fires when the mix changes between two turns.</para>
/// <para>When to use: By the callback evaluation, and stored so that a loaded match goes on as it would have. The reference keeps the mix only in memory and has no such key.</para>
/// <para>Expected outcome: The turn with the sorted IDs of the attackers and of the targets.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn on which the mix was taken.</param>
/// <param name="Attackers">The sides that could attack, sorted by ordinal order.</param>
/// <param name="Targets">The sides that could be hit, sorted by ordinal order.</param>
public sealed record AttackMix(int TurnNumber, ImmutableArray<string> Attackers, ImmutableArray<string> Targets);
