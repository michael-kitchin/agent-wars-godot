using AgentWars.Core.Commanders;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander whose answer never arrives.</summary>
/// <remarks>
/// <para>Purpose: Proves a stuck commander cannot stop a match.</para>
/// <para>When to use: Pass it to a harness of AI seats.</para>
/// <para>Expected outcome: Each consultation ends at the pool's deadline with an empty plan.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NeverFinishingCommander : ICommander
{
    /// <summary>Returns a task that never completes.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ICommander"/> without ever answering.</para>
    /// <para>When to use: Only the commander pool calls it.</para>
    /// <para>Expected outcome: A task that stays open.</para>
    /// </remarks>
    /// <param name="view">The view, ignored.</param>
    /// <param name="map">The map, ignored.</param>
    /// <param name="cancellationToken">The token, ignored.</param>
    public Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken) =>
        new TaskCompletionSource<CommanderPlan>().Task;
}
