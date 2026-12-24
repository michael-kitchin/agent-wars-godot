using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Campaigns;

/// <summary>A ground unit as the campaign rules see it.</summary>
/// <remarks>
/// <para>Purpose: The rules need only a unit's ID and where it stands.</para>
/// <para>When to use: When a plan is built from the units of a seat.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit's ID.</param>
/// <param name="Cell">The hex the unit stands on.</param>
public readonly record struct CampaignUnit(UnitId Id, HexCell Cell);

/// <summary>What a campaign asks of each ground unit this turn.</summary>
/// <remarks>
/// <para>Purpose: Holds which units march, which hold at the waypoint and which stay home, with the figures the briefing quotes.</para>
/// <para>When to use: Built by <see cref="CampaignRules.BuildPlan"/> for each consultation of a seat with a campaign.</para>
/// <para>Expected outcome: An immutable value. The two sets never list a home defender.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CampaignPlan
{
    /// <summary>The stored campaign that the plan carries out.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the briefing and the order rows the target, the staging hex and the phase of the campaign.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/>; read by the campaign objective section, the campaign order rows, the operations section and the option rows.</para>
    /// <para>Expected outcome: The campaign from the seat's memory, as resolved this turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Campaign Objective { get; init; }

    /// <summary>The hex that the campaign units march to.</summary>
    /// <remarks>
    /// <para>Purpose: Is the destination of every campaign march order.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/> from <see cref="CampaignRules.Waypoint"/>; read by <see cref="CampaignRules.OrderFor"/>.</para>
    /// <para>Expected outcome: The staging hex while the force assembles; the target otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Waypoint { get; init; }

    /// <summary>The ids of the ground units that follow the campaign this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which units get a campaign order to march or hold.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/>; read by <see cref="CampaignRules.OrderFor"/> and the campaign order rows of the briefing.</para>
    /// <para>Expected outcome: Free ground units that are not home defenders, not within one hex of an enemy, and can walk to the waypoint; empty when none qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableHashSet<UnitId> CampaignUnits { get; init; }

    /// <summary>The ids of the campaign units that stand at the waypoint while the force assembles.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a march order into a defend order for units already massed at the staging hex.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/>; read by <see cref="CampaignRules.OrderFor"/>.</para>
    /// <para>Expected outcome: Campaign units within the mass radius of 2 hexes of the staging hex; empty in the assault phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableHashSet<UnitId> HoldUnits { get; init; }

    /// <summary>The ids of the ground units kept at home against nearby enemies.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the units that guard home out of the campaign, and lists them in the briefing.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/> from <see cref="CampaignRules.ChooseHomeDefenders"/>; read by the campaign objective section and the campaign order rows.</para>
    /// <para>Expected outcome: Unit ids in the order of the seat's ground units; empty when no enemy ground unit threatens home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Defenders { get; init; }

    /// <summary>The number of enemy ground hexes that threaten the seat's units at home.</summary>
    /// <remarks>
    /// <para>Purpose: Is the figure the briefing quotes to explain why the home defenders stay.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/>; read by the campaign objective section of the briefing.</para>
    /// <para>Expected outcome: Hexes within the home defense radius of 3 hexes of a unit at home; zero when home is not threatened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int HomeThreatCount { get; init; }

    /// <summary>Whether the cap on home defenders left a threatened unit out.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the sentence that at most half the ground units stay home.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/>; read by the campaign objective section of the briefing.</para>
    /// <para>Expected outcome: True when half the ground units allowed fewer defenders than there were threats and a threatened unit was left out; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeDefenseCapped { get; init; }

    /// <summary>The number of ground units within the mass radius of the mass centres.</summary>
    /// <remarks>
    /// <para>Purpose: Is the figure the briefing compares with the threshold to show how far the assembly has come.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/>; read by the campaign objective section and the operations section of the briefing.</para>
    /// <para>Expected outcome: Units within 2 hexes of the staging hex while assembling, of the staging hex or the target in the assault, or of the target when there is no staging hex; zero when none is there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int MassedCount { get; init; }

    /// <summary>The number of massed units that the assault needs before it starts.</summary>
    /// <remarks>
    /// <para>Purpose: Is the figure the briefing quotes for when the assault starts, and half of it for when the campaign falls back.</para>
    /// <para>When to use: Set by <see cref="CampaignRules.BuildPlan"/> from <see cref="CampaignRules.AssaultThreshold"/>; read by the campaign objective section and the operations section.</para>
    /// <para>Expected outcome: At least 1, and at most the posture's minimum or the number of ground units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Threshold { get; init; }
}

