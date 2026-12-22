using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>The rules of lifts by sea.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class LiftRules
{
    /// <summary>The hexes round a lift target within which enemy units count against the lift</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ObjectiveClearRadius = 2;

    /// <summary>The share of its ground units that a seat with a campaign may carry in lifts</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the lift rules.</para>
    /// <para>Expected outcome: 0.25.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxGroundShare = 0.25;

    /// <summary>The share of its ground units that a seat with no campaign may carry in lifts</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the lift rules.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxGroundShareNoCampaign = 0.5;

    /// <summary>The part of the lift share that raids may use while campaign units are stranded</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the lift rules.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RaidShareWhileStranded = 0.5;

    /// <summary>Tells whether a unit type is a ground unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isLandUnitType</c> for the lift rules.</para>
    /// <para>When to use: When ground units are picked for a lift.</para>
    /// <para>Expected outcome: True for infantry and armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static bool IsGround(UnitType type) => type is UnitType.Infantry or UnitType.Armor;

    /// <summary>Gives the share of ground units that lifts may carry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>liftShareFor</c>. A seat with a campaign plan uses its posture's share, and one without uses at least half.</para>
    /// <para>When to use: When the lift cap is counted.</para>
    /// <para>Expected outcome: A share between 0 and 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasCampaignPlan">Whether the seat has a campaign plan.</param>
    /// <param name="campaignShare">The posture's share, if any.</param>
    public static double ShareFor(bool hasCampaignPlan, double? campaignShare) =>
        hasCampaignPlan ? campaignShare ?? MaxGroundShare : Math.Max(MaxGroundShareNoCampaign, campaignShare ?? MaxGroundShareNoCampaign);

    /// <summary>Gives the ground units that a new lift may still carry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>liftGroundCap</c>.</para>
    /// <para>When to use: When a sea force is built.</para>
    /// <para>Expected outcome: Zero or more units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groundUnitCount">The seat's ground units.</param>
    /// <param name="committedCount">The ground units already in operations or aboard.</param>
    /// <param name="share">The share of ground units that lifts may carry.</param>
    public static int GroundCap(int groundUnitCount, int committedCount, double share) =>
        Math.Max(0, (int)Math.Floor(groundUnitCount * share) - committedCount);

    /// <summary>Gives the ground units that raids may still carry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>liftRaidRoom</c>: raids may use half the lift share while units are stranded, so campaign lifts keep the rest.</para>
    /// <para>When to use: When a sea force is built for a seat that reserves room for a campaign lift.</para>
    /// <para>Expected outcome: Zero or more units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groundUnitCount">The seat's ground units.</param>
    /// <param name="raidCommittedCount">The ground units already in raids.</param>
    /// <param name="share">The share of ground units that lifts may carry.</param>
    public static int RaidRoom(int groundUnitCount, int raidCommittedCount, double share)
    {
        int whole = (int)Math.Floor(groundUnitCount * share);
        return Math.Max(0, (int)Math.Floor(whole * RaidShareWhileStranded) - raidCommittedCount);
    }

    /// <summary>Ranks cities for a lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>rankLiftCities</c>: the most urban hexes first, then the lower hex.</para>
    /// <para>When to use: When sea candidates are listed.</para>
    /// <para>Expected outcome: A new ordered list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cities">The cities.</param>
    public static ImmutableArray<CampaignCity> RankCities(IEnumerable<CampaignCity> cities)
    {
        ArgumentNullException.ThrowIfNull(cities);
        return [.. cities.OrderByDescending(city => city.UrbanCells).ThenBy(city => city.Cell)];
    }

    /// <summary>Picks the units that fill a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>fillShip</c>: armor first, then infantry, each in code order, while the ship has room.</para>
    /// <para>When to use: When a ship is loaded for a lift.</para>
    /// <para>Expected outcome: The chosen units in loading order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidates">The units that could board.</param>
    public static ImmutableArray<UnitId> FillShip(IEnumerable<UnitId> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        UnitId[] pool = [.. candidates];
        List<UnitId> chosen = [];
        foreach (UnitId id in OfType(pool, UnitType.Armor).Concat(OfType(pool, UnitType.Infantry)))
        {
            if (CargoSlots.Carries(UnitType.Naval, id.Type) && CargoSlots.Fits(UnitType.Naval, chosen.Select(unit => unit.Type).Append(id.Type)))
            {
                chosen.Add(id);
            }
        }

        return [.. chosen];
    }

    /// <summary>Counts the ships a load needs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>shipsNeeded</c>.</para>
    /// <para>When to use: When a force is cut to the ships at a port.</para>
    /// <para>Expected outcome: The slots the load takes, over the slots of a ship, rounded up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="types">The unit types of the load.</param>
    public static int ShipsNeeded(IEnumerable<UnitType> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        return (int)Math.Ceiling(CargoSlots.SlotsUsed(types) / (double)CargoSlots.ShipSlots);
    }

    /// <summary>Counts the enemy ground units that could reinforce a city in time.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>countObjectiveReinforcers</c>. Only the units that the caller passes count, and the planners pass the units that the seat sees. The reference read every unit from its database, which let a lift see enemy units that the seat had never seen (Reference Bugs Fixed in the Port, in the combat rules).</para>
    /// <para>When to use: When a lift's strength is tested.</para>
    /// <para>Expected outcome: The ground units of other sides within the turns of the city but outside its clear radius.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units that the seat sees.</param>
    /// <param name="seat">The seat that plans the lift.</param>
    /// <param name="city">The city.</param>
    /// <param name="etaTurns">The turns until the lift lands.</param>
    public static int CountObjectiveReinforcers(IEnumerable<MatchUnit> units, SeatId seat, HexCell city, int etaTurns)
    {
        ArgumentNullException.ThrowIfNull(units);
        return units.Count(unit => unit.Owner.Seat != seat
            && IsGround(unit.Type)
            && HexRange.IsWithin(city, unit.Cell, etaTurns)
            && !HexRange.IsWithin(city, unit.Cell, ObjectiveClearRadius));
    }

    /// <summary>Lists the ground units a lift must leave alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>liftProtectedUnitIds</c>: the defenders, the withheld units and the seat's ground units in contact with an enemy.</para>
    /// <para>When to use: When a sea force is built.</para>
    /// <para>Expected outcome: The ids of the protected units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">Every unit on the map, as the reference's lift planning reads them.</param>
    /// <param name="seat">The seat that plans the lift.</param>
    /// <param name="enemiesWithin">Counts the enemy units within a radius of a hex, as <see cref="LiftTerrain.EnemyUnitsWithin"/> does.</param>
    /// <param name="kept">The defenders and the withheld units.</param>
    public static HashSet<UnitId> ProtectedUnitIds(IEnumerable<MatchUnit> units, SeatId seat, Func<HexCell, int, int> enemiesWithin, IEnumerable<UnitId> kept)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(enemiesWithin);
        ArgumentNullException.ThrowIfNull(kept);
        HashSet<UnitId> protectedIds = [.. kept];
        foreach (MatchUnit unit in units.Where(unit => unit.Owner.Seat == seat && IsGround(unit.Type)))
        {
            if (enemiesWithin(unit.Cell, CampaignRules.ContactRadius) > 0)
            {
                protectedIds.Add(unit.Id);
            }
        }

        return protectedIds;
    }

    /// <summary>Lists the ids of one unit type in code order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the <c>byType</c> helper of <c>fillShip</c>.</para>
    /// <para>When to use: By <see cref="FillShip"/>.</para>
    /// <para>Expected outcome: The ids sorted by their text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The ids.</param>
    /// <param name="type">The unit type.</param>
    private static IEnumerable<UnitId> OfType(IEnumerable<UnitId> ids, UnitType type) =>
        ids.Where(id => id.Type == type).OrderBy(id => id.ToString(), StringComparer.Ordinal);
}
