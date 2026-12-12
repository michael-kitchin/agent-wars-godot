using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>What a knockout does to the match.</summary>
/// <remarks>
/// <para>Purpose: Every hex the seat controls becomes Neutral and loses its production. Every unit it owns becomes Neutral through <see cref="UnitTransfer"/>, keeping its ID, origin and hex, and gets a defend or hold fire order dated with the turn that just ended. The seat's credits, hire orders, intel and standing orders are removed. A hex with no controller stays that way. The reference also clears AI memory and agreement limits, which the port keeps elsewhere or has not built.</para>
/// <para>When to use: By <c>TurnLifecycle.FinishTurn</c>.</para>
/// <para>Expected outcome: A new state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class KnockoutConsequences
{
    /// <summary>Applies the consequences of one knockout.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the seat's hexes and units Neutral.</para>
    /// <para>When to use: Once for each knocked-out seat.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The knocked-out seat.</param>
    public static MatchState Apply(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Applying the knockout of {0}", seat);
        Owner owner = Owner.Of(seat);
        HashSet<HexCell> held = [.. state.Control.Where(pair => pair.Value == owner).Select(pair => pair.Key)];
        MatchState cleared = state with
        {
            Control = state.Control.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value == owner ? Owner.Neutral : pair.Value),
            Production = state.Production.RemoveRange(held),
            StandingOrders = state.StandingOrders.RemoveRange(state.StandingOrders.Where(pair => pair.Value.Owner == owner).Select(pair => pair.Key)),
        };
        cleared = cleared.WithSeat(seat, own => own with { Credits = 0, HireOrders = [], Intel = SeatIntel.Empty });
        return UnitTransfer.ToNeutral(cleared, state.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Id));
    }
}