/// <summary>The units kept at home against nearby enemies.</summary>
/// <remarks>
/// <para>Purpose: The result of choosing home defenders.</para>
/// <para>When to use: By <see cref="CampaignRules.ChooseHomeDefenders"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Defenders">The chosen units, in the order of the seat's ground units.</param>
/// <param name="ThreatCount">How many enemy ground hexes threaten the units at home.</param>
/// <param name="Capped">Whether the cap left a threatened unit out.</param>
public sealed record HomeDefense(ImmutableArray<UnitId> Defenders, int ThreatCount, bool Capped);

/// <summary>What a march or defend order of the campaign says.</summary>
/// <remarks>
/// <para>Purpose: The order a campaign gives one unit.</para>
/// <para>When to use: By <see cref="CampaignRules.OrderFor"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="March">True to march, false to defend where the unit stands.</param>
/// <param name="Destination">Where the order is to.</param>
public readonly record struct CampaignOrder(bool March, HexCell Destination);

/// <summary>An enemy city a campaign may take.</summary>
/// <remarks>
/// <para>Purpose: The facts the target score reads.</para>
/// <para>When to use: Built by <see cref="CampaignTargetSelection.KnownCities"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CampaignCity
{
    /// <summary>The hex of the city.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the candidate target that the campaign may choose.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by the target choice, the sea routes and the resolver.</para>
    /// <para>Expected outcome: A hex with at least one city cell that an active enemy holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }

    /// <summary>The number of city cells in the city.</summary>
    /// <remarks>
    /// <para>Purpose: Scales the city's target score, so that bigger cities rank higher.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by the target score of <see cref="CampaignTargetSelection"/> and the briefing.</para>
    /// <para>Expected outcome: One or more, as far as the seat knows the hex's infrastructure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }

    /// <summary>The seat that holds the city, as far as the seat knows.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the home-side and near-knockout weights and whether a pact partner holds the city.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by <see cref="CampaignTargetSelection.KnownCities"/> itself, which counts each holder's cities.</para>
    /// <para>Expected outcome: The known controller of an explored hex; for an unexplored hex the side whose home it lies in. Always an active enemy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Seats.SeatId Owner { get; init; }

    /// <summary>Whether the city lies in the home of an active enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the last-enemy choice whether a home city is in reach, and the air operations and the briefing whether a target is in an enemy home.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by <see cref="CampaignLastEnemyTarget"/>, the air operation candidates and the operations section.</para>
    /// <para>Expected outcome: True when the hex belongs to the home of exactly one active enemy; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool InEnemyHome { get; init; }

    /// <summary>Whether the city's holder is the side whose home it lies in.</summary>
    /// <remarks>
    /// <para>Purpose: Doubles the city's weight in the target score.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by the target score of <see cref="CampaignTargetSelection"/>.</para>
    /// <para>Expected outcome: True when the holder is the home's side; false for a city outside any home or taken by another side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HeldByHomeSide { get; init; }

    /// <summary>Whether the city's holder has few cities left and no pact with the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Triples the city's weight in the target score, so that the campaign finishes a weak enemy.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by the target score of <see cref="CampaignTargetSelection"/>.</para>
    /// <para>Expected outcome: True when the holder has at most 5 known cities and is not a pact partner; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool OwnerNearKnockout { get; init; }

    /// <summary>The number of fortified cells in the city that the seat knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Lowers the city's target score, by one step for every 4 fortified cells.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by the target score of <see cref="CampaignTargetSelection"/>.</para>
    /// <para>Expected outcome: Zero or more; zero for a city the seat has not explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int KnownFortifiedCount { get; init; }

    /// <summary>Whether the city's holder has an active pact with the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the campaign and the sea tests from choosing a partner's city, and drops a stored engine target that a partner holds.</para>
    /// <para>When to use: Set by <see cref="CampaignTargetSelection.KnownCities"/>; read by <see cref="CampaignObjectiveResolution.Resolve"/> and <see cref="CampaignSeaRules"/>.</para>
    /// <para>Expected outcome: True when the holder is one of the pact partners passed in; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HeldByPactPartner { get; init; }
}

