using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Build;

/// <summary>Finds the hexes where the seat can hire or already has an order.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>listHireEntryHexes</c> and <c>withHireHexes</c>. A hex is listed when the seat has explored it, hiring is not blocked there, and it can raise a unit, holds a Neutral unit to rehire, or carries an order of the seat. Only hexes with production, hexes with a Neutral unit in sight and hexes with an order can qualify, so only those are evaluated.</para>
/// <para>When to use: Once for each new view, before the markers are drawn.</para>
/// <para>Expected outcome: The set of hexes that get a Hire marker or a combined Build and Hire marker.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireEntries
{
    /// <summary>Lists the hexes.</summary>
    /// <remarks>
    /// <para>Purpose: One list for the whole map.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: The hexes, or none for a seat that is out or not in the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="perspective">What the seat knows.</param>
    public static ImmutableHashSet<HexCell> Of(GameMap map, MatchState state, SeatPerspective perspective)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(perspective);
        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == perspective.Seat);
        if (own is null || own.Knockout is not null)
        {
            return [];
        }

        HashSet<HexCell> ordered = [.. own.HireOrders.Select(order => order.Cell)];
        HashSet<HexCell> neutral = [.. perspective.Units.Where(unit => unit.Owner == Owner.Neutral).Select(unit => unit.Cell)];
        ImmutableHashSet<HexCell>.Builder listed = ImmutableHashSet.CreateBuilder<HexCell>();
        foreach (HexCell cell in perspective.Explored.Order())
        {
            bool candidate = ordered.Contains(cell) || neutral.Contains(cell) || state.Infrastructure.GetValueOrDefault(cell).UrbanCells > 0;
            if (!candidate)
            {
                continue;
            }

            if (ordered.Contains(cell) || Offers(map, state, perspective, cell))
            {
                listed.Add(cell);
            }
        }

        return listed.ToImmutable();
    }

    /// <summary>Tells whether a hex offers anything to hire.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists a hex that is not blocked and has a raise option or a rehire.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: True when the hex can be hired from.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="perspective">What the seat knows.</param>
    /// <param name="cell">The hex.</param>
    private static bool Offers(GameMap map, MatchState state, SeatPerspective perspective, HexCell cell)
    {
        HexHire? hire = HireRules.Evaluate(map, state, perspective.Seat, cell, perspective);
        return hire is not null && hire.Blocked is null && (!hire.RaiseOptions.IsEmpty || !hire.Rehires.IsEmpty);
    }
}
