using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Operations;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Campaigns;

/// <summary>Finds the cities a campaign lift could reach.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignSeaRoutesForState</c>. It lists the ports the seat holds, builds the lift force that could sail from them and asks <see cref="CampaignSeaRules.ChooseRoutes"/> for a route to each city.</para>
/// <para>When to use: When a campaign objective is resolved or overridden.</para>
/// <para>Expected outcome: A route for each city a lift could take, empty when the seat has no ship or no force.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignSeaFlow
{
    /// <summary>Gives the sea route to each city a lift could reach.</summary>
    /// <remarks>
    /// <para>Purpose: The one place the land rules ask for sea routes. The lift planning reads every unit of the match and not only the ones the seat sees, as the reference does. This is a reference bug that is kept until the end of the port.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The routes by city.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The map, the match, the seat and the land measures.</param>
    public static IReadOnlyDictionary<HexCell, CampaignSeaRoute> RoutesFor(CampaignSeaFlowInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        MatchState state = input.State;
        GameLog.Debug("Finding campaign sea routes for {0} on turn {1} over {2} cities", input.Seat, state.TurnNumber, input.Cities.Length);
        if (!state.Units.Any(unit => unit.Owner.Seat == input.Seat && unit.Type == UnitType.Naval))
        {
            return ImmutableDictionary<HexCell, CampaignSeaRoute>.Empty;
        }

        CommanderView view = CommanderView.For(input.Map, state, input.Seat);
        var terrain = new LiftTerrain(view, state.Units);
        ImmutableArray<CampaignSeaPort> ports = [.. state.Control
            .Where(pair => pair.Value.Seat == input.Seat && input.Map.Hexes.ContainsKey(pair.Key) && view.KnownInfrastructure(pair.Key).Seaports > 0
                && terrain.EmbarkLegal(pair.Key) && terrain.ShipCanEnter(pair.Key)
                && input.LandStepsFromForce.TryGetValue(pair.Key, out int steps) && steps <= OperationRules.MusterMaxLandSteps)
            .Select(pair => new CampaignSeaPort(pair.Key, input.LandStepsFromForce[pair.Key]))
            .OrderBy(port => port.LandSteps)
            .ThenBy(port => port.Cell)
            .Take(CampaignSeaConstants.SeaPortLimit)];
        MatchSeat own = state.Seats.First(candidate => candidate.Id == input.Seat);
        SeaLiftForce? force = SeaOperationCandidates.BuildForce(new SeaLiftForceInput
        {
            View = view,
            Terrain = terrain,
            Active = own.Memory.Operations,
            ProtectedUnitIds = LiftRules.ProtectedUnitIds(state.Units, input.Seat, terrain.EnemyUnitsWithin, []),
            GroundShare = new SeaLiftGroundShare(true, PostureSettings.For(own.Memory.Posture?.Posture ?? Postures.Default).LiftGroundShare, false),
        });
        return CampaignSeaRules.ChooseRoutes(new CampaignSeaRouteInput
        {
            Cities = input.Cities,
            ForceLandStepsByCity = input.ForceLandStepsByCity,
            Ports = ports,
            SailTurns = terrain.ArrivalSailTurns,
            LandingHexes = terrain.LandingHexes,
            HopDistance = HexRange.Distance,
            DefendersNear = city => terrain.EnemyUnitsWithin(city, LiftRules.ObjectiveClearRadius),
            ReinforcersFor = (city, eta) => LiftRules.CountObjectiveReinforcers(state.Units, input.Seat, city, eta),
            LiftCapacity = force?.Units.Length ?? 0,
            MustTest = input.MustTest,
            Skip = input.Skip,
        });
    }
}
