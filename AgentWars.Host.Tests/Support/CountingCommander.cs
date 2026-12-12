using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander that counts how often it is asked.</summary>
/// <remarks>
/// <para>Purpose: Proves that a match with no AI seat never consults a commander.</para>
/// <para>When to use: Pass it to the harness and read <see cref="Calls"/> at the end of the test.</para>
/// <para>Expected outcome: Every call is counted and answered with no orders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CountingCommander : ICommander
{
    /// <summary>How many times the commander was asked to plan.</summary>
    private int _calls;

    /// <summary>Gets how many times the commander was asked to plan.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check the count after the match, because the commander pool catches an exception from a commander.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: The number of calls so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Calls => Volatile.Read(ref _calls);

    /// <summary>Counts the call and answers with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Records that a commander was consulted.</para>
    /// <para>When to use: Through the commander pool, as for any commander.</para>
    /// <para>Expected outcome: An empty order list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view, ignored.</param>
    /// <param name="cancellationToken">The token, ignored.</param>
    public Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(ImmutableArray<MoveOrder>.Empty);
    }
}
