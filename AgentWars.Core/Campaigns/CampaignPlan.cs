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
    /// <summary>The stored campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stored campaign.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Campaign Objective { get; init; }

    /// <summary>The hex the campaign units march to.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex the campaign units march to.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Waypoint { get; init; }

    /// <summary>The units that follow the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the units that follow the campaign.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableHashSet<UnitId> CampaignUnits { get; init; }

    /// <summary>The campaign units that stand at the waypoint while the force assembles.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the campaign units that stand at the waypoint while the force assembles.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableHashSet<UnitId> HoldUnits { get; init; }

    /// <summary>The units kept at home, in the order of the seat's ground units.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the units kept at home, in the order of the seat's ground units.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Defenders { get; init; }

    /// <summary>How many enemy ground hexes threaten the units at home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many enemy ground hexes threaten the units at home.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int HomeThreatCount { get; init; }

    /// <summary>Whether the share of units allowed to stay home cut the defenders short.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the share of units allowed to stay home cut the defenders short.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeDefenseCapped { get; init; }

    /// <summary>How many ground units stand within the mass radius of the mass centers.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many ground units stand within the mass radius of the mass centers.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int MassedCount { get; init; }

    /// <summary>How many must mass before the assault starts.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many must mass before the assault starts.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlan"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
    /// <summary>The city hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the city hex.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }

    /// <summary>How many city cells it has.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many city cells it has.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }

    /// <summary>The seat that holds it as far as the commander knows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat that holds it as far as the commander knows.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Seats.SeatId Owner { get; init; }

    /// <summary>Whether it lies in an active enemy's home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether it lies in an active enemy's home.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool InEnemyHome { get; init; }

    /// <summary>Whether its holder is the side whose home it is.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether its holder is the side whose home it is.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HeldByHomeSide { get; init; }

    /// <summary>Whether its holder has few cities left and no pact with the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether its holder has few cities left and no pact with the commander.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool OwnerNearKnockout { get; init; }

    /// <summary>How many fortified cells the commander knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many fortified cells the commander knows of.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int KnownFortifiedCount { get; init; }

    /// <summary>Whether its holder has an active pact with the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether its holder has an active pact with the commander.</para>
    /// <para>When to use: Set it when a <see cref="CampaignCity"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
    /// <summary>The stored campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stored campaign.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Campaign Objective { get; init; }

    /// <summary>The seat's ground units that are free for the campaign, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat's ground units that are free for the campaign, in order.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignUnit> GroundUnits { get; init; }

    /// <summary>The hexes of the seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hexes of the seat's home.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<HexCell> OwnHomeHexes { get; init; }

    /// <summary>Where every enemy unit the seat sees stands.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies where every enemy unit the seat sees stands.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> EnemyUnitCells { get; init; }

    /// <summary>Where every enemy ground unit the seat sees stands.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies where every enemy ground unit the seat sees stands.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<HexCell> EnemyGroundCells { get; init; }

    /// <summary>The land steps from the waypoint to each hex a land unit can walk to.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the land steps from the waypoint to each hex a land unit can walk to.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> LandStepsFromWaypoint { get; init; }

    /// <summary>Measures hops.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies measures hops.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HopDistance HopDistance { get; init; }

    /// <summary>The assault threshold, or the default.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the assault threshold, or the default.</para>
    /// <para>When to use: Set it when a <see cref="CampaignPlanInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int AssaultMinUnits { get; init; } = CampaignRules.AssaultMinUnits;
}
