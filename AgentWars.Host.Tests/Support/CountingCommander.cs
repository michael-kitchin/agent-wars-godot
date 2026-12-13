using System.Collections.Concurrent;
using AgentWars.Core.Commanders;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander that counts its calls and answers with an empty plan.</summary>
/// <remarks>
/// <para>Purpose: Proves when the host does and does not consult a commander, and for which seat.</para>
/// <para>When to use: Pass it to a harness.</para>
/// <para>Expected outcome: <see cref="Calls"/> is the number of consultations, and <see cref="Seats"/> lists the seat of each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CountingCommander : ICommander
{
    /// <summary>The seat of every consultation, in arrival order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see which seats were consulted.</para>
    /// <para>When to use: Written by <see cref="PlanAsync"/>, read after the match.</para>
    /// <para>Expected outcome: One entry for each call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<SeatId> _seats = new();

    /// <summary>The number of consultations so far.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test assert that no commander was called.</para>
    /// <para>When to use: After the match.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Calls => _seats.Count;

    /// <summary>The seats that were consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that a knocked-out seat was never consulted.</para>
    /// <para>When to use: After the match.</para>
    /// <para>Expected outcome: A snapshot of the seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyCollection<SeatId> Seats => [.. _seats];

    /// <summary>Counts the call and returns an empty plan.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ICommander"/> for the counting tests.</para>
    /// <para>When to use: Only the commander pool calls it.</para>
    /// <para>Expected outcome: The empty plan.</para>
    /// </remarks>
    /// <param name="view">The view, of which only the seat is used.</param>
    /// <param name="map">The map, ignored.</param>
    /// <param name="cancellationToken">The token, ignored.</param>
    public Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken)
    {
        _seats.Enqueue(view.Seat);
        return Task.FromResult(CommanderPlan.Empty);
    }
}
