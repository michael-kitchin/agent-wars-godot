using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Campaigns;

/// <summary>What a seat knows that the campaign rules read.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>CampaignStateInputs</c>: the seat's free ground units, its home, the enemies it sees, the cities it knows and the land hexes it holds.</para>
/// <para>When to use: Built once for each consultation by <see cref="CampaignObjectiveFlow.InputsFrom"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CampaignStateInputs
{
    /// <summary>The seat of the commander whose campaign is resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat that the other facts were gathered for.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view; no campaign rule reads it from the record at present.</para>
    /// <para>Expected outcome: The seat of the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId Seat { get; init; }

    /// <summary>The seat's infantry and armor that are not carried and not in an operation, in the order of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Are the units that a campaign or a land operation can use, and the hexes its land reach is measured from.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view; read by <see cref="CampaignObjectiveFlow"/>, <see cref="CampaignTargetOverride"/> and <see cref="Operations.LandOperationCandidates"/>.</para>
    /// <para>Expected outcome: One entry for each free ground unit; empty when the seat has none, which leaves it with no campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignUnit> GroundUnits { get; init; }

    /// <summary>The hexes of the seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the plan which units stand at home and may be kept there as defenders.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view; read by <see cref="CampaignObjectiveFlow.PlanFor(CommanderView)"/>.</para>
    /// <para>Expected outcome: The home's hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<HexCell> OwnHomeHexes { get; init; }

    /// <summary>The hexes where the seat sees a unit of an active enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a unit in contact with an enemy out of the campaign plan.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view; read by <see cref="CampaignObjectiveFlow.PlanFor(CommanderView)"/>.</para>
    /// <para>Expected outcome: One hex for each enemy unit in the view, repeats allowed; empty when the seat sees none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> EnemyUnitCells { get; init; }

    /// <summary>The hexes where the seat sees an infantry or armor unit of an active enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the threats to the units at home, which decides the home defenders.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view; read by <see cref="CampaignObjectiveFlow.PlanFor(CommanderView)"/>.</para>
    /// <para>Expected outcome: One hex for each enemy ground unit in the view; empty when the seat sees none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> EnemyGroundCells { get; init; }

    /// <summary>The enemy cities that the seat knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Are the candidate targets of the campaign, of a target the commander names and of the land operations.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view through <see cref="CampaignObjectiveFlow.KnownCitiesFor"/>; read by <see cref="CampaignObjectiveFlow"/>, <see cref="CampaignTargetOverride"/> and <see cref="Operations.LandOperationCandidates"/>.</para>
    /// <para>Expected outcome: The cities in map order, with the pact partners marked; empty when the seat knows no enemy city.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignCity> Cities { get; init; }

    /// <summary>The land hexes that the seat controls.</summary>
    /// <remarks>
    /// <para>Purpose: Are the candidates for the staging hex where units mass before an assault.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow.InputsFrom"/> from the seat's view; read by <see cref="CampaignObjectiveFlow"/>, <see cref="CampaignTargetOverride"/> and <see cref="Operations.LandOperationCandidates"/> when they pick a staging hex.</para>
    /// <para>Expected outcome: Controlled hexes on a continent or a large island; empty when the seat holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> OwnControlledLandHexes { get; init; }
}

