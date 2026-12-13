using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Playback;

/// <summary>Finds the orders that stay drawn while units move.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>ordersHeldForPlayback.ts</c>: an order whose unit arrived this turn keeps its line until movement ends.</para>
/// <para>When to use: When a playback starts, with the orders that were drawn before the turn.</para>
/// <para>Expected outcome: One entry for each order whose unit moved and now stands on the order's destination.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HeldOrders
{
    /// <summary>Finds the held marches.</summary>
    /// <remarks>
    /// <para>Purpose: A march is held when its unit is now on its target and the playback has a move from another hex.</para>
    /// <para>When to use: At the start of a playback.</para>
    /// <para>Expected outcome: The held orders. An order with no target, a unit that did not arrive, or a move that did not leave its hex is not held.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="orders">The standing orders that were drawn before the turn.</param>
    /// <param name="cellOf">Gives the hex where a unit stands after the turn, or null when the viewer does not see it.</param>
    /// <param name="playback">The playback.</param>
    public static ImmutableArray<HeldOrder> Marches(IEnumerable<StandingOrder> orders, Func<UnitId, HexCell?> cellOf, TurnPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(cellOf);
        ArgumentNullException.ThrowIfNull(playback);
        List<HeldOrder> held = [];
        foreach (StandingOrder order in orders)
        {
            if (order.Target is not { } target || cellOf(order.Unit) != target)
            {
                continue;
            }

            PlaybackMove? move = playback.Moves.FirstOrDefault(candidate => candidate.Unit == order.Unit && candidate.From is { } from && from != target);
            if (move?.From is { } origin)
            {
                held.Add(new HeldOrder(order.Unit, origin, target, []));
            }
        }

        return [.. held];
    }

    /// <summary>Finds the held ferries.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry is held when its unit flew to its destination this turn. Its line follows the flown path, else the whole move.</para>
    /// <para>When to use: At the start of a playback.</para>
    /// <para>Expected outcome: The held ferries.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="ferries">The ferry orders that were given.</param>
    /// <param name="playback">The playback.</param>
    public static ImmutableArray<HeldOrder> Ferries(IEnumerable<FerryOrder> ferries, TurnPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(ferries);
        ArgumentNullException.ThrowIfNull(playback);
        List<HeldOrder> held = [];
        foreach (FerryOrder order in ferries)
        {
            PlaybackMove? move = playback.Moves.FirstOrDefault(candidate => candidate.Unit == order.Unit);
            if (move is { From: { } from, To: { } to } && from != to && to == order.Destination)
            {
                held.Add(new HeldOrder(order.Unit, from, to, move.Path.IsDefaultOrEmpty || move.Path.Length < 2 ? [from, to] : move.Path));
            }
        }

        return [.. held];
    }
}
