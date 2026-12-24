using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Campaigns;

/// <summary>The facts that decide the campaign objective for one consultation.</summary>
/// <remarks>
/// <para>Purpose: Keeps the resolver to one argument.</para>
/// <para>When to use: Built once for each consultation of a seat with ground units.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ObjectiveResolutionInput
{
    /// <summary>The campaign that the seat's memory holds from earlier turns.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the resolver keep the current objective while its target stays a reachable known city.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>, which keeps or replaces it.</para>
    /// <para>Expected outcome: The stored campaign; null when the seat has none, and a new objective is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Campaign? Stored { get; init; }

    /// <summary>The number of the turn being planned.</summary>
    /// <remarks>
    /// <para>Purpose: Dates a newly chosen objective and decides whether a stored sea target has expired.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>.</para>
    /// <para>Expected outcome: The match's current turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }

    /// <summary>The enemy cities that the seat knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Are the candidate targets; a stored target that is no longer among them is replaced.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>, which leaves out the skipped city and the cities a pact partner holds.</para>
    /// <para>Expected outcome: The cities in map order; empty leaves no target to choose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignCity> Cities { get; init; }

    /// <summary>The land steps from the nearest free ground unit to each hex.</summary>
    /// <remarks>
    /// <para>Purpose: Measures a target chosen by the commander, or one measured from the nearest unit, and the staging hexes.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/> and by the staging choice.</para>
    /// <para>Expected outcome: Steps by hex, up to the reach limit of 30; a hex missing from it is out of land reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> LandStepsFromForce { get; init; }

    /// <summary>The land steps that a force of half the ground units needs to each city.</summary>
    /// <remarks>
    /// <para>Purpose: Is the reach that the engine chooses a target by first.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>.</para>
    /// <para>Expected outcome: Steps by city; a city missing from it is out of reach for that force, and the choice falls back to the nearest unit's steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> ForceLandStepsByCity { get; init; }

    /// <summary>The land hexes that the seat controls.</summary>
    /// <remarks>
    /// <para>Purpose: Are the candidates for the staging hex where units mass before an assault.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/> when it picks or keeps a staging hex.</para>
    /// <para>Expected outcome: Hexes that a land unit can stand on; a stored staging hex no longer among them is picked again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> OwnControlledLandHexes { get; init; }

    /// <summary>The function that measures the land steps from a target city to each hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the staging choice find a held hex close to the target only for the target that is chosen.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/> when it picks a staging hex.</para>
    /// <para>Expected outcome: Steps by hex from the given target, up to the reach limit of 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, IReadOnlyDictionary<HexCell, int>> LandStepsFromTarget { get; init; }

    /// <summary>The hexes where the seat's free ground units stand.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the units massed at the staging hex, which moves the campaign to its assault.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>.</para>
    /// <para>Expected outcome: One hex for each free infantry or armor unit; empty makes the resolver return no objective.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> GroundUnitCells { get; init; }

    /// <summary>The function that measures the hops between two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the massed units and ranks targets by their distance from the last enemy's home.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/> and by the rules it calls.</para>
    /// <para>Expected outcome: <see cref="HexRange.Distance"/> in play: the grid distance, or null when it cannot be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HopDistance HopDistance { get; init; }

    /// <summary>The fewest massed units that the seat's posture asks for before an assault.</summary>
    /// <remarks>
    /// <para>Purpose: Sets, with the number of ground units, the threshold that moves the campaign from assembly to assault.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>; set from <see cref="CampaignObjectiveFlow.AssaultMinUnitsOf"/>.</para>
    /// <para>Expected outcome: A number of units: 6 for overland or no posture, 3 for blitz.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AssaultMinUnits { get; init; }

    /// <summary>The sea steps to each city that a lift could reach.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a target that only a sea lift reaches, and picks the sea approach.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>; built from the sea routes of <see cref="CampaignSeaFlow"/>.</para>
    /// <para>Expected outcome: Steps by city, up to the sea reach limit of 30; a city missing from it cannot be reached by sea.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> SeaSteps { get; init; }

    /// <summary>Whether a campaign sea lift to the stored target is under way.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a sea target that the land force cannot reach while its lift runs, and holds off its expiry.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>.</para>
    /// <para>Expected outcome: True when an operation of the campaign purpose aims at the stored target; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool LiftRunning { get; init; }

    /// <summary>The target to leave out of this turn's choice.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the engine from choosing again a sea target that expired.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>, which also stores it in the new objective; set from <see cref="CampaignSeaRules.SkipFor"/>.</para>
    /// <para>Expected outcome: The skipped city and its turn; null when no target is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CampaignSkip? Skip { get; init; }

    /// <summary>The home hexes of the last enemy left.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the choice toward the city nearest that home when one enemy remains.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.ResolveForSeat"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/>; set from <see cref="CampaignLastEnemyTarget.HomeHexes"/>.</para>
    /// <para>Expected outcome: The hexes; null when more than one enemy is left, the match is scored by city hexes at the turn limit, or the home is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexCell>? LastEnemyHome { get; init; }
}