/// <summary>Resolves a seat's campaign for a consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignObjectiveFlow.ts</c>: gathers what the seat knows, resolves the objective, stores it and builds the plan.</para>
/// <para>When to use: Before the briefing of a consultation with orders enabled.</para>
/// <para>Expected outcome: A state whose seat holds the resolved campaign, and the plan for it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignObjectiveFlow
{
    /// <summary>Gathers what the seat knows for the campaign rules.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignInputsFromState</c>. Units and cities come from the seat's view, so a seat under fog sees only what it has seen.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The inputs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static CampaignStateInputs InputsFrom(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        SeatId seat = view.Seat;
        MatchState state = view.State;
        IReadOnlySet<SeatId> enemies = CampaignPactPartners.ActiveOthers(state, seat);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        HashSet<UnitId> inOperation = [.. own.Memory.Operations.SelectMany(operation => operation.Units)];
        ImmutableArray<CampaignUnit> ground = [.. view.Units.Where(unit => unit.Owner.Seat == seat && IsLand(unit.Type) && unit.Carrier is null && !inOperation.Contains(unit.Id)).Select(unit => new CampaignUnit(unit.Id, unit.Cell))];
        MatchUnit[] seen = [.. view.Units.Where(unit => unit.Owner.Seat is { } holder && enemies.Contains(holder))];
        ImmutableArray<CampaignCity> cities = KnownCitiesFor(view, CampaignPactPartners.PartnersOf(state, seat));
        HexCell[] held = [.. state.Control.Where(pair => pair.Value.Seat == seat && CanOccupy(view.Map, pair.Key)).Select(pair => pair.Key)];
        return new CampaignStateInputs { Seat = seat, GroundUnits = ground, OwnHomeHexes = own.Home.Hexes.ToHashSet(), EnemyUnitCells = [.. seen.Select(unit => unit.Cell)], EnemyGroundCells = [.. seen.Where(unit => IsLand(unit.Type)).Select(unit => unit.Cell)], Cities = cities, OwnControlledLandHexes = held };
    }

    /// <summary>Lists the enemy cities a seat knows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>knownCampaignCities</c> for the seat's view: the cities of active enemies, held by the controller the seat knows or else the home side. The campaign passes the seat's pact partners, and the sea candidates pass none.</para>
    /// <para>When to use: When a campaign or a sea operation picks its target.</para>
    /// <para>Expected outcome: The cities in map order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="partners">The seats that count as pact partners.</param>
    public static ImmutableArray<CampaignCity> KnownCitiesFor(CommanderView view, IReadOnlySet<SeatId> partners)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(partners);
        MatchState state = view.State;
        IReadOnlySet<SeatId> enemies = CampaignPactPartners.ActiveOthers(state, view.Seat);
        Dictionary<HexCell, SeatId> homeSeats = [];
        HashSet<HexCell> shared = [];
        foreach (MatchSeat enemy in state.Seats.Where(candidate => enemies.Contains(candidate.Id)))
        {
            foreach (HexCell cell in enemy.Home.Hexes)
            {
                if (!homeSeats.TryAdd(cell, enemy.Id))
                {
                    shared.Add(cell);
                }

                homeSeats[cell] = enemy.Id;
            }
        }

        foreach (HexCell cell in shared)
        {
            homeSeats.Remove(cell);
        }

        List<CityRow> rows = [];
        Dictionary<HexCell, SeatId> controllers = [];
        foreach (HexCell cell in view.Map.Hexes.Keys)
        {
            int urban = view.KnownInfrastructure(cell).UrbanCells;
            if (urban <= 0)
            {
                continue;
            }

            rows.Add(new CityRow(cell, urban, FortificationCombat.FortifiedCount(state, cell)));
            if (state.Control.TryGetValue(cell, out Owner owner) && owner.Seat is { } controller)
            {
                controllers[cell] = controller;
            }
        }

        return CampaignTargetSelection.KnownCities(new KnownCitiesInput(enemies, rows, controllers, view.Perspective.Explored, homeSeats, partners));
    }

    /// <summary>Counts the force's land steps to each city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignForceLandStepsByCity</c>: cities within the reach limit of the nearest unit are measured for a force of half the ground units.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The steps for each city the force reaches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="inputs">What the seat knows.</param>
    /// <param name="landStepsFromForce">The steps from the nearest ground unit.</param>
    public static IReadOnlyDictionary<HexCell, int> ForceLandStepsByCity(GameMap map, CampaignStateInputs inputs, IReadOnlyDictionary<HexCell, int> landStepsFromForce)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(landStepsFromForce);
        HexCell[] measured = [.. inputs.Cities.Select(city => city.Cell).Where(cell => landStepsFromForce.TryGetValue(cell, out int steps) && steps <= CampaignRules.ReachLimitSteps)];
        return CampaignTargetSelection.ForceLandStepsByCity(
            measured,
            [.. inputs.GroundUnits.Select(unit => unit.Cell)],
            city => CampaignLand.Steps(map, [city], CampaignRules.ReachLimitSteps),
            CampaignTargetSelection.LandForce(inputs.GroundUnits.Length));
    }

    /// <summary>Resolves the seat's campaign and stores it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveCampaignObjectiveForSeat</c>. The posture sets how many units must mass. A seat with no ground units loses its campaign.</para>
    /// <para>When to use: Once for each consultation with orders enabled, after the standing orders and memory are refreshed.</para>
    /// <para>Expected outcome: The state with the resolved campaign in the seat's memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    public static MatchState ResolveForSeat(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Resolving the campaign of {0} on turn {1}", seat, state.TurnNumber);
        CommanderView view = CommanderView.For(map, state, seat);
        CampaignStateInputs inputs = InputsFrom(view);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        Campaign? stored = own.Memory.Campaign;
        HexCell[] groundCells = [.. inputs.GroundUnits.Select(unit => unit.Cell)];
        Dictionary<HexCell, int> fromForce = CampaignLand.Steps(map, groundCells, CampaignRules.ReachLimitSteps);
        bool liftRunning = own.Memory.Operations.Any(operation => operation.PurposeOrRaid == OperationPurpose.Campaign && operation.Objective == stored?.Target);
        IReadOnlyDictionary<HexCell, int> forceByCity = ForceLandStepsByCity(map, inputs, fromForce);
        int? storedSteps = CampaignObjectiveResolution.StoredTargetForceSteps(stored, fromForce, forceByCity);
        CampaignSkip? skip = CampaignSeaRules.SkipFor(stored, state.TurnNumber, storedSteps is { } steps && steps <= CampaignRules.ReachLimitSteps, liftRunning);
        IReadOnlyDictionary<HexCell, int> seaSteps = CampaignSeaFlow.RoutesFor(new CampaignSeaFlowInput
        {
            Map = map,
            State = state,
            Seat = seat,
            Cities = inputs.Cities,
            LandStepsFromForce = fromForce,
            ForceLandStepsByCity = forceByCity,
            MustTest = stored?.Target,
            Skip = skip?.Target,
        }).ToDictionary(route => route.Key, route => route.Value.SeaSteps);
        Campaign? next = CampaignObjectiveResolution.Resolve(new ObjectiveResolutionInput
        {
            Stored = stored,
            TurnNumber = state.TurnNumber,
            Cities = inputs.Cities,
            LandStepsFromForce = fromForce,
            ForceLandStepsByCity = forceByCity,
            OwnControlledLandHexes = inputs.OwnControlledLandHexes,
            LandStepsFromTarget = target => CampaignLand.Steps(map, [target], CampaignRules.ReachLimitSteps),
            GroundUnitCells = groundCells,
            HopDistance = HexRange.Distance,
            AssaultMinUnits = AssaultMinUnitsOf(own),
            SeaSteps = seaSteps,
            LiftRunning = liftRunning,
            Skip = skip,
            LastEnemyHome = CampaignLastEnemyTarget.HomeHexes(state, seat),
        });
        return state.WithSeat(seat, seatState => seatState with { Memory = seatState.Memory with { Campaign = next } });
    }

    /// <summary>Builds the plan for the stored campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignPlanForState</c>. The plan is for a seat that a commander leads, so a seat the host plays for a person never has one.</para>
    /// <para>When to use: Right after <see cref="ResolveForSeat"/> in the same consultation, and wherever operations read the plan.</para>
    /// <para>Expected outcome: The plan, or null when the seat has no campaign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    public static CampaignPlan? PlanFor(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return PlanFor(CommanderView.For(map, state, seat));
    }

    /// <summary>Builds the plan for the stored campaign from a view.</summary>
    /// <remarks>
    /// <para>Purpose: The same plan as the overload that makes its own view, from the units of the view given. The turn flow passes a view with every unit in it, as the reference does.</para>
    /// <para>When to use: When the caller has a view already.</para>
    /// <para>Expected outcome: The plan, or null when the seat has no campaign.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the view is null.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static CampaignPlan? PlanFor(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameMap map = view.Map;
        MatchState state = view.State;
        SeatId seat = view.Seat;
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        if (own.Memory.Campaign is not { } objective || !map.Hexes.ContainsKey(objective.Target))
        {
            return null;
        }

        CampaignStateInputs inputs = InputsFrom(view);
        return CampaignRules.BuildPlan(new CampaignPlanInput
        {
            Objective = objective,
            GroundUnits = inputs.GroundUnits,
            OwnHomeHexes = inputs.OwnHomeHexes,
            EnemyUnitCells = inputs.EnemyUnitCells,
            EnemyGroundCells = inputs.EnemyGroundCells,
            LandStepsFromWaypoint = CampaignLand.Steps(map, [CampaignRules.Waypoint(objective)], CampaignRules.ReachLimitSteps),
            HopDistance = HexRange.Distance,
            AssaultMinUnits = AssaultMinUnitsOf(own),
        });
    }

    /// <summary>Gives the assault minimum of a seat's posture.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureSettingsForSeat</c> followed by <c>campaignAssaultMinUnitsFor</c>.</para>
    /// <para>When to use: When the phase and the plan are decided.</para>
    /// <para>Expected outcome: 6 for overland and for a seat with no posture, 3 for blitz.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static int AssaultMinUnitsOf(MatchSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        return CampaignRules.AssaultMinUnitsFor(PostureSettings.For(seat.Memory.Posture?.Posture ?? Postures.Default).CampaignAssaultFactor);
    }

    /// <summary>Tells whether a unit type is a land unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isLandUnitType</c>.</para>
    /// <para>When to use: When ground units are picked.</para>
    /// <para>Expected outcome: True for infantry and armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    private static bool IsLand(UnitType type) => type is UnitType.Infantry or UnitType.Armor;

    /// <summary>Tells whether a land unit can stand on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>landUnitCanOccupyHex</c>.</para>
    /// <para>When to use: When the land hexes a seat controls are listed.</para>
    /// <para>Expected outcome: True when the hex lies on a continent or a large island.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The hex.</param>
    private static bool CanOccupy(GameMap map, HexCell cell) =>
        map.Hexes.TryGetValue(cell, out StrategicHex? hex) && (!hex.LandMass.ContinentIds.IsEmpty || !hex.LandMass.IslandIds.IsEmpty);
}
