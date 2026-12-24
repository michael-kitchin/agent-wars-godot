using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Options;

/// <summary>The possible actions of a seat's units on the strategic map.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>collectAggregatedPossibleActionRows</c> for the strategic map and the table of this turn's options: where each unit may move, ferry, strike, drop or fire, cut to the hexes that matter.</para>
/// <para>When to use: By the best options table and by the operational map, whose window must show every target.</para>
/// <para>Expected outcome: One merged row for each unit and hex, in the order the rows were first found.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OptionRows
{
    /// <summary>The action name of a march or an attack by moving.</summary>
    public const string MoveMelee = "move/melee";

    /// <summary>The action name of a march that closes on the nearest enemy.</summary>
    public const string Approach = "approach";

    /// <summary>The action name of a march toward a campaign waypoint.</summary>
    public const string Advance = "advance";

    /// <summary>The action name of a ranged attack.</summary>
    public const string Ranged = "ranged attack";

    /// <summary>The action name of an air strike.</summary>
    public const string AirStrike = "air strike";

    /// <summary>The action name of an air drop.</summary>
    public const string AirDrop = "air drop";

    /// <summary>The action name of a ferry.</summary>
    public const string Ferry = "ferry";

    /// <summary>The distance written for a target that has no measurable distance.</summary>
    /// <remarks>
    /// <para>Purpose: A row needs a distance for sorting even when the hex line between origin and target cannot be measured, so it sorts last.</para>
    /// <para>When to use: By <see cref="Append"/> when <see cref="HexLines.Distance"/> returns no value.</para>
    /// <para>Expected outcome: A number larger than any real distance on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Unmeasurable = 999;

    /// <summary>The rank of an action name that the ranking does not know.</summary>
    /// <remarks>
    /// <para>Purpose: Sends unknown actions to the end of a merged row's action list.</para>
    /// <para>When to use: By <see cref="ActionRank"/> as the default case.</para>
    /// <para>Expected outcome: A number larger than the ranks of the known actions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ActionOrderFallback = 999;

    /// <summary>Collects the merged rows of the seat's units.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the unit's moves, strikes, drops and ranged attacks for this turn and merges the rows of one unit and hex.</para>
    /// <para>When to use: Once for each prompt.</para>
    /// <para>Expected outcome: The merged rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The index of the view.</param>
    /// <param name="plan">The seat's campaign plan, or null.</param>
    public static ImmutableArray<OptionTableRow> Collect(ActionIndex index, CampaignPlan? plan)
    {
        ArgumentNullException.ThrowIfNull(index);
        CommanderView view = index.View;
        SeatId seat = view.Seat;
        Owner own = Owner.Of(seat);
        HashSet<HexCell> homeland = [.. view.State.Seats.Where(other => other.Id != seat && other.IsActive).SelectMany(other => other.Home.Hexes)];
        MovementGround ground = new(view.Map, view.Perspective.KnownDamage());
        MovementPace pace = MovementPace.Of(view.Map, view.State);
        HashSet<HexCell> enemyCells = [.. index.EnemyUnitsByHex.Keys];
        HashSet<HexCell> stayPut = StayPut(index);
        HashSet<HexCell> held = [.. view.State.Control.Where(pair => pair.Value == own && index.AirBaseIntact(pair.Key)).Select(pair => pair.Key)];
        List<RawOptionRow> rows = [];
        foreach (MatchUnit unit in view.Units.Where(candidate => candidate.Owner == own && candidate.Type != UnitType.Missile).OrderBy(candidate => candidate.Id))
        {
            string id = unit.Id.ToString();
            ImmutableArray<HexCell> legal = unit.Type == UnitType.Air
                ? FerryDestinations(index, view, unit, held)
                : unit.Carrier is not null && unit.Type is UnitType.Infantry or UnitType.Armor
                    ? []
                    : OneTurnMoves.Destinations(ground, unit.Type, unit.Cell, pace.RangeOf(unit));
            List<HexCell> moves = [.. legal.Where(cell => cell != unit.Cell)];
            string moveAction = unit.Type == UnitType.Air ? Ferry : MoveMelee;
            string? enemyOverride = null;
            if (unit.Type != UnitType.Air)
            {
                MoveChoice choice = InterestFilters.Choose(index, unit.Cell, moves, enemyCells, stayPut, plan is { } campaign && campaign.CampaignUnits.Contains(unit.Id) ? new CampaignRole(campaign.Waypoint, campaign.HoldUnits.Contains(unit.Id)) : null);
                moves = choice.Hexes;
                moveAction = choice.Action;
                enemyOverride = choice.EnemyOverride;
            }

            Append(rows, index, homeland, id, unit.Cell, moveAction, moves, strike: false, enemyOverride);
            if (unit.Type == UnitType.Air)
            {
                AppendAir(rows, index, homeland, unit, id);
            }
            else if (CombatValues.WeaponRange(unit.Type) >= 1)
            {
                List<HexCell> targets = [.. enemyCells.Where(cell => HexRange.Distance(unit.Cell, cell) is int d && d >= 0 && d <= CombatValues.WeaponRange(unit.Type) && cell != unit.Cell)];
                Append(rows, index, homeland, id, unit.Cell, Ranged, targets, strike: false, null);
            }
        }

        return rows.Count == 0 ? [] : Merge(OmitStrikingFerries(rows));
    }



    /// <summary>Finds the hexes whose own units stay where they are this turn.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with a standing order to move elsewhere does not hold its hex, so other units may step there. A hex counts as held when at least one of its units has no such order.</para>
    /// <para>When to use: By <see cref="Collect"/> before it filters moves, and by other code that needs the same set.</para>
    /// <para>Expected outcome: The hexes that keep at least one of the seat's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The index of the view.</param>
    internal static HashSet<HexCell> StayPut(ActionIndex index)
    {
        Owner own = Owner.Of(index.Seat);
        Dictionary<UnitId, HexCell> moves = [];
        foreach (StandingOrder order in index.View.State.StandingOrders.Values.Where(order => order.Owner == own && order.NextMove is not null))
        {
            moves[order.Unit] = order.NextMove!.Value;
        }

        HashSet<HexCell> stay = [];
        foreach ((HexCell cell, List<IndexedUnit> units) in index.FriendlyUnitsByHex)
        {
            foreach (IndexedUnit unit in units)
            {
                if (moves.TryGetValue(unit.Id, out HexCell destination) && destination != cell)
                {
                    continue;
                }

                stay.Add(cell);
            }
        }

        return stay;
    }

    /// <summary>Lists where an air unit may ferry to.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit moves only between airports that the seat holds, and only from a base that still works.</para>
    /// <para>When to use: By <see cref="Collect"/> in place of ground movement for air units.</para>
    /// <para>Expected outcome: The reachable held airports other than the unit's own hex, or nothing when the unit's base is damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The index of the view.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="unit">The air unit.</param>
    /// <param name="held">The hexes with an intact airport that the seat controls.</param>
    private static ImmutableArray<HexCell> FerryDestinations(ActionIndex index, CommanderView view, MatchUnit unit, HashSet<HexCell> held)
    {
        if (!index.AirBaseIntact(unit.Cell))
        {
            return [];
        }

        return [.. FerryRoutes.Reachable(view.Map, view.State, unit, held).Where(cell => cell != unit.Cell && held.Contains(cell))];
    }

    /// <summary>Adds the air strike and air drop rows of an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the hexes within strike range that hold an enemy or enemy infrastructure, and the hexes where infantry could drop, which are enemies or cities not held by the seat that land units can occupy.</para>
    /// <para>When to use: By <see cref="Collect"/> for each air unit, after its ferry row.</para>
    /// <para>Expected outcome: Rows added to the list. Nothing is added when the unit's airport is damaged, and no drop rows are added when no infantry can be carried or the unit sits on a neutral border hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows found so far, which this method adds to.</param>
    /// <param name="index">The index of the view.</param>
    /// <param name="homeland">The cells of the enemy home regions.</param>
    /// <param name="unit">The air unit.</param>
    /// <param name="id">The unit's ID as text.</param>
    private static void AppendAir(List<RawOptionRow> rows, ActionIndex index, HashSet<HexCell> homeland, MatchUnit unit, string id)
    {
        if (!index.AirBaseIntact(unit.Cell))
        {
            return;
        }

        Owner own = Owner.Of(index.Seat);
        IEnumerable<HexCell> disk = HexGrid.Disk(unit.Cell, CombatValues.AirStrikeRange).Where(index.Hexes.Contains);
        List<HexCell> strikes = [.. disk.Where(cell => cell != unit.Cell && index.StrikeKinds(cell).Length > 0 && InterestFilters.KeepsStrike(index, cell))];
        Append(rows, index, homeland, id, unit.Cell, AirStrike, strikes, strike: true, null);
        if (!CanListDrop(index, unit) || index.View.Map.Hexes.TryGetValue(unit.Cell, out StrategicHex? here) && here.Role == HexRole.NeutralBorder)
        {
            return;
        }

        MovementGround ground = new(index.View.Map, index.View.Perspective.KnownDamage());
        List<HexCell> drops = [.. disk.Where(cell => cell != unit.Cell && LandMovement.CanOccupy(ground, cell) && (index.EnemyOn(cell) || index.Infra(cell).Urban > 0 && index.Control.GetValueOrDefault(cell) != own))];
        Append(rows, index, homeland, id, unit.Cell, AirDrop, drops, strike: false, null);
    }

    /// <summary>Tells whether an air unit has infantry that it could drop.</summary>
    /// <remarks>
    /// <para>Purpose: Drop rows are only worth listing when the seat has infantry aboard the air unit or on its hex.</para>
    /// <para>When to use: By <see cref="AppendAir"/> before it builds drop rows.</para>
    /// <para>Expected outcome: True when one of the seat's infantry units is carried by the air unit or stands uncarried on its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The index of the view.</param>
    /// <param name="air">The air unit.</param>
    private static bool CanListDrop(ActionIndex index, MatchUnit air)
    {
        Owner own = Owner.Of(index.Seat);
        return index.View.Units.Any(unit => unit.Type == UnitType.Infantry && unit.Owner == own && (unit.Carrier == air.Id || unit.Carrier is null && unit.Cell == air.Cell));
    }

    /// <summary>Adds one row for each target hex of one action.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the targets into homeland, nearest and other buckets, sorts each by location and fills the distance, the enemy text and the features of every row.</para>
    /// <para>When to use: By <see cref="Collect"/> and <see cref="AppendAir"/> once for each unit and action.</para>
    /// <para>Expected outcome: Rows added to the list in bucket order. Nothing is added when there are no hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows found so far, which this method adds to.</param>
    /// <param name="index">The index of the view.</param>
    /// <param name="homeland">The cells of the enemy home regions.</param>
    /// <param name="id">The unit's ID as text.</param>
    /// <param name="origin">The unit's hex.</param>
    /// <param name="action">The action name.</param>
    /// <param name="hexes">The target hexes.</param>
    /// <param name="strike">True to describe the targets as strike targets.</param>
    /// <param name="enemyOverride">The Target Units text that replaces the hex's own, or null.</param>
    private static void Append(List<RawOptionRow> rows, ActionIndex index, HashSet<HexCell> homeland, string id, HexCell origin, string action, List<HexCell> hexes, bool strike, string? enemyOverride)
    {
        if (hexes.Count == 0)
        {
            return;
        }

        (List<HexCell> near, List<HexCell> nearest, List<HexCell> other) = HexPartition.Split(hexes, homeland);
        foreach ((OptionBucket bucket, List<HexCell> list) in new[] { (OptionBucket.Homeland, near), (OptionBucket.Nearest, nearest), (OptionBucket.Other, other) })
        {
            foreach (HexCell cell in HexPartition.SortByLocation(list))
            {
                rows.Add(new RawOptionRow
                {
                    Bucket = bucket,
                    UnitId = id,
                    Action = action,
                    Target = cell,
                    Distance = HexLines.Distance(origin, cell) ?? Unmeasurable,
                    EnemySummary = enemyOverride ?? index.EnemyText(cell),
                    Features = strike ? index.StrikeFeatures(cell) : index.Features(cell),
                    EnemyUnitCount = index.EnemyUnitsByHex.TryGetValue(cell, out List<IndexedUnit>? enemies) ? enemies.Count : 0,
                    UrbanCells = index.Infra(cell).Urban,
                });
            }
        }
    }

    /// <summary>Drops the ferry rows of air units that have a strike row.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit that can strike this turn is shown striking, so its ferry options would only add noise.</para>
    /// <para>When to use: By <see cref="Collect"/> before the rows are merged.</para>
    /// <para>Expected outcome: The rows without the ferry rows of units that strike, or the same list when no unit strikes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows found.</param>
    internal static List<RawOptionRow> OmitStrikingFerries(List<RawOptionRow> rows)
    {
        HashSet<string> striking = [.. rows.Where(row => row.Action == AirStrike).Select(row => row.UnitId)];
        return striking.Count == 0 ? rows : [.. rows.Where(row => !(row.Action == Ferry && striking.Contains(row.UnitId)))];
    }

    /// <summary>Merges the rows of one unit and one target hex into a single row.</summary>
    /// <remarks>
    /// <para>Purpose: A unit may reach a hex by several actions, and the table shows one row with all of them. The merge keeps the best bucket, the longer enemy and feature texts and the largest counts.</para>
    /// <para>When to use: By <see cref="Collect"/> after the ferry rows are filtered.</para>
    /// <para>Expected outcome: One row for each unit and hex, in the order the pairs first appeared, with the actions ranked and joined by commas.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The raw rows.</param>
    internal static ImmutableArray<OptionTableRow> Merge(List<RawOptionRow> rows)
    {
        Dictionary<(string, HexCell), (RawOptionRow First, OptionBucket Bucket, string Enemy, string Features, int Enemies, int Urban, List<string> Actions)> byKey = [];
        List<(string, HexCell)> order = [];
        foreach (RawOptionRow row in rows)
        {
            (string, HexCell) key = (row.UnitId, row.Target);
            if (!byKey.TryGetValue(key, out var entry))
            {
                byKey[key] = (row, row.Bucket, row.EnemySummary, row.Features, row.EnemyUnitCount, row.UrbanCells, [row.Action]);
                order.Add(key);
                continue;
            }

            if (!entry.Actions.Contains(row.Action))
            {
                entry.Actions.Add(row.Action);
            }

            byKey[key] = (entry.First, row.Bucket < entry.Bucket ? row.Bucket : entry.Bucket, Preferred(entry.Enemy, row.EnemySummary), Preferred(entry.Features, row.Features), Math.Max(entry.Enemies, row.EnemyUnitCount), Math.Max(entry.Urban, row.UrbanCells), entry.Actions);
        }

        return [.. order.Select(key =>
        {
            var entry = byKey[key];
            string actions = string.Join(", ", entry.Actions.OrderBy(ActionRank).ThenBy(name => name, StringComparer.Ordinal));
            return new OptionTableRow { Bucket = entry.Bucket, UnitId = entry.First.UnitId, Actions = actions, Target = entry.First.Target, Distance = entry.First.Distance, EnemySummary = entry.Enemy, Features = entry.Features, EnemyUnitCount = entry.Enemies, UrbanCells = entry.Urban };
        })];
    }

    /// <summary>Picks the more informative of two cell texts.</summary>
    /// <remarks>
    /// <para>Purpose: When two rows for the same hex disagree, a dash means nothing is known, so the other text wins, and otherwise the longer text wins.</para>
    /// <para>When to use: By <see cref="Merge"/> for the enemy and feature texts.</para>
    /// <para>Expected outcome: One of the two texts. The left text wins a tie.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The text kept so far.</param>
    /// <param name="right">The text of the new row.</param>
    private static string Preferred(string left, string right)
    {
        if (left == ActionIndex.Dash)
        {
            return right;
        }

        if (right == ActionIndex.Dash)
        {
            return left;
        }

        return right.Length > left.Length ? right : left;
    }

    /// <summary>Ranks an action name for listing in a merged row.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the order of the actions that one row names: approach and advance, ferry, move or melee, ranged attack, air strike, air drop.</para>
    /// <para>When to use: By <see cref="Merge"/> when it joins a row's actions.</para>
    /// <para>Expected outcome: A small number for a known action, or <see cref="ActionOrderFallback"/> for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The action name.</param>
    private static int ActionRank(string action) => action switch
    {
        Approach or Advance => 0,
        Ferry => 1,
        MoveMelee => 2,
        Ranged => 3,
        AirStrike => 4,
        AirDrop => 5,
        _ => ActionOrderFallback,
    };
}
