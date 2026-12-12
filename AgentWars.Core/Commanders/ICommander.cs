using System.Collections.Immutable;
using AgentWars.Core.Orders;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>Plans the orders of one AI seat.</summary>
/// <remarks>
/// <para>Contract: It receives a view, never the state, so it cannot see more than its seat may. It should end promptly when its token is cancelled, but the caller does not depend on that.</para>
/// <para>When to use: Implement it for a scripted stand-in now, and for model calls later.</para>
/// <para>Expected outcome: The orders for the view's turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface ICommander
{
    /// <summary>Plans orders for one turn.</summary>
    /// <remarks>
    /// <para>Contract: The result may be illegal and the call may fail. Either one counts as no orders, so a commander cannot stop a match.</para>
    /// <para>When to use: Through <see cref="CommanderPool"/>, which adds the deadline.</para>
    /// <para>Expected outcome: The orders, with at most one for each unit.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="cancellationToken">Cancelled at the deadline or when the match ends.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled and the commander honors it.</exception>
    Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken cancellationToken);
}
