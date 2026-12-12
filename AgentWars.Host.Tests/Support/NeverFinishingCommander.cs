using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander that never answers and ignores its token.</summary>
/// <remarks>
/// <para>Purpose: Proves a stuck commander cannot stop a match.</para>
/// <para>When to use: Pass it to the harness for AI seats.</para>
/// <para>Expected outcome: Every consultation ends at the pool's deadline.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NeverFinishingCommander : ICommander
{
    /// @T Returns a task nobody completes. | Makes the consultation run to its deadline. | A task that never finishes. | Called by the commander pool.
    /// <param name="view">The view, ignored.</param>
    /// <param name="cancellationToken">The token, ignored on purpose.</param>
    public Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken cancellationToken) =>
        new TaskCompletionSource<ImmutableArray<MoveOrder>>().Task;
}
