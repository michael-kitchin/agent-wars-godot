using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Scenarios;

/// <summary>Starts a match.</summary>
/// <remarks>
/// <para>Purpose: Runs the whole start: the seed, the seats, the opening units with their origins, the control and the infrastructure. This is the only public way to start a match.</para>
/// <para>When to use: By the host when a match is created.</para>
/// <para>Expected outcome: A match state at turn 1 in the planning phase.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchSetup
{
    /// <summary>Creates a match.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the seed and the doctrines from the random sources in the reference's order, places the units, and copies the map's infrastructure. The turn limit goes through <see cref="VictorySettings.ForRequest"/> here, as in the reference, so a request cannot store one that is not offered.</para>
    /// <para>When to use: Once for each match.</para>
    /// <para>Expected outcome: The new state.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The request is not valid for the map.</exception>
    /// <exception cref="InvalidOperationException">The opening placement could not be completed.</exception>
    /// <param name="map">The loaded map.</param>
    /// <param name="request">The match request.</param>
    /// <param name="random">The random sources.</param>
    public static MatchState Create(GameMap map, NewMatchRequest request, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Creating a match on {0} with {1} seats", map.Profile.Id, request.Seats.Length);
        if (request.Settings.Bonuses.StartMonth is < 1 or > 12)
        {
            throw new ArgumentException($"The start month {request.Settings.Bonuses.StartMonth} is not from 1 to 12.", nameof(request));
        }

        uint seed = MatchSeed.Resolve(request.Seed, random);
        ImmutableArray<MatchSeat> seats = SeatResolution.Resolve(map, request, seed, random);
        ImmutableArray<ImmutableArray<PlannedUnit>> plans = OpeningPlacement.Plan(map, seats, UnitCaps.ForSize(request.Settings.Size));
        ImmutableArray<MatchUnit> units = [.. seats.SelectMany((seat, index) => FormUnits(map, seed, seat, plans[index]))];
        VictorySettings victory = VictorySettings.ForRequest(request.Settings.Victory.Rule, request.Settings.Victory.TurnLimit);
        seats = [.. seats.Select(seat => seat with { Sequences = SequencesOf(units, seat) })];
        var opening = new MatchState(map.Profile.Id, seed, request.Settings with { Victory = victory }, seats, units)
        {
            Control = OpeningControl.Build(seats, units),
            Infrastructure = map.Hexes.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value.Infrastructure),
        };
        return IntelRefresh.Apply(map, opening, ImmutableDictionary<Owner, ImmutableSortedSet<HexCell>>.Empty);
    }

    /// <summary>Works out the last unit numbers that a seat used.</summary>
    /// <remarks>
    /// <para>Purpose: Each type has been numbered from 1 in the order placed, so the last number is the count, and the display number is the same.</para>
    /// <para>When to use: By Create, so that the first unit that production forms takes the next number.</para>
    /// <para>Expected outcome: One entry for each type that the seat has units of.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The opening units of all seats.</param>
    /// <param name="seat">The seat.</param>
    private static ImmutableSortedDictionary<UnitType, UnitSequence> SequencesOf(ImmutableArray<MatchUnit> units, MatchSeat seat) =>
        units.Where(unit => unit.Owner.Seat == seat.Id).GroupBy(unit => unit.Type).ToImmutableSortedDictionary(group => group.Key, group => new UnitSequence(group.Count(), group.Count()));

    /// <summary>Gives a seat's planned units their IDs and origins.</summary>
    /// <remarks>
    /// <para>Purpose: Numbers each type from 1 in the order placed, and the display order is the same number.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The seat's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="plan">The seat's planned units.</param>
    private static IEnumerable<MatchUnit> FormUnits(GameMap map, uint seed, MatchSeat seat, ImmutableArray<PlannedUnit> plan)
    {
        var counts = new Dictionary<UnitType, int>();
        foreach (PlannedUnit planned in plan)
        {
            int number = counts.GetValueOrDefault(planned.Type) + 1;
            counts[planned.Type] = number;
            var id = new UnitId(seat.Code, planned.Type, number);
            yield return new MatchUnit(id, Owner.Of(seat.Id), planned.Cell, BirthOriginSelection.Select(map, planned.Cell, seed, id), number);
        }
    }
}
