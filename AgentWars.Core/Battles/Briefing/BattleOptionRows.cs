using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Collects the rows of Best Options This Turn for a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>collectAggregatedPossibleActionRows</c> for a battle and the this-turn table: for each sub-unit the moves worth listing, the shots at enemy cells, the strikes and the drops, merged by unit and target.</para>
/// <para>When to use: Once for each battle consultation, before the operational map, which shows every target cell.</para>
/// <para>Expected outcome: The merged rows, in the order the strategic table builder reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleOptionRows
{
    /// <summary>The most unit IDs the approach text names.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>APPROACH_TARGET_UNITS_LISTED</c>.</para>
    /// <para>When to use: By <see cref="NearestEnemies"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ApproachUnitsListed = 3;

    /// <summary>The distance written for a pair of cells with none.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks an unmeasurable pair last.</para>
    /// <para>When to use: By <see cref="Append"/>.</para>
    /// <para>Expected outcome: 999.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Unmeasurable = 999;

    /// <summary>The seat's view of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Where the sub-units and the battle's rules are read.</para>
    /// <para>When to use: By every step.</para>
    /// <para>Expected outcome: The view given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BattleView _view;

    /// <summary>The cells that hold an enemy sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>humanOccupiedH3</c>, which every this-turn filter keeps.</para>
    /// <para>When to use: By the filters.</para>
    /// <para>Expected outcome: A set of cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<HexCell> _enemyCells;

    /// <summary>The cells that hold an own sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>friendlyOccupiedH3</c>.</para>
    /// <para>When to use: By the filters and the approach.</para>
    /// <para>Expected outcome: A set of cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<HexCell> _friendCells;

    /// <summary>The enemy sub-units by cell.</summary>
    /// <remarks>
    /// <para>Purpose: Names the units a row targets.</para>
    /// <para>When to use: By <see cref="Append"/> and <see cref="NearestEnemies"/>.</para>
    /// <para>Expected outcome: The sub-units, by the cell they stand on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<HexCell, List<SubUnit>> _enemies = [];

    /// <summary>Whether the contested hex has no controller.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>enclosingController === null</c>, which makes an empty city worth a move.</para>
    /// <para>When to use: By the infrastructure filters.</para>
    /// <para>Expected outcome: True when no side controls the battle's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly bool _uncontrolled;

    /// <summary>Starts a collection for one view.</summary>
    /// <remarks>
    /// <para>Purpose: Indexes the cells of both sides once.</para>
    /// <para>When to use: By <see cref="Collect"/>.</para>
    /// <para>Expected outcome: A collector with its sets filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    private BattleOptionRows(BattleView view)
    {
        _view = view;
        _enemyCells = [];
        _friendCells = [];
        foreach (BattleViewUnit unit in view.Units)
        {
            if (unit.Unit.Owner == view.Own)
            {
                _friendCells.Add(unit.Cell);
                continue;
            }

            _enemyCells.Add(unit.Cell);
            if (!_enemies.TryGetValue(unit.Cell, out List<SubUnit>? list))
            {
                list = [];
                _enemies[unit.Cell] = list;
            }

            list.Add(unit.Unit);
        }

        _uncontrolled = !view.Context.State.Control.ContainsKey(view.Battle.Hex);
    }

    /// <summary>Collects the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Walks the seat's sub-units in ID order and lists what each could do this beat.</para>
    /// <para>When to use: By the battle briefing.</para>
    /// <para>Expected outcome: The merged rows, or an empty array when no unit has an option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    public static ImmutableArray<OptionTableRow> Collect(BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Collecting the best options of {0} in battle {1}", view.Seat, view.Battle.Id);
        var collector = new BattleOptionRows(view);
        List<RawOptionRow> rows = [];
        foreach (SubUnit unit in view.Battle.SubUnits.Where(unit => unit.Owner == view.Own && unit.Type != UnitType.Missile).OrderBy(unit => unit.Id))
        {
            collector.AddUnit(rows, unit);
        }

        return rows.Count == 0 ? [] : OptionRows.Merge(OptionRows.OmitStrikingFerries(rows));
    }

    /// <summary>Tells the cells a row targets in the table's own words.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>enemyCell</c>: the enemy sub-units on a cell by type, in type order.</para>
    /// <para>When to use: By <see cref="Append"/>.</para>
    /// <para>Expected outcome: Text such as <c>3 air, 5 infantry</c>, or a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private string EnemyText(HexCell cell) =>
        _enemies.TryGetValue(cell, out List<SubUnit>? atCell) && atCell.Count > 0
            ? string.Join(", ", atCell.GroupBy(unit => StoredText.Of(unit.Type)).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Count()} {group.Key}"))
            : ActionIndex.Dash;

    /// <summary>Adds the rows of one sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Moves or ferries first, then a strike or a drop for air, or a ranged attack for a unit that has one.</para>
    /// <para>When to use: By <see cref="Collect"/> for each unit.</para>
    /// <para>Expected outcome: Rows added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows so far.</param>
    /// <param name="unit">The sub-unit.</param>
    private void AddUnit(List<RawOptionRow> rows, SubUnit unit)
    {
        BattleContext context = _view.Context;
        string id = unit.Id.ToString();
        List<HexCell> legal = unit.Type == UnitType.Air
            ? [.. FerryAirportRules.LegalDestinations(_view.Battle, context.Cells, unit.Cell, unit.Owner)]
            : LegalDestinations.For(_view.Battle, context.Terrain, context.Cells, unit, context.FactsOf(unit));
        List<HexCell> moves = [.. legal.Where(cell => cell != unit.Cell)];
        string action = unit.Type == UnitType.Air ? OptionRows.Ferry : OptionRows.MoveMelee;
        string? enemyOverride = null;
        if (unit.Type != UnitType.Air)
        {
            MoveChoice choice = Choose(unit, moves);
            moves = choice.Hexes;
            action = choice.Action;
            enemyOverride = choice.EnemyOverride;
        }

        Append(rows, (id, unit.Cell), action, moves, enemyOverride, false);
        if (unit.Type == UnitType.Air)
        {
            AddAir(rows, unit);
        }
        else if (BattleRanges.HasRangedBaseline(unit.Type))
        {
            List<HexCell> shots = [.. RangedTargets.Legal(context, unit.Id).Where(cell => cell != unit.Cell && _enemyCells.Contains(cell))];
            Append(rows, (id, unit.Cell), OptionRows.Ranged, shots, null, false);
        }
    }

    /// <summary>Adds the strikes and the drops of an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with an intact airport at its base lists a strike on every enemy cell, and a drop where the rules allow one.</para>
    /// <para>When to use: By <see cref="AddUnit"/> for an air unit.</para>
    /// <para>Expected outcome: Rows added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows so far.</param>
    /// <param name="unit">The air unit.</param>
    private void AddAir(List<RawOptionRow> rows, SubUnit unit)
    {
        string id = unit.Id.ToString();
        if (StrikeChecks.BaseAirports(_view.Context, unit) > 0)
        {
            List<HexCell> strikes = [.. _view.Area.Cells.Where(cell => cell != unit.Cell && _enemyCells.Contains(cell))];
            Append(rows, (id, unit.Cell), OptionRows.AirStrike, strikes, null, true);
        }

        List<HexCell> drops = DropTargets(unit);
        Append(rows, (id, unit.Cell), OptionRows.AirDrop, drops, null, false);
    }

    /// <summary>Lists the cells an air unit may drop infantry on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>airDropTargetHexesForBriefing</c> for a battle: the unit needs infantry aboard, or free infantry on its cell unless its side leads the battle, and the target must be an enemy cell or an urban cell the contested hex's controller does not hold.</para>
    /// <para>When to use: By <see cref="AddAir"/>.</para>
    /// <para>Expected outcome: The cells, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The air unit.</param>
    private List<HexCell> DropTargets(SubUnit unit)
    {
        Battle battle = _view.Battle;
        bool aboard = battle.SubUnits.Any(row => row.Type == UnitType.Infantry && row.EmbarkedOn == unit.Id);
        bool sharing = unit.Owner != battle.Parties.Lead
            && battle.SubUnits.Any(row => row.Type == UnitType.Infantry && row.Owner == unit.Owner && row.Cell == unit.Cell && row.EmbarkedOn is null);
        if (!aboard && !sharing)
        {
            return [];
        }

        bool heldByOwner = _view.Context.State.Control.TryGetValue(battle.Hex, out Owner controller) && controller == unit.Owner;
        return [.. _view.Area.Cells.Where(cell => BattleAirDrops.TargetRefusal(_view.Context, unit.Owner, unit.Cell, cell) is null
            && (_enemyCells.Contains(cell) || Infrastructure(cell).Contains("urban", StringComparison.Ordinal) && !heldByOwner))];
    }

    /// <summary>Picks the moves worth listing for a ground or naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>applyInterestOrApproach</c> for a battle: enemy cells and empty cities in reach, else cells that close on the nearest enemy, else the cities alone.</para>
    /// <para>When to use: By <see cref="AddUnit"/>.</para>
    /// <para>Expected outcome: The cells, the action word and the text for the Target Units column when it is not the enemy summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="legal">The cells it may enter, without its own.</param>
    private MoveChoice Choose(SubUnit unit, List<HexCell> legal)
    {
        List<HexCell> interest = [.. legal.Where(KeepsMove)];
        if (interest.Any(_enemyCells.Contains))
        {
            return new MoveChoice(interest, OptionRows.MoveMelee, null);
        }

        HashSet<HexCell> occupied = [.. _enemyCells, .. _friendCells];
        List<HexCell> approach = InterestFilters.Closing(unit.Cell, legal.Where(cell => !occupied.Contains(cell)), _enemyCells);
        return approach.Count > 0
            ? new MoveChoice(approach, OptionRows.Approach, NearestEnemies(unit.Cell))
            : new MoveChoice(interest, OptionRows.MoveMelee, null);
    }

    /// <summary>Tells whether a move to a cell is worth listing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>keepsTacticalBestOptionsThisTurnHex</c>: an enemy cell, or an uncontrolled hex's infrastructure that no own unit holds.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: True for a cell worth a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private bool KeepsMove(HexCell cell)
    {
        Battle battle = _view.Battle;
        bool infrastructure = battle.Urban.Contains(cell) || battle.Seaports.Contains(cell) || !battle.Rubble.Contains(cell) && (battle.Airports.Contains(cell) || battle.Urban.Contains(cell) || battle.Seaports.Contains(cell));
        return _enemyCells.Contains(cell) || _uncontrolled && infrastructure && !_friendCells.Contains(cell);
    }

    /// <summary>Names the enemy units nearest to a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The Target Units text of an approach row: the nearest enemy sub-units by ID, three at most and a count of the rest.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: The IDs, or a dash when no enemy has a measurable distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell the unit stands on.</param>
    private string NearestEnemies(HexCell from)
    {
        int? best = null;
        List<SubUnitId> ids = [];
        foreach ((HexCell cell, List<SubUnit> units) in _enemies)
        {
            if (HexRange.Distance(from, cell) is not { } distance)
            {
                continue;
            }

            if (best is null || distance < best)
            {
                best = distance;
                ids = [.. units.Select(unit => unit.Id)];
            }
            else if (distance == best)
            {
                ids.AddRange(units.Select(unit => unit.Id));
            }
        }

        if (best is null || ids.Count == 0)
        {
            return ActionIndex.Dash;
        }

        List<SubUnitId> listed = [.. ids.Distinct().Order()];
        string shown = string.Join(", ", listed.Take(ApproachUnitsListed));
        return listed.Count > ApproachUnitsListed ? $"{shown} +{listed.Count - ApproachUnitsListed} more" : shown;
    }

    /// <summary>Describes the infrastructure of a cell for the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>describeTacticalBestOptionsInfrastructure</c>: rubble hides everything, and the rest is urban, seaport and airport in that order.</para>
    /// <para>When to use: By <see cref="Append"/>, and the drop test for the urban part.</para>
    /// <para>Expected outcome: Text such as <c>urban, seaport</c>, or a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private string Infrastructure(HexCell cell)
    {
        Battle battle = _view.Battle;
        if (battle.Rubble.Contains(cell))
        {
            return ActionIndex.Dash;
        }

        List<string> parts = [];
        if (battle.Urban.Contains(cell))
        {
            parts.Add("urban");
        }

        if (battle.Seaports.Contains(cell))
        {
            parts.Add("seaport");
        }

        if (battle.Airports.Contains(cell))
        {
            parts.Add("airport");
        }

        return parts.Count > 0 ? string.Join(", ", parts) : ActionIndex.Dash;
    }

    /// <summary>Appends one row for each cell of an action.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>appendRowsForLegalHexes</c>. A battle has no enemy homeland, so every cell sits in the one bucket, in the order of its location.</para>
    /// <para>When to use: By <see cref="AddUnit"/> and <see cref="AddAir"/>.</para>
    /// <para>Expected outcome: Rows added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows so far.</param>
    /// <param name="origin">The unit's ID and the cell it stands on.</param>
    /// <param name="action">The action word.</param>
    /// <param name="cells">The target cells.</param>
    /// <param name="enemyOverride">Text for the Target Units column in place of the enemy summary, or null.</param>
    /// <param name="strike">Whether the row is an air strike, which writes the strike kinds and counts no urban cell, as the reference reads the strategic map for it.</param>
    private void Append(List<RawOptionRow> rows, (string Id, HexCell Cell) origin, string action, List<HexCell> cells, string? enemyOverride, bool strike)
    {
        if (cells.Count == 0)
        {
            return;
        }

        (_, _, List<HexCell> other) = HexPartition.Split(cells, []);
        foreach (HexCell cell in HexPartition.SortByLocation(other))
        {
            rows.Add(new RawOptionRow
            {
                Bucket = OptionBucket.Other,
                UnitId = origin.Id,
                Action = action,
                Target = cell,
                Distance = HexRange.Distance(origin.Cell, cell) ?? Unmeasurable,
                EnemySummary = enemyOverride ?? EnemyText(cell),
                Features = strike ? "strike: enemy units" : Infrastructure(cell),
                EnemyUnitCount = _enemies.TryGetValue(cell, out List<SubUnit>? atCell) ? atCell.Count : 0,
                UrbanCells = !strike && Infrastructure(cell).Contains("urban", StringComparison.Ordinal) ? 1 : 0,
            });
        }
    }
}
