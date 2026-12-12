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
    /// <summary>Returns a task that nobody completes.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the consultation run to its deadline, even though its token is cancelled then.</para>
    /// <para>When to use: Through the commander pool, as for any commander.</para>
    /// <para>Expected outcome: A task that never finishes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view, ignored.</param>
    /// <param name="cancellationToken">The token, ignored on purpose.</param>
    public Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken cancellationToken) =>
        new TaskCompletionSource<ImmutableArray<MoveOrder>>().Task;
}
