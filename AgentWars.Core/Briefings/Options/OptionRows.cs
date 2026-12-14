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

    private const int Unmeasurable = 999;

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

    private static ImmutableArray<HexCell> FerryDestinations(ActionIndex index, CommanderView view, MatchUnit unit, HashSet<HexCell> held)
    {
        if (!index.AirBaseIntact(unit.Cell))
        {
            return [];
        }

        return [.. FerryRoutes.Reachable(view.Map, view.State, unit, held).Where(cell => cell != unit.Cell && held.Contains(cell))];
    }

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

    private static bool CanListDrop(ActionIndex index, MatchUnit air)
    {
        Owner own = Owner.Of(index.Seat);
        return index.View.Units.Any(unit => unit.Type == UnitType.Infantry && unit.Owner == own && (unit.Carrier == air.Id || unit.Carrier is null && unit.Cell == air.Cell));
    }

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
                rows.Add(new RawOptionRow(
                    bucket,
                    id,
                    action,
                    cell,
                    HexLines.Distance(origin, cell) ?? Unmeasurable,
                    enemyOverride ?? index.EnemyText(cell),
                    strike ? index.StrikeFeatures(cell) : index.Features(cell),
                    index.EnemyUnitsByHex.TryGetValue(cell, out List<IndexedUnit>? enemies) ? enemies.Count : 0,
                    index.Infra(cell).Urban));
            }
        }
    }

    private static List<RawOptionRow> OmitStrikingFerries(List<RawOptionRow> rows)
    {
        HashSet<string> striking = [.. rows.Where(row => row.Action == AirStrike).Select(row => row.UnitId)];
        return striking.Count == 0 ? rows : [.. rows.Where(row => !(row.Action == Ferry && striking.Contains(row.UnitId)))];
    }

    private static ImmutableArray<OptionTableRow> Merge(List<RawOptionRow> rows)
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
            return new OptionTableRow(entry.Bucket, entry.First.UnitId, actions, entry.First.Target, entry.First.Distance, entry.Enemy, entry.Features, entry.Enemies, entry.Urban);
        })];
    }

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
