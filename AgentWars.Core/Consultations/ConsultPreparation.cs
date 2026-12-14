using AgentWars.Core.Campaigns;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Consultations;

/// <summary>What the host does to the tables of a seat before it writes that seat's prompt.</summary>
/// <remarks>
/// <para>Purpose: The reference refreshes the standing orders and expires the notes first, so that the prompt and the tools see current facts.</para>
/// <para>When to use: Called when a consultation starts.</para>
/// <para>Expected outcome: A state ready for the prompt.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConsultPreparation
{
    /// <summary>Refreshes the standing orders of the seat, expires its notes and resolves its campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's order: orders first, then notes, then the campaign objective when the orders group is on.</para>
    /// <para>When to use: Called before a consultation's workspace is opened.</para>
    /// <para>Expected outcome: The prepared state.</para>
    /// <para>Exceptions: An argument null exception when the map or the state is missing.</para>
    /// </remarks>
    /// <param name="map">The loaded map</param>
    /// <param name="state">The match state</param>
    /// <param name="seat">The seat that is consulted</param>
    /// <param name="ordersEnabled">Whether the orders group is on for this consultation</param>
    public static MatchState Prepare(GameMap map, MatchState state, SeatId seat, bool ordersEnabled)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Preparing the consultation of {0} on turn {1}", seat, state.TurnNumber);
        MatchState refreshed = StandingOrderRefresh.Apply(map, state, Owner.Of(seat));
        MatchState expired = refreshed.WithSeat(seat, own => own with { Memory = own.Memory with { Entries = MemoryBook.ExpireAndTrigger(own.Memory.Entries, refreshed.TurnNumber) } });
        return ordersEnabled ? CampaignObjectiveFlow.ResolveForSeat(map, expired, seat) : expired;
    }
}
