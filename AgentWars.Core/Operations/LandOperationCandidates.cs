using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Operations;

/// <summary>Builds the land operations a seat could launch.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>landOperationCandidates.ts</c>: enemy cities that the ground force can walk to, other than the city of its campaign, as rows of Operation Options.</para>
/// <para>When to use: When the Operation Options table is built for a seat that leads its own ground units, and when a reply names a land city.</para>
/// <para>Expected outcome: At most <see cref="OperationRules.MenuLandRows"/> rows, or every city when one is named.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LandOperationCandidates
{
    /// <summary>Lists the land operations a seat could launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listLandOperationCandidates</c>. A city counts when the force reaches it within <see cref="CampaignTargetSelection.MaxLandSteps"/> steps, measured as the whole force when it reaches some city or the stored campaign goes by sea, and as the nearest unit otherwise.</para>
    /// <para>When to use: Once for each table.</para>
    /// <para>Expected outcome: The rows, best score first. A seat with no ground unit gets none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="terrain">The lift terrain of the units the seat sees.</param>
    /// <param name="onlyObjective">The only city to list, or null for the table.</param>
    public static ImmutableArray<OperationCandidate> List(CommanderView view, LiftTerrain terrain, HexCell? onlyObjective)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(terrain);
        GameLog.Debug("Listing land operation candidates for {0}", view.Seat);
        CampaignStateInputs inputs = CampaignObjectiveFlow.InputsFrom(view);
        if (inputs.GroundUnits.IsEmpty)
        {
            return [];
        }

        GameMap map = view.Map;
        Dictionary<HexCell, int> steps = CampaignLand.Steps(map, inputs.GroundUnits.Select(unit => unit.Cell), CampaignRules.ReachLimitSteps);
        IReadOnlyDictionary<HexCell, int> forceSteps = CampaignObjectiveFlow.ForceLandStepsByCity(map, inputs, steps);
        Campaign? stored = view.State.Seats.First(candidate => candidate.Id == view.Seat).Memory.Campaign;
        bool forceReachesSomeCity = inputs.Cities.Any(city => forceSteps.TryGetValue(city.Cell, out int reached) && reached <= CampaignTargetSelection.MaxLandSteps);
        IReadOnlyDictionary<HexCell, int> reach = forceReachesSomeCity || stored?.ApproachOrLand == CampaignApproach.Sea ? forceSteps : steps;
        CampaignCity[] cities =
        [
            .. inputs.Cities
                .Where(city => (onlyObjective is null ? city.Cell != stored?.Target : city.Cell == onlyObjective)
                    && reach.TryGetValue(city.Cell, out int distance) && distance <= CampaignTargetSelection.MaxLandSteps)
                .OrderBy(city => city, Comparer<CampaignCity>.Create((left, right) => Compare(reach, left, right))),
        ];
        IEnumerable<CampaignCity> kept = onlyObjective is null ? cities.Take(OperationRules.MenuLandRows) : cities;
        return
        [
            .. kept.Select(city =>
            {
                int eta = reach.GetValueOrDefault(city.Cell);
                HexCell? staging = CampaignTargetSelection.ChooseStagingHex(inputs.OwnControlledLandHexes, CampaignLand.Steps(map, [city.Cell], CampaignRules.ReachLimitSteps), steps);
                int defenders = terrain.EnemyUnitsWithin(city.Cell, LiftRules.ObjectiveClearRadius);
                return new OperationCandidate
                {
                    Method = OperationChoiceMethod.Land,
                    Objective = city.Cell,
                    Muster = staging ?? city.Cell,
                    Landing = city.Cell,
                    Units = [.. inputs.GroundUnits.Select(unit => unit.Id)],
                    Carriers = [],
                    EtaTurns = eta,
                    UrbanCells = city.UrbanCells,
                    InEnemyHome = city.InEnemyHome,
                    KnownFortifiedCount = city.KnownFortifiedCount,
                    Defenders = defenders,
                    Reinforcers = LiftRules.CountObjectiveReinforcers(terrain.Units, view.Seat, city.Cell, eta),
                    Clear = defenders == 0,
                };
            }),
        ];
    }

    /// <summary>Orders two cities by score, then by steps, then by hex.</summary>
    /// <remarks>
    /// <para>Purpose: The comparator of the reference's sort.</para>
    /// <para>When to use: By <see cref="List"/>.</para>
    /// <para>Expected outcome: A negative number when the left city comes first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reach">The steps of the force to each city.</param>
    /// <param name="left">The first city.</param>
    /// <param name="right">The second city.</param>
    private static int Compare(IReadOnlyDictionary<HexCell, int> reach, CampaignCity left, CampaignCity right)
    {
        int leftSteps = reach.GetValueOrDefault(left.Cell);
        int rightSteps = reach.GetValueOrDefault(right.Cell);
        if (CampaignTargetSelection.ScoreBeats(left, leftSteps, right, rightSteps))
        {
            return -1;
        }

        if (CampaignTargetSelection.ScoreBeats(right, rightSteps, left, leftSteps))
        {
            return 1;
        }

        return leftSteps != rightSteps ? leftSteps - rightSteps : Comparer<HexCell>.Default.Compare(left.Cell, right.Cell);
    }
}
