using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Host.Sessions;

/// <summary>Gathers the orders of one model-led seat for a turn.</summary>
/// <remarks>
/// <para>Purpose: A seat whose orders cannot be gathered must not stop the turn of the others, as in the reference.</para>
/// <para>When to use: By <see cref="HostedMatch"/>, once for each led seat in seat order, when a turn resolves.</para>
/// <para>Expected outcome: The state after gathering and the seat's complete orders. After an error, the state as it was and no orders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderGathering
{
    /// <summary>Gathers the orders of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Catches whatever went wrong for this seat, logs it and goes on without orders.</para>
    /// <para>When to use: Once for each led seat.</para>
    /// <para>Expected outcome: The state after gathering and the seat's orders, or the state as it was and no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state so far.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="plan">The orders the model planned, or null.</param>
    /// <returns>The state and the orders.</returns>
    public static (MatchState State, OrderSet Orders) Gather(GameMap map, MatchState state, SeatId seat, OrderSet? plan)
    {
        try
        {
            return TurnOrders.Gather(map, state, seat, plan);
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The orders of {0} on turn {1} could not be gathered", seat, state.TurnNumber);
            return (state, OrderSet.Empty);
        }
    }
}
