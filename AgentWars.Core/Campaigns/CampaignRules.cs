using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Campaigns;

/// <summary>The radii of a ground campaign.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class CampaignRules
{
    /// <summary>The hexes within which units must mass round the staging hex before the assault phase begins</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MassRadius = 2;

    /// <summary>The hexes within which enemy ground units make the engine keep home defenders</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int HomeDefenseRadius = 3;

    /// <summary>The hexes within which a unit keeps fighting an enemy instead of marching on</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ContactRadius = 1;

    /// <summary>The land steps within which a stored campaign target stays reachable by land</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ReachLimitSteps = 30;

    /// <summary>The most ground units that the assault needs massed</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AssaultMinUnits = 6;

    /// <summary>The share of ground units that may stay home as defenders</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double HomeDefenderMaxShare = 0.5;
    /// <summary>Gives how many ground units must mass before the assault starts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignAssaultThreshold</c>.</para>
    /// <para>When to use: When the phase is decided.</para>
    /// <para>Expected outcome: At least 1 and at most the number of ground units or the minimum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groundUnitCount">How many ground units the seat has.</param>
    /// <param name="minUnits">The most the assault ever needs.</param>
    public static int AssaultThreshold(int groundUnitCount, int minUnits = AssaultMinUnits) => Math.Max(1, Math.Min(minUnits, groundUnitCount));

    /// <summary>Scales the assault minimum by a posture's factor.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignAssaultMinUnitsFor</c>.</para>
    /// <para>When to use: When a posture other than overland is held.</para>
    /// <para>Expected outcome: At least 1: the factor times 6, rounded up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="factor">The posture's campaign assault factor.</param>
    public static int AssaultMinUnitsFor(double factor) => Math.Max(1, (int)Math.Ceiling(AssaultMinUnits * factor));

    /// <summary>Gives the hexes the force masses round.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignMassCenters</c>: the target when there is no staging hex, the staging hex while assembling, and both in the assault.</para>
    /// <para>When to use: When units are counted as massed.</para>
    /// <para>Expected outcome: One or two hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="objective">The campaign.</param>
    public static ImmutableArray<HexCell> MassCenters(Campaign objective)
    {
        ArgumentNullException.ThrowIfNull(objective);
        return objective.Staging is not { } staging ? [objective.Target] : objective.Phase == CampaignPhase.Assemble ? [staging] : [staging, objective.Target];
    }

    /// <summary>Counts the units within the mass radius of the centers.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>countMassedUnits</c>.</para>
    /// <para>When to use: When the phase is decided and the briefing quotes the figure.</para>
    /// <para>Expected outcome: The number of units with a center within <see cref="MassRadius"/> hops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unitCells">Where the units stand.</param>
    /// <param name="centers">The mass centers.</param>
    /// <param name="hops">Measures hops.</param>
    public static int CountMassed(IEnumerable<HexCell> unitCells, IReadOnlyList<HexCell> centers, HopDistance hops)
    {
        ArgumentNullException.ThrowIfNull(unitCells);
        return unitCells.Count(cell => AnyWithin(cell, centers, MassRadius, hops));
    }

    /// <summary>Decides the next phase of a campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nextCampaignPhase</c>. With no staging hex the phase is always assault. Assembling becomes assault when the threshold is massed, and an assault falls back below half of it, rounded up.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The stored phase.</param>
    /// <param name="staging">The staging hex, if any.</param>
    /// <param name="massedCount">How many units are massed.</param>
    /// <param name="threshold">How many must be massed.</param>
    public static CampaignPhase NextPhase(CampaignPhase phase, HexCell? staging, int massedCount, int threshold) =>
        staging is null ? CampaignPhase.Assault
        : phase == CampaignPhase.Assemble ? (massedCount >= threshold ? CampaignPhase.Assault : CampaignPhase.Assemble)
        : massedCount < (int)Math.Ceiling(threshold / 2.0) ? CampaignPhase.Assemble : CampaignPhase.Assault;

    /// <summary>Gives the hex the campaign units march to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignWaypoint</c>: the staging hex while assembling, the target otherwise.</para>
    /// <para>When to use: When orders and plans are built.</para>
    /// <para>Expected outcome: A hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="objective">The campaign.</param>
    public static HexCell Waypoint(Campaign objective)
    {
        ArgumentNullException.ThrowIfNull(objective);
        return objective.Phase == CampaignPhase.Assemble && objective.Staging is { } staging ? staging : objective.Target;
    }

    /// <summary>Picks the units that stay home against enemies nearby.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseHomeDefenders</c>. Units at home within the home defense radius of an enemy ground unit are ranked by the hops to the nearest threat, then by ID, and the nearest are kept home up to the number of threats and half of the ground units.</para>
    /// <para>When to use: When a plan is built.</para>
    /// <para>Expected outcome: The defenders in the order of the ground units, the threat count and whether the cap cut the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groundUnits">The seat's free ground units.</param>
    /// <param name="ownHomeHexes">The hexes of the seat's home.</param>
    /// <param name="enemyGroundCells">Where the enemy ground units stand, one entry for each unit.</param>
    /// <param name="hops">Measures hops.</param>
    public static HomeDefense ChooseHomeDefenders(IReadOnlyList<CampaignUnit> groundUnits, IReadOnlySet<HexCell> ownHomeHexes, IReadOnlyList<HexCell> enemyGroundCells, HopDistance hops)
    {
        ArgumentNullException.ThrowIfNull(groundUnits);
        ArgumentNullException.ThrowIfNull(ownHomeHexes);
        ArgumentNullException.ThrowIfNull(enemyGroundCells);
        GameLog.Debug("Choosing home defenders among {0} ground units", groundUnits.Count);
        CampaignUnit[] homeUnits = [.. groundUnits.Where(unit => ownHomeHexes.Contains(unit.Cell))];
        HexCell[] threats = [.. enemyGroundCells.Where(enemy => homeUnits.Any(unit => AnyWithin(unit.Cell, [enemy], HomeDefenseRadius, hops)))];
        List<(CampaignUnit Unit, int Hops)> ranked = [];
        foreach (CampaignUnit unit in homeUnits)
        {
            int? nearest = NearestHops(unit.Cell, threats, hops);
            if (nearest is { } found && found <= HomeDefenseRadius)
            {
                ranked.Add((unit, found));
            }
        }

        ranked = [.. ranked.OrderBy(entry => entry.Hops).ThenBy(entry => entry.Unit.Id.ToString(), StringComparer.Ordinal)];
        int cap = Math.Min(threats.Length, (int)Math.Floor(groundUnits.Count * HomeDefenderMaxShare));
        HashSet<UnitId> chosen = [.. ranked.Take(cap).Select(entry => entry.Unit.Id)];
        return new HomeDefense([.. groundUnits.Where(unit => chosen.Contains(unit.Id)).Select(unit => unit.Id)], threats.Length, ranked.Count > cap && cap < threats.Length);
    }

    /// <summary>Tells whether an assembling force is ready to assault.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignAssaultReady</c>.</para>
    /// <para>When to use: When the engine decides whether to launch against the target.</para>
    /// <para>Expected outcome: True only while assembling at a staging hex with the threshold massed round it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="objective">The campaign.</param>
    /// <param name="groundCells">Where the ground units stand.</param>
    /// <param name="hops">Measures hops.</param>
    /// <param name="assaultMinUnits">The assault minimum.</param>
    public static bool AssaultReady(Campaign objective, IReadOnlyList<HexCell> groundCells, HopDistance hops, int assaultMinUnits = AssaultMinUnits)
    {
        ArgumentNullException.ThrowIfNull(objective);
        ArgumentNullException.ThrowIfNull(groundCells);
        if (objective.Phase != CampaignPhase.Assemble || objective.Staging is not { } staging || groundCells.Count == 0)
        {
            return false;
        }

        return CountMassed(groundCells, [staging], hops) >= AssaultThreshold(groundCells.Count, assaultMinUnits);
    }

    /// <summary>Builds the plan of a campaign for one consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildCampaignPlan</c>. A unit follows the campaign unless it is a home defender, is within the contact radius of an enemy, or cannot walk to the waypoint. While assembling, a follower within the mass radius of the waypoint holds.</para>
    /// <para>When to use: Once for each consultation of a seat with a campaign.</para>
    /// <para>Expected outcome: A plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static CampaignPlan BuildPlan(CampaignPlanInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Campaign objective = input.Objective;
        HexCell waypoint = Waypoint(objective);
        bool assembling = objective.Phase == CampaignPhase.Assemble && objective.Staging is not null;
        HomeDefense home = ChooseHomeDefenders(input.GroundUnits, input.OwnHomeHexes, input.EnemyGroundCells, input.HopDistance);
        HashSet<UnitId> defenders = [.. home.Defenders];
        HashSet<UnitId> followers = [];
        HashSet<UnitId> holders = [];
        foreach (CampaignUnit unit in input.GroundUnits)
        {
            if (defenders.Contains(unit.Id) || AnyWithin(unit.Cell, input.EnemyUnitCells, ContactRadius, input.HopDistance) || !input.LandStepsFromWaypoint.ContainsKey(unit.Cell))
            {
                continue;
            }

            followers.Add(unit.Id);
            if (assembling && AnyWithin(unit.Cell, [waypoint], MassRadius, input.HopDistance))
            {
                holders.Add(unit.Id);
            }
        }

        HexCell[] cells = [.. input.GroundUnits.Select(unit => unit.Cell)];
        return new CampaignPlan
        {
            Objective = objective,
            Waypoint = waypoint,
            CampaignUnits = [.. followers],
            HoldUnits = [.. holders],
            Defenders = home.Defenders,
            HomeThreatCount = home.ThreatCount,
            HomeDefenseCapped = home.Capped,
            MassedCount = CountMassed(cells, MassCenters(objective), input.HopDistance),
            Threshold = AssaultThreshold(cells.Length, input.AssaultMinUnits),
        };
    }

    /// <summary>Gives the order a campaign gives one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignOrderFor</c>: a follower that holds or already stands at the waypoint defends where it is, and any other follower marches to the waypoint.</para>
    /// <para>When to use: When standing orders are generated for the seat.</para>
    /// <para>Expected outcome: An order, or null when the plan does not cover the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The plan, or null.</param>
    /// <param name="unit">The unit.</param>
    public static CampaignOrder? OrderFor(CampaignPlan? plan, CampaignUnit unit)
    {
        if (plan is null || !plan.CampaignUnits.Contains(unit.Id))
        {
            return null;
        }

        return plan.HoldUnits.Contains(unit.Id) || unit.Cell == plan.Waypoint ? new CampaignOrder(false, unit.Cell) : new CampaignOrder(true, plan.Waypoint);
    }

    /// <summary>Gives a unit's role in the campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignRoleForUnit</c>.</para>
    /// <para>When to use: When the briefing or the options show what a unit does for the campaign.</para>
    /// <para>Expected outcome: The waypoint and whether the unit holds, or null when the unit is not a follower.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The plan, or null.</param>
    /// <param name="unit">The unit's ID.</param>
    public static (HexCell Waypoint, bool Hold)? RoleFor(CampaignPlan? plan, UnitId unit) =>
        plan is null || !plan.CampaignUnits.Contains(unit) ? null : (plan.Waypoint, plan.HoldUnits.Contains(unit));

    /// <summary>Tells whether any target is within a radius of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>anyWithinHops</c>; a pair that cannot be measured does not count.</para>
    /// <para>When to use: By the rules of this class.</para>
    /// <para>Expected outcome: True when some target is within the radius.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The first hex.</param>
    /// <param name="targets">The hexes to test.</param>
    /// <param name="radius">The most hops.</param>
    /// <param name="hops">Measures hops.</param>
    private static bool AnyWithin(HexCell from, IReadOnlyList<HexCell> targets, int radius, HopDistance hops) =>
        targets.Any(target => hops(from, target) is { } distance && distance <= radius);

    /// <summary>Gives the hops to the nearest target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nearestHops</c>.</para>
    /// <para>When to use: When home defenders are ranked.</para>
    /// <para>Expected outcome: The fewest hops, or null when none can be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The hex.</param>
    /// <param name="targets">The hexes to test.</param>
    /// <param name="hops">Measures hops.</param>
    private static int? NearestHops(HexCell from, IReadOnlyList<HexCell> targets, HopDistance hops)
    {
        int? nearest = null;
        foreach (HexCell target in targets)
        {
            if (hops(from, target) is { } distance && (nearest is null || distance < nearest))
            {
                nearest = distance;
            }
        }

        return nearest;
    }
}
