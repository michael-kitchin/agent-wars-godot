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
    /// <summary>The stored campaign, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stored campaign, or null.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Campaign? Stored { get; init; }

    /// <summary>The turn now.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the turn now.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }

    /// <summary>The enemy cities the commander knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the enemy cities the commander knows of.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignCity> Cities { get; init; }

    /// <summary>The land steps from the nearest ground unit to each hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the land steps from the nearest ground unit to each hex.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> LandStepsFromForce { get; init; }

    /// <summary>The land steps that a force of half the ground units needs to each city.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the land steps that a force of half the ground units needs to each city.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> ForceLandStepsByCity { get; init; }

    /// <summary>The land hexes the commander controls.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the land hexes the commander controls.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> OwnControlledLandHexes { get; init; }

    /// <summary>Measures the land steps from a target.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies measures the land steps from a target.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, IReadOnlyDictionary<HexCell, int>> LandStepsFromTarget { get; init; }

    /// <summary>Where the free ground units stand.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies where the free ground units stand.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> GroundUnitCells { get; init; }

    /// <summary>Measures hops.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies measures hops.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HopDistance HopDistance { get; init; }

    /// <summary>The assault minimum of the commander's posture.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the assault minimum of the commander's posture.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AssaultMinUnits { get; init; }

    /// <summary>The sea steps to each city a lift could reach.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sea steps to each city a lift could reach.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> SeaSteps { get; init; }

    /// <summary>Whether a campaign lift is under way for the stored target.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a campaign lift is under way for the stored target.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool LiftRunning { get; init; }

    /// <summary>The target to leave out.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the target to leave out.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CampaignSkip? Skip { get; init; }

    /// <summary>The home of the last enemy, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the home of the last enemy, or null.</para>
    /// <para>When to use: Set it when a <see cref="ObjectiveResolutionInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
