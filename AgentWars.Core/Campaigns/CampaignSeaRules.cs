using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Operations;

namespace AgentWars.Core.Campaigns;

/// <summary>The rules of a campaign that sails.</summary>
/// <remarks>
/// <para>Purpose: Ports the parts of <c>campaignSeaRules.ts</c> that decide whether a sea target has expired, which approach a target needs and which target to skip.</para>
/// <para>When to use: When a campaign objective is resolved.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class CampaignSeaRules
{
    /// <summary>Tells whether a sea target waited too long for its lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignSeaTargetExpired</c>.</para>
    /// <para>When to use: When a stored campaign is resolved.</para>
    /// <para>Expected outcome: True when the approach is sea, the target is not reachable by land, no lift runs and more than <see cref="CampaignSeaConstants.SeaLaunchWaitTurns"/> turns passed since the launch, or since the choice when none launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="objective">The stored campaign.</param>
    /// <param name="turnNumber">The turn now.</param>
    /// <param name="landReachable">Whether the force can reach the target by land.</param>
    /// <param name="liftRunning">Whether a campaign lift is under way.</param>
    public static bool TargetExpired(Campaign objective, int turnNumber, bool landReachable, bool liftRunning)
    {
        ArgumentNullException.ThrowIfNull(objective);
        return objective.Approach == CampaignApproach.Sea
            && !landReachable
            && !liftRunning
            && turnNumber - (objective.LiftLaunchedTurn ?? objective.ChosenTurn) > CampaignSeaConstants.SeaLaunchWaitTurns;
    }

    /// <summary>Tells which approach a target needs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignApproachFor</c>: sea when a sea route is known and the land steps are missing or beyond the reach limit.</para>
    /// <para>When to use: When a campaign is chosen or kept.</para>
    /// <para>Expected outcome: Land or sea.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="landSteps">The land steps, if any.</param>
    /// <param name="seaSteps">The sea steps, if any.</param>
    public static CampaignApproach ApproachFor(int? landSteps, int? seaSteps) =>
        seaSteps is not null && (landSteps is null || landSteps > CampaignRules.ReachLimitSteps) ? CampaignApproach.Sea : CampaignApproach.Land;

    /// <summary>Finds the target to leave out of this turn's choice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignSkipFor</c>: an expired sea target is skipped from now, and a skip stored earlier lasts while it is active.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The skip, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored campaign, or null.</param>
    /// <param name="turnNumber">The turn now.</param>
    /// <param name="storedLandReachable">Whether the force can reach the stored target by land.</param>
    /// <param name="liftRunning">Whether a campaign lift is under way.</param>
    public static CampaignSkip? SkipFor(Campaign? stored, int turnNumber, bool storedLandReachable, bool liftRunning)
    {
        GameLog.Trace("Looking for a campaign target to skip on turn {0}", turnNumber);
        if (stored is null)
        {
            return null;
        }

        return TargetExpired(stored, turnNumber, storedLandReachable, liftRunning) ? new CampaignSkip(stored.Target, turnNumber) : ActiveSkip(stored, turnNumber);
    }

    /// <summary>Gives the skip that is still in force.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>activeCampaignSkip</c>.</para>
    /// <para>When to use: When a target is chosen or overridden.</para>
    /// <para>Expected outcome: The stored skip while fewer than <see cref="CampaignSeaConstants.SeaSkipTurns"/> turns have passed, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored campaign, or null.</param>
    /// <param name="turnNumber">The turn now.</param>
    public static CampaignSkip? ActiveSkip(Campaign? stored, int turnNumber) =>
        stored?.Skipped is { } skip && turnNumber - skip.Turn < CampaignSeaConstants.SeaSkipTurns ? skip : null;

    /// <summary>Gives the ground units a campaign lift needs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftRequiredUnits</c>: the force ratio times the defenders and reinforcers, less the friendly units nearby, and never fewer than the operation minimum.</para>
    /// <para>When to use: When a sea route to a city is tested.</para>
    /// <para>Expected outcome: At least <see cref="OperationRules.MinGroundUnits"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="defenders">The enemy units near the city.</param>
    /// <param name="reinforcers">The enemy ground units that could reach it in time.</param>
    /// <param name="friendlyNearby">The friendly ground units already near it.</param>
    public static int LiftRequiredUnits(int defenders, int reinforcers, int friendlyNearby) =>
        Math.Max(OperationRules.MinGroundUnits, (int)Math.Ceiling(CampaignSeaConstants.LiftForceRatio * (defenders + reinforcers)) - friendlyNearby);

    /// <summary>Gives the turns in which reinforcers count.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftReinforcerTurns</c>: the sailing time, capped by the reinforcer window.</para>
    /// <para>When to use: When a sea route to a city is tested.</para>
    /// <para>Expected outcome: At most <see cref="CampaignSeaConstants.LiftReinforcerWindowTurns"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="etaTurns">The turns until the lift lands.</param>
    public static int LiftReinforcerTurns(int etaTurns) => Math.Min(etaTurns, CampaignSeaConstants.LiftReinforcerWindowTurns);

    /// <summary>Chooses the cities a campaign lift could reach, with a route to each.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseCampaignSeaRoutes</c>. Cities that the force cannot walk to are ranked by score, the best few are routed from the nearest ports, and a city is kept when the lift force is large enough.</para>
    /// <para>When to use: Once for each consultation, through <see cref="CampaignSeaFlow"/>.</para>
    /// <para>Expected outcome: A route for each city a lift could take, in the order the cities were tested.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The cities, ports and measuring functions.</param>
    public static IReadOnlyDictionary<HexCell, CampaignSeaRoute> ChooseRoutes(CampaignSeaRouteInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Debug("Choosing sea routes for {0} cities", input.Cities.Length);
        Dictionary<HexCell, CampaignSeaRoute> routes = [];
        if (input.Ports.IsEmpty || input.LiftCapacity < OperationRules.MinGroundUnits)
        {
            return routes;
        }

        int baseSteps = input.Ports[0].LandSteps + CampaignSeaConstants.SeaStepPenalty;
        CampaignCity[] candidates = [.. input.Cities
            .Where(city => city.Cell != input.Skip && (!input.ForceLandStepsByCity.TryGetValue(city.Cell, out int landSteps) || landSteps > CampaignTargetSelection.MaxLandSteps) && !input.LandingHexes(city.Cell).IsEmpty)
            .OrderBy(city => city, Comparer<CampaignCity>.Create((left, right) =>
                CampaignTargetSelection.ScoreBeats(left, baseSteps, right, baseSteps) ? -1
                : CampaignTargetSelection.ScoreBeats(right, baseSteps, left, baseSteps) ? 1
                : Comparer<HexCell>.Default.Compare(left.Cell, right.Cell)))];
        List<CampaignCity> tested = [.. candidates.Where(city => !city.HeldByPactPartner).Take(CampaignSeaConstants.SeaCityTestLimit)];
        CampaignCity? must = candidates.FirstOrDefault(city => city.Cell == input.MustTest);
        if (must is not null && !tested.Contains(must))
        {
            tested.Add(must);
        }

        foreach (CampaignCity city in tested)
        {
            CampaignSeaRoute? route = BestRoute(input, city.Cell);
            if (route is null || route.SeaSteps > CampaignSeaConstants.SeaReachLimitSteps)
            {
                continue;
            }

            int required = LiftRequiredUnits(
                input.DefendersNear(city.Cell),
                input.ReinforcersFor(city.Cell, LiftReinforcerTurns(route.SeaSteps - CampaignSeaConstants.SeaStepPenalty + 1)),
                0);
            if (input.LiftCapacity >= required)
            {
                routes[city.Cell] = route;
            }
        }

        return routes;
    }

    /// <summary>Finds the shortest route to a city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>bestRouteForCity</c>. For each port, the landing hexes nearest by hops are tried, and the route with the fewest steps wins, then the lower port, then the lower landing.</para>
    /// <para>When to use: By <see cref="ChooseRoutes"/>, for each tested city.</para>
    /// <para>Expected outcome: The route, or null when no port can sail to a landing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The ports and measuring functions.</param>
    /// <param name="city">The city.</param>
    private static CampaignSeaRoute? BestRoute(CampaignSeaRouteInput input, HexCell city)
    {
        ImmutableArray<HexCell> landings = input.LandingHexes(city);
        CampaignSeaRoute? best = null;
        foreach (CampaignSeaPort port in input.Ports)
        {
            IEnumerable<HexCell> nearest = landings
                .Select(landing => (Landing: landing, Hops: input.HopDistance(port.Cell, landing)))
                .OrderBy(entry => entry.Hops is null ? 1 : 0)
                .ThenBy(entry => entry.Hops ?? 0)
                .ThenBy(entry => entry.Landing)
                .Take(CampaignSeaConstants.SeaLandingTestLimit)
                .Select(entry => entry.Landing);
            foreach (HexCell landing in nearest)
            {
                if (input.SailTurns(port.Cell, landing) is not { } sail)
                {
                    continue;
                }

                int seaSteps = port.LandSteps + sail + CampaignSeaConstants.SeaStepPenalty;
                if (best is null
                    || seaSteps < best.SeaSteps
                    || (seaSteps == best.SeaSteps && (port.Cell < best.Port || (port.Cell == best.Port && landing < best.Landing))))
                {
                    best = new CampaignSeaRoute(city, port.Cell, landing, seaSteps);
                }
            }
        }

        return best;
    }
}
