using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Builds the air operations a seat could launch.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>airOperationCandidates.ts</c>: a free transport aircraft at one of the seat's airports carries infantry that can walk to it to an undefended, unfortified enemy city within strike range of an airport the aircraft can ferry to.</para>
/// <para>When to use: When the Operation Options table is built, and when a reply names an air city.</para>
/// <para>Expected outcome: The rows for the first aircraft that has any, at most <see cref="OperationRules.MenuAirRows"/> unless a city is named.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AirOperationCandidates
{
    /// <summary>Lists the air operations a seat could launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listAirOperationCandidates</c>. The aircraft go in code order, each takes up to two infantry nearest to it, and the first aircraft with a city to hit gives the rows.</para>
    /// <para>When to use: Once for each table.</para>
    /// <para>Expected outcome: The rows, or none when no free aircraft or no city qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view, terrain and running operations.</param>
    public static ImmutableArray<OperationCandidate> List(AirCandidateInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Debug("Listing air operation candidates for {0}", input.View.Seat);
        var seat = input.View.Seat;
        ImmutableArray<MatchUnit> units = input.Terrain.Units;
        HashSet<UnitId> busy = [.. input.Active.SelectMany(operation => operation.Units.Concat(operation.Carriers))];
        MatchUnit[] own = [.. units.Where(unit => unit.Owner.Seat == seat)];
        MatchUnit[] freeAir =
        [
            .. own
                .Where(unit => unit.Type == UnitType.Air && !busy.Contains(unit.Id) && !units.Any(cargo => cargo.Carrier == unit.Id) && HoldsAirport(input, unit.Cell))
                .OrderBy(unit => unit.Id.ToString(), StringComparer.Ordinal),
        ];
        if (freeAir.Length == 0)
        {
            return [];
        }

        IEnumerable<CampaignCity> ranked = LiftRules.RankCities(CampaignObjectiveFlow.KnownCitiesFor(input.View, ImmutableHashSet<Seats.SeatId>.Empty));
        CampaignCity[] cities = input.OnlyObjective is { } named ? [.. ranked.Where(city => city.Cell == named)] : [.. ranked];
        foreach (MatchUnit air in freeAir)
        {
            ImmutableArray<OperationCandidate> kept = ForAircraft(input, air, own, busy, cities);
            if (!kept.IsEmpty)
            {
                return kept;
            }
        }

        return [];
    }

    /// <summary>Lists the rows one aircraft could fly.</summary>
    /// <remarks>
    /// <para>Purpose: The per-aircraft part of <c>listAirOperationCandidates</c>.</para>
    /// <para>When to use: By <see cref="List"/>, for each free aircraft.</para>
    /// <para>Expected outcome: The rows, or none when no infantry can reach the aircraft or no city qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view, terrain and running operations.</param>
    /// <param name="air">The aircraft.</param>
    /// <param name="own">The seat's units.</param>
    /// <param name="busy">The units in running operations.</param>
    /// <param name="cities">The cities to try, best first.</param>
    private static ImmutableArray<OperationCandidate> ForAircraft(AirCandidateInput input, MatchUnit air, MatchUnit[] own, HashSet<UnitId> busy, CampaignCity[] cities)
    {
        Dictionary<HexCell, int> steps = CampaignLand.Steps(input.View.Map, [air.Cell], OperationRules.MusterMaxLandSteps);
        bool musterEnterable = input.Terrain.LandUnitCanEnter(air.Cell);
        MatchUnit[] infantry =
        [
            .. own
                .Where(unit => unit.Type == UnitType.Infantry && unit.Carrier is null && !busy.Contains(unit.Id) && !input.ProtectedUnitIds.Contains(unit.Id)
                    && steps.ContainsKey(unit.Cell) && (musterEnterable || unit.Cell == air.Cell))
                .OrderBy(unit => steps[unit.Cell])
                .ThenBy(unit => unit.Id.ToString(), StringComparer.Ordinal)
                .Take(CargoSlots.AirSlots / CargoSlots.InfantryCost),
        ];
        if (infantry.Length == 0)
        {
            return [];
        }

        HexCell[] airports = LaunchAirports(input, air);
        List<OperationCandidate> kept = [];
        foreach (CampaignCity city in cities)
        {
            if (input.OnlyObjective is null && kept.Count >= OperationRules.MenuAirRows)
            {
                break;
            }

            if (city.Cell == air.Cell || input.Terrain.EnemyUnitsWithin(city.Cell, 0) > 0 || city.KnownFortifiedCount > 0
                || !input.Terrain.LandUnitCanOccupy(city.Cell) || LaunchAirportForCity(air.Cell, airports, city.Cell) is not { } landing)
            {
                continue;
            }

            int eta = infantry.Max(unit => steps[unit.Cell]) + 1 + (landing == air.Cell ? 0 : 1);
            kept.Add(new OperationCandidate
            {
                Method = OperationChoiceMethod.Air,
                Objective = city.Cell,
                Muster = air.Cell,
                Landing = landing,
                Units = [.. infantry.Select(unit => unit.Id)],
                Carriers = [air.Id],
                EtaTurns = eta,
                UrbanCells = city.UrbanCells,
                InEnemyHome = city.InEnemyHome,
                KnownFortifiedCount = city.KnownFortifiedCount,
                Defenders = input.Terrain.EnemyUnitsWithin(city.Cell, LiftRules.ObjectiveClearRadius),
                Reinforcers = LiftRules.CountObjectiveReinforcers(input.Terrain.Units, input.View.Seat, city.Cell, eta),
                Clear = true,
            });
        }

        return [.. kept];
    }

    /// <summary>Tells whether the seat holds an airport on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The airport check of the free aircraft and of the launch hexes: the seat controls the hex and it has an airport the seat knows.</para>
    /// <para>When to use: By <see cref="List"/>.</para>
    /// <para>Expected outcome: True when the seat controls an airport there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view.</param>
    /// <param name="cell">The hex.</param>
    private static bool HoldsAirport(AirCandidateInput input, HexCell cell) =>
        input.View.State.Control.TryGetValue(cell, out Owner controller) && controller == Owner.Of(input.View.Seat) && input.View.KnownInfrastructure(cell).Airports > 0;

    /// <summary>Lists the airports an aircraft could launch from.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>launchAirports</c>: the airports the ferry chain reaches, and the aircraft's own airport.</para>
    /// <para>When to use: By <see cref="ForAircraft"/>.</para>
    /// <para>Expected outcome: The airports in any order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view.</param>
    /// <param name="air">The aircraft.</param>
    private static HexCell[] LaunchAirports(AirCandidateInput input, MatchUnit air)
    {
        HexCell[] held = [.. input.View.State.Control.Where(pair => pair.Value.Seat == input.View.Seat && HoldsAirport(input, pair.Key)).Select(pair => pair.Key)];
        HashSet<HexCell> airports = [.. FerryRoutes.Reachable(input.View.Map, input.View.State, air, held)];
        if (HoldsAirport(input, air.Cell))
        {
            airports.Add(air.Cell);
        }

        return [.. airports];
    }

    /// <summary>Picks the airport an aircraft launches from for a city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>launchAirportForCity</c>: the aircraft's own airport when it is within strike range of the city, else the lowest airport in range.</para>
    /// <para>When to use: By <see cref="ForAircraft"/>.</para>
    /// <para>Expected outcome: The airport, or null when none is in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The aircraft's own hex.</param>
    /// <param name="airports">The airports the aircraft could use.</param>
    /// <param name="city">The city.</param>
    private static HexCell? LaunchAirportForCity(HexCell origin, HexCell[] airports, HexCell city)
    {
        if (airports.Contains(origin) && HexRange.IsWithin(origin, city, CombatValues.AirStrikeRange))
        {
            return origin;
        }

        HexCell[] inRange = [.. airports.Where(airport => HexRange.IsWithin(airport, city, CombatValues.AirStrikeRange)).Order()];
        return inRange.Length == 0 ? null : inRange[0];
    }
}
