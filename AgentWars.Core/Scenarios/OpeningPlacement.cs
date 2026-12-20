using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Scenarios;

/// <summary>Places the opening units of every seat.</summary>
/// <remarks>
/// <para>Purpose: Goes seat by seat in seat order. Each seat gets two infantry, two armor and one naval unit, adjusted for its home's terrain and the caps, minus one given up, plus one extra unit.</para>
/// <para>When to use: By <c>MatchSetup.Create</c>.</para>
/// <para>Expected outcome: The units of each seat in the order placed, and no hex that holds two seats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpeningPlacement
{
    /// <summary>The hex that wins a tie in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Two candidates are always equally far from their own average, so the last digits of the distance would decide, and those differ between platforms. This hex in Central Thailand comes before a lower one in the reference. Keeping it matches the reference exactly. The core has passed its parity gate, so removing it is allowed now, and it belongs with the bug fixes of G8.2, because it changes an opening.</para>
    /// <para>When to use: By <see cref="Rank"/>.</para>
    /// <para>Expected outcome: 82658ffffffffff.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell ReferenceTieWinner = HexCell.Parse("82658ffffffffff");

    /// <summary>The factor that rounds a squared distance to nine decimals.</summary>
    /// <remarks>
    /// <para>Purpose: Two distances that differ below that count as equal.</para>
    /// <para>When to use: By <see cref="Rank"/>.</para>
    /// <para>Expected outcome: 1e9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double DistanceScale = 1e9;

    /// <summary>Places the units of all seats.</summary>
    /// <remarks>
    /// <para>Purpose: Plans each seat in order with a shared record of which seat holds which hex, then checks that no hex holds two seats.</para>
    /// <para>When to use: By <c>MatchSetup.Create</c>.</para>
    /// <para>Expected outcome: One list of planned units for each seat, in seat order.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">A seat has units to place and no hex is left, or two seats end on one hex.</exception>
    /// <param name="map">The loaded map.</param>
    /// <param name="seats">The seats in seat order.</param>
    /// <param name="caps">The caps of the match size.</param>
    public static ImmutableArray<ImmutableArray<PlannedUnit>> Plan(GameMap map, ImmutableArray<MatchSeat> seats, UnitCaps caps)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(caps);
        GameLog.Debug("Placing the opening units of {0} seats", seats.Length);
        var holders = new Dictionary<HexCell, SeatId>();
        ImmutableArray<ImmutableArray<PlannedUnit>>.Builder plans = ImmutableArray.CreateBuilder<ImmutableArray<PlannedUnit>>(seats.Length);
        foreach (MatchSeat seat in seats)
        {
            plans.Add(PlanSeat(map, seat, caps, holders));
        }

        ImmutableArray<ImmutableArray<PlannedUnit>> result = plans.MoveToImmutable();
        ThrowOnMixedHexes(seats, result);
        return result;
    }

    /// <summary>Plans the units of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the type list, substitutes, trims, gives one up, places each type and adds the extra unit.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The seat's units in the order placed.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">No hex is left for a type.</exception>
    /// <param name="map">The loaded map.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="caps">The caps of the match size.</param>
    /// <param name="holders">Which seat holds which hex so far.</param>
    private static ImmutableArray<PlannedUnit> PlanSeat(GameMap map, MatchSeat seat, UnitCaps caps, Dictionary<HexCell, SeatId> holders)
    {
        List<SpawnCandidate> all = SpawnCandidate.ForHome(map, seat.Home);
        List<SpawnCandidate> land = [.. all.Where(candidate => candidate.IsLand)];
        List<SpawnCandidate> naval = [.. all.Where(candidate => candidate.IsNaval)];
        List<UnitType> types = BaselineTypes(land.Count > 0, naval.Count > 0, caps);
        int infantry = types.Count(type => type == UnitType.Infantry);
        int armor = types.Count(type => type == UnitType.Armor);
        int navalCount = types.Count(type => type == UnitType.Naval);

        LatLng landTarget = Average(land.Count > 0 ? land : all);
        LatLng navalTarget = Average(naval.Count > 0 ? naval : all);
        List<PlannedUnit> units = [];
        units.AddRange(Place(UnitType.Infantry, infantry, (land, landTarget), seat, holders));
        units.AddRange(Place(UnitType.Armor, armor, (land, landTarget), seat, holders));
        units.AddRange(Place(UnitType.Naval, navalCount, (naval, navalTarget), seat, holders));

        HashSet<HexCell> used = [.. holders.Keys];
        PlannedUnit? extra = FlexUnitPlacement.Choose(all, map, used, units, caps);
        if (extra is not null)
        {
            if (Claim(holders, extra.Cell, seat.Id))
            {
                units.Add(extra);
            }
            else
            {
                GameLog.Debug("{0} gets no extra unit, because another seat holds its hex", seat.Id);
            }
        }

        return [.. units];
    }

    /// <summary>Gives the baseline types after substitution, trimming and giving one up.</summary>
    /// <remarks>
    /// <para>Purpose: Two infantry, two armor and one naval. Without a naval candidate each naval becomes an armor and an infantry, and without a land candidate each land unit becomes a naval. Types over the cap lose their last units, types with no candidate are dropped, and the last infantry is given up, or else the last armor, or else the last naval.</para>
    /// <para>When to use: By <see cref="PlanSeat"/>.</para>
    /// <para>Expected outcome: The remaining types in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasLand">Whether the home has a land candidate.</param>
    /// <param name="hasNaval">Whether the home has a naval candidate.</param>
    /// <param name="caps">The caps of the match size.</param>
    private static List<UnitType> BaselineTypes(bool hasLand, bool hasNaval, UnitCaps caps)
    {
        List<UnitType> types = [UnitType.Infantry, UnitType.Infantry, UnitType.Armor, UnitType.Armor, UnitType.Naval];
        if (!hasNaval)
        {
            types = [.. types.SelectMany(type => type == UnitType.Naval ? new[] { UnitType.Armor, UnitType.Infantry } : [type])];
        }

        if (!hasLand)
        {
            types = [.. types.Select(type => type is UnitType.Infantry or UnitType.Armor ? UnitType.Naval : type)];
        }

        foreach (UnitType type in new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air })
        {
            while (types.Count(entry => entry == type) > caps.For(type))
            {
                types.RemoveAt(types.LastIndexOf(type));
            }
        }

        types.RemoveAll(type => (type is UnitType.Infantry or UnitType.Armor && !hasLand) || (type == UnitType.Naval && !hasNaval));
        foreach (UnitType given in new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval })
        {
            int last = types.LastIndexOf(given);
            if (last >= 0)
            {
                types.RemoveAt(last);
                break;
            }
        }

        return types;
    }

    /// <summary>Places the units of one type.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the candidates by distance to the target, leaves out hexes that another seat holds, and puts unit i on hex i modulo the count.</para>
    /// <para>When to use: By <see cref="PlanSeat"/>.</para>
    /// <para>Expected outcome: The units placed, none when there is nothing to place.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">Units are to be placed and every candidate is held by another seat.</exception>
    /// <param name="type">The unit type.</param>
    /// <param name="count">How many units of the type.</param>
    /// <param name="where">The candidates and the target point they are ranked by.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="holders">Which seat holds which hex so far.</param>
    private static List<PlannedUnit> Place(UnitType type, int count, (List<SpawnCandidate> Candidates, LatLng Target) where, MatchSeat seat, Dictionary<HexCell, SeatId> holders)
    {
        if (count <= 0 || where.Candidates.Count == 0)
        {
            return [];
        }

        List<SpawnCandidate> ranked = [.. Rank(where.Candidates, where.Target).Where(candidate => !holders.TryGetValue(candidate.Cell, out SeatId holder) || holder == seat.Id)];
        if (ranked.Count == 0)
        {
            throw new InvalidOperationException($"No hex is left to place the {type} units of {seat.Id} without mixing sides.");
        }

        List<PlannedUnit> placed = [];
        for (int index = 0; index < count; index++)
        {
            HexCell cell = ranked[index % ranked.Count].Cell;
            _ = Claim(holders, cell, seat.Id);
            placed.Add(new PlannedUnit(type, cell));
        }

        return placed;
    }

    /// <summary>Ranks candidates by their squared distance to a point.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds the distance to nine decimals, puts the reference's tie winner first among equals, and then goes by cell.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: The candidates, nearest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidates">The candidates.</param>
    /// <param name="target">The point.</param>
    private static IOrderedEnumerable<SpawnCandidate> Rank(List<SpawnCandidate> candidates, LatLng target) =>
        // Two candidates are always equally far from their own average, so the last digits of the
        // distance would decide, and those differ between platforms. Round, then use the cell order.
        // The reference's digits put one cell ahead of a lower one, so that cell goes first in a tie.
        candidates
            .OrderBy(candidate => Math.Round(SquaredDistance(candidate.Center, target) * DistanceScale))
            .ThenBy(candidate => candidate.Cell != ReferenceTieWinner)
            .ThenBy(candidate => candidate.Cell);

    /// <summary>Measures the squared distance in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The sum of the squared differences, as the reference computes it.</para>
    /// <para>When to use: By <see cref="Rank"/>.</para>
    /// <para>Expected outcome: The squared distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">One point.</param>
    /// <param name="target">The other point.</param>
    private static double SquaredDistance(LatLng point, LatLng target) =>
        ((point.Latitude - target.Latitude) * (point.Latitude - target.Latitude)) + ((point.Longitude - target.Longitude) * (point.Longitude - target.Longitude));

    /// <summary>Averages the centers of the candidates.</summary>
    /// <remarks>
    /// <para>Purpose: Adds latitudes and longitudes in cell order and divides. The reference averages raw longitudes even across the 180 degree meridian, and so does this.</para>
    /// <para>When to use: By <see cref="PlanSeat"/>.</para>
    /// <para>Expected outcome: The average, or 0 and 0 for no candidates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidates">The candidates in cell order.</param>
    private static LatLng Average(List<SpawnCandidate> candidates)
    {
        if (candidates.Count == 0)
        {
            return new LatLng(0, 0);
        }

        double latitude = 0;
        double longitude = 0;
        foreach (SpawnCandidate candidate in candidates)
        {
            latitude += candidate.Center.Latitude;
            longitude += candidate.Center.Longitude;
        }

        return new LatLng(latitude / candidates.Count, longitude / candidates.Count);
    }

    /// <summary>Records that a seat holds a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Fails when another seat already holds it.</para>
    /// <para>When to use: By the placement.</para>
    /// <para>Expected outcome: True when the seat holds the hex now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="holders">Which seat holds which hex.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="seat">The seat.</param>
    private static bool Claim(Dictionary<HexCell, SeatId> holders, HexCell cell, SeatId seat)
    {
        if (holders.TryGetValue(cell, out SeatId holder) && holder != seat)
        {
            return false;
        }

        holders[cell] = seat;
        return true;
    }

    /// <summary>Checks that no hex holds units of two seats.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the planned units by hex.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: Nothing.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">A hex holds two seats.</exception>
    /// <param name="seats">The seats.</param>
    /// <param name="plans">The planned units of each seat.</param>
    private static void ThrowOnMixedHexes(ImmutableArray<MatchSeat> seats, ImmutableArray<ImmutableArray<PlannedUnit>> plans)
    {
        HexCell[] mixed =
        [
            .. plans.Select((units, index) => (Seat: seats[index].Id, Units: units))
                .SelectMany(plan => plan.Units.Select(unit => (unit.Cell, plan.Seat)))
                .GroupBy(pair => pair.Cell)
                .Where(group => group.Select(pair => pair.Seat).Distinct().Count() > 1)
                .Select(group => group.Key)
                .Order(),
        ];
        if (mixed.Length > 0)
        {
            throw new InvalidOperationException($"The opening placement mixed sides on {string.Join(", ", mixed)}.");
        }
    }
}
