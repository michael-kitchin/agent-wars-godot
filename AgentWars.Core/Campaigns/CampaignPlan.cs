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
/// <param name="Objective">The stored campaign.</param>
/// <param name="Waypoint">The hex the campaign units march to.</param>
/// <param name="CampaignUnits">The units that follow the campaign.</param>
/// <param name="HoldUnits">The campaign units that stand at the waypoint while the force assembles.</param>
/// <param name="Defenders">The units kept at home, in the order of the seat's ground units.</param>
/// <param name="HomeThreatCount">How many enemy ground hexes threaten the units at home.</param>
/// <param name="HomeDefenseCapped">Whether the share of units allowed to stay home cut the defenders short.</param>
/// <param name="MassedCount">How many ground units stand within the mass radius of the mass centers.</param>
/// <param name="Threshold">How many must mass before the assault starts.</param>
public sealed record CampaignPlan(
    Campaign Objective,
    HexCell Waypoint,
    ImmutableHashSet<UnitId> CampaignUnits,
    ImmutableHashSet<UnitId> HoldUnits,
    ImmutableArray<UnitId> Defenders,
    int HomeThreatCount,
    bool HomeDefenseCapped,
    int MassedCount,
    int Threshold);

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
/// <param name="Cell">The city hex.</param>
/// <param name="UrbanCells">How many city cells it has.</param>
/// <param name="Owner">The seat that holds it as far as the commander knows.</param>
/// <param name="InEnemyHome">Whether it lies in an active enemy's home.</param>
/// <param name="HeldByHomeSide">Whether its holder is the side whose home it is.</param>
/// <param name="OwnerNearKnockout">Whether its holder has few cities left and no pact with the commander.</param>
/// <param name="KnownFortifiedCount">How many fortified cells the commander knows of.</param>
/// <param name="HeldByPactPartner">Whether its holder has an active pact with the commander.</param>
public sealed record CampaignCity(
    HexCell Cell,
    int UrbanCells,
    Seats.SeatId Owner,
    bool InEnemyHome,
    bool HeldByHomeSide,
    bool OwnerNearKnockout,
    int KnownFortifiedCount,
    bool HeldByPactPartner);

/// <summary>The facts a campaign plan is built from.</summary>
/// <remarks>
/// <para>Purpose: Keeps the plan builder to few arguments.</para>
/// <para>When to use: Built once for each plan.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Objective">The stored campaign.</param>
/// <param name="GroundUnits">The seat's ground units that are free for the campaign, in order.</param>
/// <param name="OwnHomeHexes">The hexes of the seat's home.</param>
/// <param name="EnemyUnitCells">Where every enemy unit the seat sees stands.</param>
/// <param name="EnemyGroundCells">Where every enemy ground unit the seat sees stands.</param>
/// <param name="LandStepsFromWaypoint">The land steps from the waypoint to each hex a land unit can walk to.</param>
/// <param name="HopDistance">Measures hops.</param>
/// <param name="AssaultMinUnits">The assault threshold, or the default.</param>
public sealed record CampaignPlanInput(
    Campaign Objective,
    ImmutableArray<CampaignUnit> GroundUnits,
    IReadOnlySet<HexCell> OwnHomeHexes,
    IReadOnlyList<HexCell> EnemyUnitCells,
    IReadOnlyList<HexCell> EnemyGroundCells,
    IReadOnlyDictionary<HexCell, int> LandStepsFromWaypoint,
    HopDistance HopDistance,
    int AssaultMinUnits = CampaignRules.AssaultMinUnits);
