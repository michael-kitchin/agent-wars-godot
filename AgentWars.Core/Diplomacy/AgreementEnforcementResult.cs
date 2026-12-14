using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>What enforcing the limits did.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>{ closedCount }</c> and keeps the changes so that the match recording can take them later.</para>
/// <para>When to use: From <see cref="AgreementEnforcement.Enforce"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match after the enforcement.</param>
/// <param name="Closed">The agreements the game closed, in the order it closed them.</param>
public sealed record AgreementEnforcementResult(MatchState State, ImmutableArray<AgreementRecorded> Closed)
{
    /// <summary>How many agreements were closed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>closedCount</c>.</para>
    /// <para>When to use: By callers that only count.</para>
    /// <para>Expected outcome: The number of closed agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ClosedCount => Closed.Length;
}
