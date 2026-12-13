using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Losses;

/// <summary>The losses of a turn, owner by owner.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's TurnLossSummary. The owners come in the order of their first loss, as the keys of a JavaScript object do.</para>
/// <para>When to use: In the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ByOwner">The owners that lost units, in order.</param>
public sealed record TurnLossSummary(ImmutableArray<OwnerLosses> ByOwner)
{
    /// <summary>Gives the losses of one owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's byOwner[owner] with a default of an empty summary.</para>
    /// <para>When to use: When a seat's own losses are split from the others'.</para>
    /// <para>Expected outcome: The summary, or an empty one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public PlayerLossSummary For(Owner owner) => ByOwner.FirstOrDefault(row => row.Owner == owner)?.Summary ?? PlayerLossSummary.Empty;
}
