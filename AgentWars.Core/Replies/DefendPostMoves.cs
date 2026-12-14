using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Moves the post of a defending unit to the hex a model sent it to.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>moveDefendPostsToExplicitMoveDestinations</c>. A unit with a defend order that the model moves would otherwise walk back next turn.</para>
/// <para>When to use: By <see cref="ReplyOrders"/>, after the moves passed their checks.</para>
/// <para>Expected outcome: The defend orders of the moved units hold their new hex, and their route is cleared.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class DefendPostMoves
{
    /// <summary>Moves the posts.</summary>
    /// <remarks>
    /// <para>Purpose: Skips the units that the reply gave an order of its own, or turned into a march.</para>
    /// <para>When to use: Once for each final reply, with orders on.</para>
    /// <para>Expected outcome: The number of posts moved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="moves">The moves the model wrote that passed, as unit text and destination.</param>
    /// <param name="skip">The unit texts to leave alone.</param>
    public static int Apply(ConsultWorkspace workspace, IEnumerable<(string Unit, HexCell To)> moves, IReadOnlySet<string> skip)
    {
        int moved = 0;
        foreach ((string text, HexCell to) in moves)
        {
            if (skip.Contains(text))
            {
                continue;
            }

            MatchState state = workspace.State;
            MatchUnit? unit = state.Units.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), text, StringComparison.Ordinal) && candidate.Owner == Owner.Of(workspace.Seat));
            if (unit is null || unit.Type == UnitType.Air || !state.StandingOrders.TryGetValue(unit.Id, out StandingOrder? order) || order.Type != StandingOrderType.Defend || order.Target == to)
            {
                continue;
            }

            StandingOrder next = OrderRoutes.WithoutRoute(order) with { Target = to, Status = StandingOrderStatus.EnRoute };
            workspace.TryApply(current => current with { StandingOrders = current.StandingOrders.SetItem(unit.Id, next) });
            moved++;
        }

        return moved;
    }
}
