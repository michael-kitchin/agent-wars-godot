using AgentWars.Core.Maps;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>Plans the turn of one AI seat.</summary>
/// <remarks>
/// <para>Contract: It receives a view and the map, never the state, so it cannot see more than its seat may. It should end promptly when its token is cancelled, but the caller does not depend on that.</para>
/// <para>When to use: Implement it for a scripted stand-in now, and for model calls later.</para>
/// <para>Expected outcome: The plan for the view's turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface ICommander
{
    /// <summary>Plans edits and moves for one turn.</summary>
    /// <remarks>
    /// <para>Contract: The result may be illegal and the call may fail. Illegal rows are dropped one by one and a failure counts as an empty plan, so a commander cannot stop a match.</para>
    /// <para>When to use: Through <see cref="CommanderPool"/>, which adds the deadline.</para>
    /// <para>Expected outcome: The plan, with at most one move for each unit.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="cancellationToken">Cancelled at the deadline or when the match ends.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled and the commander honors it.</exception>
    Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken);
}
