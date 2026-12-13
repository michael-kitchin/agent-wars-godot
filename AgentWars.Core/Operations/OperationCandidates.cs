using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Collects the operations a seat could launch.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationCandidates.ts</c>: the slots of each method, the rows of the Operation Options table and the search that fills it from the land, sea and air lists.</para>
/// <para>When to use: When the briefing is built, when a reply names a row and when the engine launches an operation.</para>
/// <para>Expected outcome: The same rows as the reference, in the same order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationCandidates
{
    /// <summary>Gives how many operations of a method a seat may run.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>operationSlotsForState</c>: one for each game size step, and the posture's factor for air.</para>
    /// <para>When to use: When room for a new operation is checked.</para>
    /// <para>Expected outcome: The slots.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="method">The method.</param>
    /// <param name="settings">The seat's posture settings.</param>
    public static int SlotsFor(MatchState state, OperationMethod method, PostureSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        int perSize = method == OperationMethod.Air ? OperationRules.MaxAirPerSize : OperationRules.MaxSeaPerSize;
        int factor = method == OperationMethod.Air ? settings?.AirOperationSlotFactor ?? 1 : 1;
        return perSize * UnitCaps.Multiplier(state.Settings.Size) * factor;
    }

    /// <summary>Arranges the rows of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>operationMenuRows</c>: up to two land rows, then the sea rows that fit beside the air rows the table keeps, then the air rows.</para>
    /// <para>When to use: When the table is built.</para>
    /// <para>Expected outcome: At most <see cref="OperationRules.MenuSize"/> rows, unless the air rows alone are more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="land">The land rows.</param>
    /// <param name="sea">The sea rows.</param>
    /// <param name="air">The air rows.</param>
    public static ImmutableArray<OperationCandidate> MenuRows(ImmutableArray<OperationCandidate> land, ImmutableArray<OperationCandidate> sea, ImmutableArray<OperationCandidate> air)
    {
        OperationCandidate[] keptLand = [.. land.Take(OperationRules.MenuLandRows)];
        int reserved = Math.Min(OperationRules.MenuAirRows, air.Length);
        return [.. keptLand, .. sea.Take(Math.Max(0, OperationRules.MenuSize - keptLand.Length - reserved)), .. air];
    }

    /// <summary>Tells whether a seat has room for another operation of a method.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>methodHasRoom</c>. Campaign lifts have their own slot and do not count.</para>
    /// <para>When to use: Before a list for the method is built.</para>
    /// <para>Expected outcome: True when fewer operations of the method run than the slots allow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="active">The operations that run now.</param>
    /// <param name="method">The method.</param>
    /// <param name="settings">The seat's posture settings.</param>
    public static bool MethodHasRoom(MatchState state, ImmutableArray<Operation> active, OperationMethod method, PostureSettings settings) =>
        active.Count(operation => operation.Method == method && operation.PurposeOrRaid != OperationPurpose.Campaign) < SlotsFor(state, method, settings);

    /// <summary>Gives how many campaign lifts a seat may run.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftSlotsForState</c>.</para>
    /// <para>When to use: When room for a campaign lift is checked.</para>
    /// <para>Expected outcome: One for each game size step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    public static int CampaignLiftSlots(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return OperationRules.CampaignLiftMaxPerSize * UnitCaps.Multiplier(state.Settings.Size);
    }

    /// <summary>Tells whether a seat has room for another campaign lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftHasRoom</c>.</para>
    /// <para>When to use: Before a campaign lift is built.</para>
    /// <para>Expected outcome: True when fewer campaign lifts run than the slots allow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="active">The operations that run now.</param>
    public static bool CampaignLiftHasRoom(MatchState state, ImmutableArray<Operation> active) =>
        active.Count(operation => operation.PurposeOrRaid == OperationPurpose.Campaign) < CampaignLiftSlots(state);

    /// <summary>Lists the operations a seat could launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>operationCandidatesForSeat</c>. Sea and air planning read every unit of the match, as the reference does, and land planning reads the units the seat sees. The rows come in the order of the seat's posture.</para>
    /// <para>When to use: When the table is built, a reply names a row or the engine looks for an operation to launch.</para>
    /// <para>Expected outcome: The table's rows, or the rows of the one method asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The view, the running operations and the limits of the search.</param>
    public static ImmutableArray<OperationCandidate> ForSeat(OperationCandidateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        CommanderView view = request.View;
        MatchState state = view.State;
        GameLog.Debug("Listing operation candidates for {0} on turn {1}", view.Seat, state.TurnNumber);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == view.Seat);
        PostureSettings settings = PostureSettings.ForSeat(own);
        bool onlyLand = request.Only?.Method == OperationChoiceMethod.Land;
        bool includeLand = request.IncludeLand && request.Only is null;
        bool seaOpen = MethodHasRoom(state, request.Active, OperationMethod.Sea, settings);
        bool airOpen = MethodHasRoom(state, request.Active, OperationMethod.Air, settings);
        bool searchSea = request.Only is null ? seaOpen : request.Only.Method == OperationChoiceMethod.Sea && seaOpen;
        bool searchAir = request.Only is null ? airOpen : request.Only.Method == OperationChoiceMethod.Air && airOpen;
        if (!searchSea && !searchAir && !includeLand && !onlyLand)
        {
            return [];
        }

        ImmutableArray<MatchUnit> units = searchSea || searchAir ? state.Units : view.Units;
        if (!searchSea && !includeLand && !onlyLand && !units.Any(unit => unit.Owner.Seat == view.Seat && unit.Type == UnitType.Air))
        {
            return [];
        }

        var terrain = new LiftTerrain(view, units);
        LiftTerrain landTerrain = includeLand || onlyLand ? new LiftTerrain(view, view.Units) : terrain;
        CampaignPlan? plan = CampaignObjectiveFlow.PlanFor(view.Map, state, view.Seat);
        HashSet<UnitId> protectedIds = LiftRules.ProtectedUnitIds(units, view.Seat, terrain.EnemyUnitsWithin, [.. plan?.Defenders ?? [], .. request.WithheldIds]);
        HexCell? named = request.Only?.Objective;
        ImmutableArray<OperationCandidate> land = includeLand || onlyLand
            ? LandOperationCandidates.List(view, landTerrain, onlyLand ? named : null)
            : [];
        if (onlyLand)
        {
            return land;
        }

        ImmutableArray<OperationCandidate> sea = searchSea
            ? SeaOperationCandidates.List(new SeaCandidateInput
            {
                View = view,
                Terrain = terrain,
                Active = request.Active,
                ProtectedUnitIds = protectedIds,
                HasCampaignPlan = plan is not null,
                OnlyObjective = request.Only?.Method == OperationChoiceMethod.Sea ? named : null,
                Settings = settings,
                ReserveForCampaignLift = CampaignStrandedUnits.ReserveApplies(view, units, request.Active, protectedIds),
            })
            : [];
        ImmutableArray<OperationCandidate> air = searchAir
            ? AirOperationCandidates.List(new AirCandidateInput(view, terrain, request.Active, protectedIds, request.Only?.Method == OperationChoiceMethod.Air ? named : null))
            : [];
        if (request.Only is not null)
        {
            return request.Only.Method == OperationChoiceMethod.Air ? air : sea;
        }

        ImmutableArray<OperationCandidate> rows = MenuRows(includeLand ? land : [], sea, air);
        return [.. settings.MenuMethodOrder.SelectMany(method => rows.Where(row => row.Method == method))];
    }
}
