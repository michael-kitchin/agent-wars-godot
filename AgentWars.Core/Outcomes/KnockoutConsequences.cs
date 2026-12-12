using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>What a knockout does to the match.</summary>
/// <remarks>
/// <para>Purpose: Every hex the seat controls becomes Neutral, and every unit it owns becomes Neutral, keeps its ID, origin and hex, and is no longer a mercenary. A hex with no controller stays that way. The rest of the reference's knockout work waits for the systems that hold that data: the standing orders of the seat's units and their defend replacement, the treasury, build queues and build progress of its hexes, hire orders, fog intel, AI memory and operations, and agreement limits. See <c>deleteSeatPrivateRows</c> in the reference.</para>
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
        ImmutableSortedDictionary<Geometry.HexCell, Owner> control = state.Control.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value == owner ? Owner.Neutral : pair.Value);
        ImmutableArray<MatchUnit> units = [.. state.Units.Select(unit => unit.Owner == owner ? unit with { Owner = Owner.Neutral, IsMercenary = false } : unit)];
        return state with { Control = control, Units = units };
    }
}