/// <summary>Decides the campaign objective of a commander for one consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignObjectiveResolution.ts</c>. A stored objective is kept while its target is still a known city the force can reach, and its phase and staging hex follow the units. Otherwise the engine chooses a new one.</para>
/// <para>When to use: Once for each consultation of a seat with ground units and orders enabled.</para>
/// <para>Expected outcome: The objective, or null when there are no ground units or no city in reach.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignObjectiveResolution
{
    /// <summary>Gives the steps that the expiry check measures a stored target by.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>storedTargetForceSteps</c>. A target the commander chose, or one measured from the nearest unit, is measured from the nearest unit. Any other is measured for a force of half the ground units.</para>
    /// <para>When to use: When the skip and the expiry of a stored target are decided.</para>
    /// <para>Expected outcome: The steps, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored campaign, or null.</param>
    /// <param name="landStepsFromForce">The land steps from the nearest ground unit.</param>
    /// <param name="forceLandStepsByCity">The land steps for a force of half the ground units.</param>
    public static int? StoredTargetForceSteps(Campaign? stored, IReadOnlyDictionary<HexCell, int> landStepsFromForce, IReadOnlyDictionary<HexCell, int> forceLandStepsByCity)
    {
        ArgumentNullException.ThrowIfNull(landStepsFromForce);
        ArgumentNullException.ThrowIfNull(forceLandStepsByCity);
        if (stored is null)
        {
            return null;
        }

        return (MeasuredFromNearestUnit(stored) ? landStepsFromForce : forceLandStepsByCity).TryGetValue(stored.Target, out int steps) ? steps : null;
    }

    /// <summary>Resolves the objective.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveCampaignObjective</c>.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The new objective, with the stored choice turn and source kept when the stored target stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static Campaign? Resolve(ObjectiveResolutionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.GroundUnitCells.Count == 0)
        {
            return null;
        }

        GameLog.Debug("Resolving the campaign objective on turn {0}", input.TurnNumber);
        HashSet<HexCell> candidates = [.. input.Cities.Select(city => city.Cell)];
        ImmutableArray<CampaignCity> choices = [.. input.Cities.Where(city => city.Cell != input.Skip?.Target && !city.HeldByPactPartner)];
        HexCell? Pick(IReadOnlyDictionary<HexCell, int> reach) => CampaignLastEnemyTarget.Choose(choices, reach, input.SeaSteps, input.LastEnemyHome, input.HopDistance);
        HexCell? forceChoice = Pick(input.ForceLandStepsByCity);
        IReadOnlyDictionary<HexCell, int> engineReach = forceChoice is null ? input.LandStepsFromForce : input.ForceLandStepsByCity;
        Campaign? stored = input.Stored;
        int? storedSteps = stored is null ? null : Lookup(MeasuredFromNearestUnit(stored) ? input.LandStepsFromForce : engineReach, stored.Target);
        int? storedSeaSteps = stored is null ? null : Lookup(input.SeaSteps, stored.Target);
        bool landReachable = storedSteps is { } landSteps && landSteps <= CampaignRules.ReachLimitSteps;
        bool seaReachable = storedSeaSteps is { } seaSteps && seaSteps <= CampaignSeaConstants.SeaReachLimitSteps;
        int? expirySteps = StoredTargetForceSteps(stored, input.LandStepsFromForce, input.ForceLandStepsByCity);
        bool expiryLandReachable = expirySteps is { } expiry && expiry <= CampaignRules.ReachLimitSteps;
        bool liftHoldsSeaTarget = stored is { Approach: CampaignApproach.Sea } && !landReachable && input.LiftRunning;
        bool replace = stored is null
            || !candidates.Contains(stored.Target)
            || (stored.Source == CampaignSource.Engine && input.Cities.Any(city => city.Cell == stored.Target && city.HeldByPactPartner))
            || !(landReachable || seaReachable || liftHoldsSeaTarget)
            || CampaignSeaRules.TargetExpired(stored, input.TurnNumber, expiryLandReachable, input.LiftRunning);
        if (replace)
        {
            HexCell? target = forceChoice ?? Pick(engineReach);
            return target is { } chosen ? Chosen(input, chosen, engineReach, forceChoice is null) : null;
        }

        return Kept(input, stored!, storedSteps, storedSeaSteps, liftHoldsSeaTarget);
    }

    /// <summary>Builds the objective for a newly chosen target.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the staging hex and the approach.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: An engine campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    /// <param name="target">The chosen city.</param>
    /// <param name="engineReach">The steps the choice was measured by.</param>
    /// <param name="nearestUnitReach">Whether the steps were measured from the nearest unit.</param>
    private static Campaign Chosen(ObjectiveResolutionInput input, HexCell target, IReadOnlyDictionary<HexCell, int> engineReach, bool nearestUnitReach)
    {
        HexCell? staging = CampaignTargetSelection.ChooseStagingHex(input.OwnControlledLandHexes, input.LandStepsFromTarget(target), input.LandStepsFromForce);
        return WithSea(
            new Campaign
            {
                Target = target,
                Staging = staging,
                Phase = staging is null ? CampaignPhase.Assault : CampaignPhase.Assemble,
                Source = CampaignSource.Engine,
                ChosenTurn = input.TurnNumber,
                NearestUnitReach = nearestUnitReach,
            },
            CampaignSeaRules.ApproachFor(Lookup(engineReach, target), Lookup(input.SeaSteps, target)),
            input.Skip);
    }

    /// <summary>Builds the objective for a stored target that stays.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the choice turn and source, re-picks a lost staging hex and moves the phase.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The stored campaign, advanced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    /// <param name="stored">The stored campaign.</param>
    /// <param name="storedSteps">The land steps to its target.</param>
    /// <param name="storedSeaSteps">The sea steps to its target.</param>
    /// <param name="liftHoldsSeaTarget">Whether a lift keeps a sea approach.</param>
    private static Campaign Kept(ObjectiveResolutionInput input, Campaign stored, int? storedSteps, int? storedSeaSteps, bool liftHoldsSeaTarget)
    {
        bool stagingStillHeld = stored.Staging is { } held && input.OwnControlledLandHexes.Contains(held);
        HexCell? staging = stored.Staging is null || stagingStillHeld
            ? stored.Staging
            : CampaignTargetSelection.ChooseStagingHex(input.OwnControlledLandHexes, input.LandStepsFromTarget(stored.Target), input.LandStepsFromForce);
        Campaign withStaging = stored with { Staging = staging };
        CampaignPhase phase = CampaignRules.NextPhase(
            stored.Phase,
            staging,
            CampaignRules.CountMassed(input.GroundUnitCells, CampaignRules.MassCenters(withStaging), input.HopDistance),
            CampaignRules.AssaultThreshold(input.GroundUnitCells.Count, input.AssaultMinUnits));
        return WithSea(
            new Campaign
            {
                Target = stored.Target,
                Staging = staging,
                Phase = phase,
                Source = stored.Source,
                ChosenTurn = stored.ChosenTurn,
                LiftLaunchedTurn = stored.LiftLaunchedTurn,
                LiftCancelledTurn = stored.LiftCancelledTurn,
                NearestUnitReach = stored.NearestUnitReach,
            },
            liftHoldsSeaTarget ? CampaignApproach.Sea : CampaignSeaRules.ApproachFor(storedSteps, storedSeaSteps),
            input.Skip);
    }

    /// <summary>Adds the sea approach and the skip to a campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>seaFields</c>: the approach is stored only when it is sea.</para>
    /// <para>When to use: By <see cref="Chosen"/> and <see cref="Kept"/>.</para>
    /// <para>Expected outcome: The campaign with its approach and skip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="campaign">The campaign.</param>
    /// <param name="approach">The approach.</param>
    /// <param name="skip">The skip.</param>
    private static Campaign WithSea(Campaign campaign, CampaignApproach approach, CampaignSkip? skip) =>
        campaign with { Approach = approach == CampaignApproach.Sea ? approach : null, Skipped = skip };

    /// <summary>Looks up the steps of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A null instead of an exception for a hex that is not measured.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The steps, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The step map.</param>
    /// <param name="cell">The hex.</param>
    private static int? Lookup(IReadOnlyDictionary<HexCell, int> steps, HexCell cell) => steps.TryGetValue(cell, out int found) ? found : null;

    /// <summary>Tells whether a stored target was measured from the nearest unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>measuredFromNearestUnit</c>.</para>
    /// <para>When to use: When a stored target is checked.</para>
    /// <para>Expected outcome: True for a commander target or one flagged so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The stored campaign.</param>
    private static bool MeasuredFromNearestUnit(Campaign stored) => stored.Source == CampaignSource.Commander || stored.NearestUnitReach;
}