/// <summary>The facts a campaign plan is built from.</summary>
/// <remarks>
/// <para>Purpose: Keeps the plan builder to few arguments.</para>
/// <para>When to use: Built once for each plan.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CampaignPlanInput
{
    /// <summary>The stored campaign that the plan is built for.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the plan its waypoint, its phase and its mass centres.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>.</para>
    /// <para>Expected outcome: The campaign from the seat's memory; a campaign whose target is not on the map gets no plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Campaign Objective { get; init; }

    /// <summary>The seat's free ground units, in the order of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Are the units that the plan splits into followers, holders and home defenders.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>.</para>
    /// <para>Expected outcome: Infantry and armor that are not carried and not in an operation; empty gives a plan with no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignUnit> GroundUnits { get; init; }

    /// <summary>The hexes of the seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which units stand at home and may be kept there as defenders.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>, which passes it to <see cref="CampaignRules.ChooseHomeDefenders"/>.</para>
    /// <para>Expected outcome: The home's hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<HexCell> OwnHomeHexes { get; init; }

    /// <summary>The hexes where the seat sees an enemy unit of any type.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a unit in contact with an enemy out of the campaign.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>.</para>
    /// <para>Expected outcome: One hex for each enemy unit seen, repeats allowed; empty when the seat sees no enemy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> EnemyUnitCells { get; init; }

    /// <summary>The hexes where the seat sees an enemy ground unit.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the threats to the units at home, which decides the home defenders.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>, which passes it to <see cref="CampaignRules.ChooseHomeDefenders"/>.</para>
    /// <para>Expected outcome: One hex for each enemy infantry or armor unit seen; empty when none is seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> EnemyGroundCells { get; init; }

    /// <summary>The land steps from the campaign's waypoint to each hex that a land unit can walk to.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a unit that cannot walk to the waypoint out of the campaign.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>.</para>
    /// <para>Expected outcome: Steps by hex, up to the reach limit of 30; a hex missing from it cannot reach the waypoint by land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> LandStepsFromWaypoint { get; init; }

    /// <summary>The function that measures the hops between two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Measures the contact, mass and home defense radii of the plan.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>.</para>
    /// <para>Expected outcome: <see cref="HexRange.Distance"/> in play: the grid distance, or null when it cannot be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HopDistance HopDistance { get; init; }

    /// <summary>The fewest massed units that the seat's posture asks for before an assault.</summary>
    /// <remarks>
    /// <para>Purpose: Sets, with the number of ground units, the threshold of the plan.</para>
    /// <para>When to use: Set by <see cref="CampaignObjectiveFlow"/> when it builds the plan of the stored campaign; read by <see cref="CampaignRules.BuildPlan"/>; set from <see cref="CampaignObjectiveFlow.AssaultMinUnitsOf"/>.</para>
    /// <para>Expected outcome: A number of units: 6, the default of <see cref="CampaignRules.AssaultMinUnits"/>, for overland or no posture, and 3 for blitz.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int AssaultMinUnits { get; init; } = CampaignRules.AssaultMinUnits;
}
