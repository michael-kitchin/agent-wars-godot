using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander that always orders a unit off the line.</summary>
/// <remarks>
/// <para>Purpose: Proves that a commander's illegal orders count as no orders and do not stop a match.</para>
/// <para>When to use: Pass it to the harness for AI seats.</para>
/// <para>Expected outcome: The order check refuses every answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class IllegalCommander : ICommander
{
    /// <summary>Orders the seat's first unit to a cell that does not exist.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the host an answer that arrives in time but breaks the rules.</para>
    /// <para>When to use: Through the commander pool, as for any commander.</para>
    /// <para>Expected outcome: One illegal order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view, read for a unit the seat owns.</param>
    /// <param name="cancellationToken">The token, ignored because the answer is immediate.</param>
    public Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken cancellationToken) =>
        Task.FromResult<ImmutableArray<MoveOrder>>([new MoveOrder(view.OwnUnits[0].Id, -1)]);
}
