using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Launches the campaign lift of a seat.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignLiftLaunch.ts</c>: the landing hexes of a campaign lift, and the lift itself when the force that cannot walk to the campaign is big enough for what stands at the target.</para>
/// <para>When to use: After each turn, for each seat that a commander leads, and when a lift's landing is picked.</para>
/// <para>Expected outcome: The same lift as the reference, or none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignLiftLaunch
{
    /// <summary>Lists the hexes a campaign lift may land on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftLandings</c>: the landing hexes beside the target, and the hexes the seat holds within <see cref="CampaignSeaConstants.LiftLandingMaxSteps"/> land steps of it where ships may unload.</para>
    /// <para>When to use: When a lift is launched and when its landing is picked.</para>
    /// <para>Expected outcome: The hexes in code order, without repeats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="terrain">The lift terrain.</param>
    /// <param name="target">The campaign's target.</param>
    public static ImmutableArray<HexCell> Landings(CommanderView view, LiftTerrain terrain, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(terrain);
        Dictionary<HexCell, int> near = CampaignLand.Steps(view.Map, [target], CampaignSeaConstants.LiftLandingMaxSteps);
        IEnumerable<HexCell> held = view.State.Control
            .Where(pair => pair.Value.Seat == view.Seat && near.ContainsKey(pair.Key) && terrain.DebarkLegal(pair.Key) && terrain.ShipCanEnter(pair.Key))
            .Select(pair => pair.Key);
        return [.. terrain.LandingHexes(target).Concat(held).Distinct().Order()];
    }

    /// <summary>Builds the campaign lift a seat could launch now.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftForSeat</c>. The seat needs a campaign target that is a known enemy city, a free lift slot, at least two units that cannot walk to the campaign, a landing, a force and a route, and the force must be at least the required units. The operation flow passes the whole match as the units that count, as the reference does.</para>
    /// <para>When to use: Once for each seat after a turn.</para>
    /// <para>Expected outcome: The lift in its muster phase, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="active">The operations that run now.</param>
    /// <param name="withheld">The units that other rules hold back.</param>
    public static Operation? ForSeat(CommanderView view, ImmutableArray<Operation> active, IReadOnlySet<UnitId> withheld)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(withheld);
        MatchState state = view.State;
        var seat = view.Seat;
        GameLog.Debug("Building the campaign lift of {0} on turn {1}", seat, state.TurnNumber);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        if (own.Memory.Campaign is not { } objective || CampaignStrandedUnits.ObjectiveBlock(view, objective) is not null
            || !OperationCandidates.CampaignLiftHasRoom(state, active)
            || !CampaignObjectiveFlow.KnownCitiesFor(view, ImmutableHashSet<Seats.SeatId>.Empty).Any(city => city.Cell == objective.Target))
        {
            return null;
        }

        var terrain = new LiftTerrain(view, state.Units);
        CampaignPlan? plan = CampaignObjectiveFlow.PlanFor(view);
        HashSet<UnitId> protectedIds = LiftRules.ProtectedUnitIds(state.Units, seat, terrain.EnemyUnitsWithin, [.. plan?.Defenders ?? [], .. withheld]);
        IReadOnlySet<UnitId> eligible = CampaignStrandedUnits.StrandedUnitIds(view.Map, state.Units, seat, objective, active, protectedIds);
        ImmutableArray<HexCell> landings = Landings(view, terrain, objective.Target);
        if (eligible.Count < OperationRules.MinGroundUnits || landings.IsEmpty)
        {
            return null;
        }

        SeaLiftForce? force = SeaOperationCandidates.BuildForce(new SeaLiftForceInput
        {
            View = view,
            Terrain = terrain,
            Active = active,
            ProtectedUnitIds = protectedIds,
            EligibleUnitIds = eligible,
            GroundShare = new SeaLiftGroundShare(true, PostureSettings.ForSeat(own).LiftGroundShare, false),
        });
        if (force is null || landings.Select(landing => terrain.ArrivalSailTurns(force.Port, landing)).OfType<int>().Order().Select(turns => (int?)turns).FirstOrDefault() is not { } sail)
        {
            return null;
        }

        int eta = force.MusterTurns + sail + 1;
        Dictionary<HexCell, int> nearTarget = CampaignLand.Steps(view.Map, [objective.Target], CampaignSeaConstants.LiftLandingMaxSteps);
        int friendlyNearby = state.Units.Count(unit => unit.Owner.Seat == seat && LiftRules.IsGround(unit.Type) && unit.Carrier is null && nearTarget.ContainsKey(unit.Cell));
        int required = CampaignSeaRules.LiftRequiredUnits(
            terrain.EnemyUnitsWithin(objective.Target, LiftRules.ObjectiveClearRadius),
            LiftRules.CountObjectiveReinforcers(state.Units, seat, objective.Target, CampaignSeaRules.LiftReinforcerTurns(eta)),
            friendlyNearby);
        if (force.Units.Length < required)
        {
            return null;
        }

        return new Operation
        {
            Id = OperationIds.Next(Mercenaries.ReferenceSeatText.Of(state.Seats, seat), active, state.TurnNumber),
            Method = OperationMethod.Sea,
            Purpose = OperationPurpose.Campaign,
            Objective = objective.Target,
            Muster = force.Port,
            Landing = null,
            Units = [.. force.Units.Select(unit => unit.Id)],
            Carriers = [.. force.Ships.Select(ship => ship.Id)],
            Phase = OperationPhase.Muster,
            Source = OperationSource.Engine,
            LaunchedTurn = state.TurnNumber,
            PhaseTurn = state.TurnNumber,
            MinGroundUnits = required,
        };
    }
}
