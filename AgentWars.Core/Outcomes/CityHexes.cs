using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>Counts and ranks the city hexes of the seats.</summary>
/// <remarks>
/// <para>Purpose: A city hex is a hex that a seat controls and that has urban cells now. Neutral and uncontrolled hexes count for nobody.</para>
/// <para>When to use: By the end of turn rules and when a host ends the match.</para>
/// <para>Expected outcome: Counts and places that ties share.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CityHexes
{
    /// <summary>The city hexes a side may hold and still count as close to knockout</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>NEAR_KNOCKOUT_MAX_CITY_HEXES</c>.</para>
    /// <para>When to use: When the campaign favors the cities of a side that is nearly out.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int NearKnockoutMax = 5;

    /// <summary>Counts the city hexes of each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Goes through the control map and counts the hexes whose current urban count is above 0.</para>
    /// <para>When to use: At the end of a turn.</para>
    /// <para>Expected outcome: The count of each seat that has any, and a seat with none has no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">Who controls each hex.</param>
    /// <param name="infrastructure">What each hex has now.</param>
    public static ImmutableDictionary<SeatId, int> Count(IReadOnlyDictionary<HexCell, Owner> control, IReadOnlyDictionary<HexCell, HexInfrastructure> infrastructure)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(infrastructure);
        GameLog.Debug("Counting the city hexes of {0} controlled hexes", control.Count);
        ImmutableDictionary<SeatId, int>.Builder counts = ImmutableDictionary.CreateBuilder<SeatId, int>();
        foreach ((HexCell cell, Owner owner) in control)
        {
            if (owner.Seat is { } seat && infrastructure.TryGetValue(cell, out HexInfrastructure found) && found.UrbanCells > 0)
            {
                counts[seat] = counts.GetValueOrDefault(seat) + 1;
            }
        }

        return counts.ToImmutable();
    }

    /// <summary>Ranks seats by their city hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's place is 1 plus the number of listed seats with more city hexes, so ties share a place.</para>
    /// <para>When to use: When the match ends.</para>
    /// <para>Expected outcome: One place for each listed seat, in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats to rank, in seat order.</param>
    /// <param name="counts">The city hexes of each seat, where a missing seat has none.</param>
    public static ImmutableArray<SeatPlace> Rank(IReadOnlyList<SeatId> seats, IReadOnlyDictionary<SeatId, int> counts)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(counts);
        GameLog.Debug("Ranking {0} seats by city hexes", seats.Count);
        return [.. seats.Select(seat => new SeatPlace(seat, 1 + seats.Count(other => counts.GetValueOrDefault(other) > counts.GetValueOrDefault(seat))))];
    }
}
