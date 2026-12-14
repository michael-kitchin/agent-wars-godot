using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>Applies a campaign target that a commander named in its reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignTargetOverride.ts</c>. A target is kept only when it is a known enemy city that the force can reach by land or, when allowed, by a campaign lift.</para>
/// <para>When to use: When a reply names a <c>campaignTarget</c>.</para>
/// <para>Expected outcome: The state with the new campaign, or the reason it was dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignTargetOverride
{
    /// <summary>Applies a target named by its briefing hex code.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>applyCampaignTargetOverride</c>.</para>
    /// <para>When to use: When a reply names a <c>campaignTarget</c>.</para>
    /// <para>Expected outcome: The result of <see cref="ApplyTarget"/>, or a drop for a code that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="code">The code the commander wrote.</param>
    public static ReplyChoiceResult Apply(GameMap map, MatchState state, SeatId seat, string code)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(code);
        return MapCodes.For(map).TryCell(code) is { } target
            ? ApplyTarget(map, state, seat, target, code, true)
            : Drop(state, $"{code} is not a hex code on this map.");
    }

    /// <summary>Applies a target given as a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>applyCampaignTargetH3</c>. The same target as stored is kept as it is, except that an engine target held by a pact partner becomes the commander's own. A target that the land cannot reach is stored with a sea approach when a lift route exists and <paramref name="allowSea"/> is true.</para>
    /// <para>When to use: By <see cref="Apply"/> and by rules that pick a target for a commander.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="label">How to name the target in a drop reason.</param>
    /// <param name="allowSea">Whether a campaign lift may carry the force.</param>
    public static ReplyChoiceResult ApplyTarget(GameMap map, MatchState state, SeatId seat, HexCell target, string label, bool allowSea)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Applying the campaign target {0} for {1}", label, seat);
        Campaign? stored = state.Seats.First(candidate => candidate.Id == seat).Memory.Campaign;
        CommanderView view = CommanderView.For(map, state, seat);
        CampaignStateInputs inputs = CampaignObjectiveFlow.InputsFrom(view);
        if (stored is not null && stored.Target == target)
        {
            return ReplyChoiceResult.Kept(stored.Source == CampaignSource.Engine && HeldByPartner(state, seat, inputs, target) ? WithCampaign(state, seat, stored with { Source = CampaignSource.Commander, NearestUnitReach = false }) : state);
        }

        CampaignSkip? skip = CampaignSeaRules.ActiveSkip(stored, state.TurnNumber);
        CampaignSkip? keptSkip = skip is { } active && active.Target != target ? active : null;
        if (!inputs.Cities.Any(city => city.Cell == target))
        {
            return Drop(state, $"{label} is not a known enemy city.");
        }

        Dictionary<HexCell, int> fromForce = CampaignLand.Steps(map, inputs.GroundUnits.Select(unit => unit.Cell), CampaignRules.ReachLimitSteps);
        if (!fromForce.TryGetValue(target, out int steps) || steps > CampaignRules.ReachLimitSteps)
        {
            if (!allowSea)
            {
                return Drop(state, $"no ground unit of yours can reach {label} by land.");
            }

            IReadOnlyDictionary<HexCell, CampaignSeaRoute> routes = CampaignSeaFlow.RoutesFor(new CampaignSeaFlowInput
            {
                Map = map,
                State = state,
                Seat = seat,
                Cities = inputs.Cities,
                LandStepsFromForce = fromForce,
                ForceLandStepsByCity = fromForce,
                MustTest = target,
            });
            return !routes.TryGetValue(target, out CampaignSeaRoute? route) || route.SeaSteps > CampaignSeaConstants.SeaReachLimitSteps
                ? Drop(state, $"no ground unit of yours can reach {label} by land or by a campaign lift.")
                : ReplyChoiceResult.Kept(WithCampaign(state, seat, new Campaign { Target = target, Staging = null, Phase = CampaignPhase.Assault, Source = CampaignSource.Commander, ChosenTurn = state.TurnNumber, Approach = CampaignApproach.Sea, Skipped = keptSkip }));
        }

        HexCell? staging = CampaignTargetSelection.ChooseStagingHex(inputs.OwnControlledLandHexes, CampaignLand.Steps(map, [target], CampaignRules.ReachLimitSteps), fromForce);
        return ReplyChoiceResult.Kept(WithCampaign(state, seat, new Campaign { Target = target, Staging = staging, Phase = staging is null ? CampaignPhase.Assault : CampaignPhase.Assemble, Source = CampaignSource.Commander, ChosenTurn = state.TurnNumber, Skipped = keptSkip }));
    }

    /// <summary>Tells whether the holder of a city has a pact with the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the pact check of the echo case.</para>
    /// <para>When to use: By <see cref="ApplyTarget"/>.</para>
    /// <para>Expected outcome: True when the holder is a pact partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander.</param>
    /// <param name="inputs">What the seat knows.</param>
    /// <param name="target">The city.</param>
    private static bool HeldByPartner(MatchState state, SeatId seat, CampaignStateInputs inputs, HexCell target) =>
        CampaignPactPartners.HeldByPartner(state, seat, inputs.Cities.FirstOrDefault(city => city.Cell == target)?.Owner);

    /// <summary>Stores a campaign for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the write.</para>
    /// <para>When to use: By <see cref="ApplyTarget"/>.</para>
    /// <para>Expected outcome: The state with the campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="campaign">The campaign.</param>
    private static MatchState WithCampaign(MatchState state, SeatId seat, Campaign campaign) =>
        state.WithSeat(seat, own => own with { Memory = own.Memory with { Campaign = campaign } });

    /// <summary>Makes a drop result.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the <c>campaignTarget dropped:</c> prefix.</para>
    /// <para>When to use: By <see cref="Apply"/> and <see cref="ApplyTarget"/>.</para>
    /// <para>Expected outcome: A result that is not applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="reason">The reason.</param>
    private static ReplyChoiceResult Drop(MatchState state, string reason) => ReplyChoiceResult.Dropped(state, $"campaignTarget dropped: {reason}");
}
