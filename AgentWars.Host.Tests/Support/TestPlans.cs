using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>Builds moves that a seat may legally make, from its own view.</summary>
/// <remarks>
/// <para>Purpose: A real match has real unit IDs, so tests ask the scripted play for a legal move instead of naming a unit.</para>
/// <para>When to use: By tests that need a move to commit or to break.</para>
/// <para>Expected outcome: Moves the host accepts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TestPlans
{
    /// <summary>Returns the first move of the scripted plan for a view.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test one legal move.</para>
    /// <para>When to use: On a view of turn 1, before any unit has moved.</para>
    /// <para>Expected outcome: A legal move of an infantry unit.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The match's map.</param>
    /// <exception cref="InvalidOperationException">The script has no move for the view.</exception>
    public static UnitMove FirstMove(MatchView view, GameMap map)
    {
        ImmutableArray<UnitMove> moves = ScriptedPlay.Plan(view, map).Orders.Moves;
        return moves.IsEmpty ? throw new InvalidOperationException("The script has no move for this view.") : moves[0];
    }
}
