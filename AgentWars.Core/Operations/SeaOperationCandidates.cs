using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Builds the forces and candidates of operations by sea.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaOperationCandidates.ts</c>: which ground units and ships sail from which port, and which enemy cities such a force could take.</para>
/// <para>When to use: By the campaign sea routes, which only need the force, and by the Operation Options table, which needs the candidates.</para>
/// <para>Expected outcome: The same force and candidates as the reference, in the same order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeaOperationCandidates
{
    /// <summary>Picks the force a seat could sail now.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildSeaLiftForce</c>. It takes the free ships and ground units, caps the force by the lift share, tries the nearest ports and keeps the port with the most units, then the fewest land steps, then the lower hex.</para>
    /// <para>When to use: When sea routes or sea candidates are listed.</para>
    /// <para>Expected outcome: The force, or null when no free ship, too few ground units, no cap room or no port force exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view, terrain, running operations and shares.</param>
    public static SeaLiftForce? BuildForce(SeaLiftForceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Debug("Building a sea lift force for {0}", input.View.Seat);
        MatchState state = input.View.State;
        var seat = input.View.Seat;
        ImmutableArray<MatchUnit> units = input.Terrain.Units;
        MatchUnit[] own = [.. units.Where(unit => unit.Owner.Seat == seat)];
        HashSet<UnitId> busy = [.. input.Active.SelectMany(operation => operation.Units.Concat(operation.Carriers))];
        MatchUnit[] freeShips = [.. own
            .Where(unit => unit.Type == UnitType.Naval
                && !busy.Contains(unit.Id)
                && !input.ProtectedUnitIds.Contains(unit.Id)
                && !units.Any(cargo => cargo.Carrier == unit.Id)
                && input.Terrain.EnemyUnitsWithin(unit.Cell, CombatValues.WeaponRange(UnitType.Naval)) == 0)
            .OrderBy(unit => unit.Id.ToString(), StringComparer.Ordinal)];
        if (freeShips.Length == 0)
        {
            return null;
        }

        MatchUnit[] available = [.. own.Where(unit => LiftRules.IsGround(unit.Type)
            && unit.Carrier is null
            && !busy.Contains(unit.Id)
            && !input.ProtectedUnitIds.Contains(unit.Id)
            && (input.EligibleUnitIds is null || input.EligibleUnitIds.Contains(unit.Id)))];
        if (available.Length < OperationRules.MinGroundUnits)
        {
            return null;
        }

        int? cap = ForceCap(input, own, busy);
        if (cap is null)
        {
            return null;
        }

        Dictionary<HexCell, int> fromTroops = CampaignLand.Steps(input.View.Map, available.Select(unit => unit.Cell), OperationRules.MusterMaxLandSteps);
        HexCell[] ports = [.. state.Control
            .Where(pair => pair.Value.Seat == seat && input.View.Map.Hexes.ContainsKey(pair.Key) && input.View.KnownInfrastructure(pair.Key).Seaports > 0
                && input.Terrain.EmbarkLegal(pair.Key) && input.Terrain.ShipCanEnter(pair.Key) && fromTroops.ContainsKey(pair.Key))
            .Select(pair => pair.Key)
            .OrderBy(cell => fromTroops[cell])
            .ThenBy(cell => cell)
            .Take(OperationRules.MusterCandidateLimit)];
        SeaLiftForce? best = ports
            .Select(port => ForceAtPort(input, port, available, freeShips, cap.Value))
            .OfType<SeaLiftForce>()
            .OrderByDescending(force => force.Units.Length)
            .ThenBy(force => force.TotalSteps)
            .ThenBy(force => force.Port)
            .FirstOrDefault();
        return best;
    }

    /// <summary>Lists the sea operations a seat could launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listSeaOperationCandidates</c>. The clear cities come first, each in rank order, and a city is listed when a landing hex can be reached by sea from the force's port.</para>
    /// <para>When to use: When the Operation Options table is built, and when a reply names a city.</para>
    /// <para>Expected outcome: At most <see cref="OperationRules.MenuSize"/> candidates, from at most <see cref="OperationRules.ObjectiveTestLimit"/> tested cities, unless one city is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view, terrain, running operations and shares.</param>
    public static ImmutableArray<OperationCandidate> List(SeaCandidateInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Debug("Listing sea operation candidates for {0}", input.View.Seat);
        SeaLiftForce? force = BuildForce(new SeaLiftForceInput
        {
            View = input.View,
            Terrain = input.Terrain,
            Active = input.Active,
            ProtectedUnitIds = input.ProtectedUnitIds,
            GroundShare = new SeaLiftGroundShare(input.HasCampaignPlan, input.Settings?.LiftGroundShare, input.ReserveForCampaignLift),
        });
        if (force is null)
        {
            return [];
        }

        ImmutableArray<CampaignCity> ranked = LiftRules.RankCities(CampaignObjectiveFlow.KnownCitiesFor(input.View, ImmutableHashSet<Seats.SeatId>.Empty));
        CampaignCity[] pool = input.OnlyObjective is { } named ? [.. ranked.Where(city => city.Cell == named)] : [.. ranked];
        HashSet<HexCell> clear = [.. pool.Where(city => input.Terrain.EnemyUnitsWithin(city.Cell, LiftRules.ObjectiveClearRadius) == 0).Select(city => city.Cell)];
        IEnumerable<CampaignCity> ordered = input.OnlyObjective is null ? pool.Where(city => clear.Contains(city.Cell)).Concat(pool.Where(city => !clear.Contains(city.Cell))) : pool;
        List<OperationCandidate> candidates = [];
        int tested = 0;
        foreach (CampaignCity city in ordered)
        {
            if (input.OnlyObjective is null && (candidates.Count >= OperationRules.MenuSize || tested >= OperationRules.ObjectiveTestLimit))
            {
                break;
            }

            tested++;
            if (BestLanding(input.Terrain, force.Port, city.Cell) is not { } landing)
            {
                continue;
            }

            int eta = force.MusterTurns + landing.Turns + 1;
            int defenders = input.Terrain.EnemyUnitsWithin(city.Cell, LiftRules.ObjectiveClearRadius);
            candidates.Add(new OperationCandidate
            {
                Method = OperationChoiceMethod.Sea,
                Objective = city.Cell,
                Muster = force.Port,
                Landing = landing.Cell,
                Units = [.. force.Units.Select(unit => unit.Id)],
                Carriers = [.. force.Ships.Select(ship => ship.Id)],
                EtaTurns = eta,
                UrbanCells = city.UrbanCells,
                InEnemyHome = city.InEnemyHome,
                KnownFortifiedCount = city.KnownFortifiedCount,
                Defenders = defenders,
                Reinforcers = LiftRules.CountObjectiveReinforcers(input.Terrain.Units, input.View.Seat, city.Cell, eta),
                Clear = defenders == 0,
            });
        }

        return [.. candidates];
    }

    /// <summary>Finds the landing hex with the shortest arrival.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the landing loop of <c>listSeaOperationCandidates</c>: the fewest sailing turns, then the lower hex.</para>
    /// <para>When to use: By <see cref="List"/>, for each city.</para>
    /// <para>Expected outcome: The hex and its turns, or null when no landing hex can be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The lift terrain.</param>
    /// <param name="port">The port the force sails from.</param>
    /// <param name="city">The city.</param>
    private static (HexCell Cell, int Turns)? BestLanding(LiftTerrain terrain, HexCell port, HexCell city)
    {
        (HexCell Cell, int Turns)? landing = null;
        foreach (HexCell hex in terrain.LandingHexes(city))
        {
            if (terrain.ArrivalSailTurns(port, hex) is not { } turns)
            {
                continue;
            }

            if (landing is null || turns < landing.Value.Turns || (turns == landing.Value.Turns && hex < landing.Value.Cell))
            {
                landing = (hex, turns);
            }
        }

        return landing;
    }

    /// <summary>Gives the most ground units a new lift may carry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cap part of <c>buildSeaLiftForce</c>: the whole cap by the lift share, and the raid room when raids leave room for a campaign lift.</para>
    /// <para>When to use: By <see cref="BuildForce"/>.</para>
    /// <para>Expected outcome: The cap, or null when it is below the operation minimum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The shares and operations.</param>
    /// <param name="own">The seat's units.</param>
    /// <param name="busy">The units in running operations.</param>
    private static int? ForceCap(SeaLiftForceInput input, MatchUnit[] own, HashSet<UnitId> busy)
    {
        MatchUnit[] ground = [.. own.Where(unit => LiftRules.IsGround(unit.Type))];
        int committed = ground.Count(unit => unit.Carrier is not null || busy.Contains(unit.Id));
        double share = LiftRules.ShareFor(input.GroundShare.HasCampaignPlan, input.GroundShare.CampaignShare);
        int whole = LiftRules.GroundCap(ground.Length, committed, share);
        int? raidRoom = null;
        if (input.GroundShare.ReserveForCampaignLift)
        {
            HashSet<UnitId> raidUnits = [.. input.Active.Where(operation => operation.PurposeOrRaid != OperationPurpose.Campaign).SelectMany(operation => operation.Units)];
            raidRoom = LiftRules.RaidRoom(ground.Length, ground.Count(unit => raidUnits.Contains(unit.Id)), share);
        }

        if (whole < OperationRules.MinGroundUnits)
        {
            return null;
        }

        int cap = raidRoom is { } room ? Math.Min(whole, room) : whole;
        return cap < OperationRules.MinGroundUnits ? null : cap;
    }

    /// <summary>Builds the force that would sail from one port.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>forceAtPort</c>: the nearest ground units, as many as the cap and the ships at the port can carry, and the ships that reach the port soonest.</para>
    /// <para>When to use: By <see cref="BuildForce"/>, for each port.</para>
    /// <para>Expected outcome: The force, or null when no ship reaches the port or fewer than the minimum units fit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The view and terrain.</param>
    /// <param name="port">The port.</param>
    /// <param name="available">The ground units that may sail.</param>
    /// <param name="freeShips">The ships that may carry them.</param>
    /// <param name="cap">The most units the force may hold.</param>
    private static SeaLiftForce? ForceAtPort(SeaLiftForceInput input, HexCell port, MatchUnit[] available, MatchUnit[] freeShips, int cap)
    {
        Dictionary<HexCell, int> steps = CampaignLand.Steps(input.View.Map, [port], OperationRules.MusterMaxLandSteps);
        bool portEnterable = input.Terrain.LandUnitCanEnter(port);
        Dictionary<UnitId, int> sailByShip = [];
        foreach (MatchUnit ship in freeShips)
        {
            if (input.Terrain.SailTurns(ship.Cell, port) is { } turns)
            {
                sailByShip[ship.Id] = turns;
            }
        }

        if (sailByShip.Count == 0)
        {
            return null;
        }

        List<MatchUnit> chosen = [.. available
            .Where(unit => steps.ContainsKey(unit.Cell) && (portEnterable || unit.Cell == port))
            .OrderBy(unit => steps[unit.Cell])
            .ThenBy(unit => unit.Type == UnitType.Infantry ? 0 : 1)
            .ThenBy(unit => unit.Id.ToString(), StringComparer.Ordinal)
            .Take(cap)];
        MatchUnit[] shipsHere = [.. freeShips.Where(ship => sailByShip.ContainsKey(ship.Id))];
        while (chosen.Count > 0 && LiftRules.ShipsNeeded(chosen.Select(unit => unit.Type)) > shipsHere.Length)
        {
            chosen.RemoveAt(chosen.Count - 1);
        }

        if (chosen.Count < OperationRules.MinGroundUnits)
        {
            return null;
        }

        int needed = LiftRules.ShipsNeeded(chosen.Select(unit => unit.Type));
        MatchUnit[] ships = [.. shipsHere
            .OrderBy(ship => sailByShip[ship.Id])
            .ThenBy(ship => ship.Id.ToString(), StringComparer.Ordinal)
            .Take(needed)];
        int totalSteps = chosen.Sum(unit => steps[unit.Cell]);
        int farthest = chosen.Max(unit => steps[unit.Cell]);
        int slowest = ships.Length == 0 ? 0 : ships.Max(ship => sailByShip[ship.Id]);
        return new SeaLiftForce(port, [.. chosen], [.. ships], totalSteps, Math.Max(farthest, slowest));
    }
}
