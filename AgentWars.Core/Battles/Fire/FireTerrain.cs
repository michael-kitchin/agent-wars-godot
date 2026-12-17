using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The terrain rules of ranged fire in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalTerrainCombatModifiers.ts</c>: the range cap of infantry and armor on forest, urban or rubble cells, the mountain line of sight of air, armor and naval, and the test that joins range and line of sight into one legal direct shot. Roads and railways change nothing here.</para>
/// <para>When to use: By the order checks of ranged fire, the picking of targets, return fire and the briefing of a battle.</para>
/// <para>Expected outcome: Pure functions of the battle's terrain.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FireTerrain
{
    /// <summary>Tells whether a cell is urban or rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellIsUrbanOrRubble</c>; rubble is kept apart from urban, and either gives cover and caps range.</para>
    /// <para>When to use: Before a march budget or a ranged cap is read.</para>
    /// <para>Expected outcome: True when the cell is in either set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static bool IsUrbanOrRubble(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return terrain.Flags.Rubble.Contains(cell) || terrain.Flags.Urban.Contains(cell);
    }

    /// <summary>Tells whether a cell is a mountain for line of sight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellIsMountain</c>.</para>
    /// <para>When to use: When the cells of a line are scanned.</para>
    /// <para>Expected outcome: True for the mountain category.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static bool IsMountain(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return terrain.CategoryAt(cell) == TacticalMovementCategory.Mountains;
    }

    /// <summary>Tells whether a cell is forest class.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellIsForestClass</c>; urban and rubble flags do not count.</para>
    /// <para>When to use: For the forest branch of the ranged cap.</para>
    /// <para>Expected outcome: True for the forest category.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static bool IsForest(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return terrain.CategoryAt(cell) == TacticalMovementCategory.Forests;
    }

    /// <summary>Tells whether a cell reads as water on the tactical map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalBriefingLandWater</c>: a child cell of wetlands or coast stays land even when its strategic hex is ocean.</para>
    /// <para>When to use: When the briefing draws the land and water of a battle.</para>
    /// <para>Expected outcome: True only for the water kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static bool IsWater(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return terrain.KindAt(cell) == TerrainKind.Water;
    }

    /// <summary>Tells the largest ranged distance of a unit type that stands on a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>effectiveTacticalRangedMaxRangeForAttacker</c>: the printed range, except that infantry and armor on forest, urban or rubble reach one cell at most.</para>
    /// <para>When to use: When a ranged order or return fire is checked. The anchor is the carrier's cell for land aboard a ship.</para>
    /// <para>Expected outcome: A whole number; zero means the type cannot fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="type">The type of the shooter.</param>
    /// <param name="anchor">The cell whose terrain applies.</param>
    public static int MaxRange(TacticalTerrain terrain, UnitType type, HexCell anchor)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        int baseline = BattleRanges.Ranged(type);
        bool capped = EnterCosts.IsLand(type) && (IsUrbanOrRubble(terrain, anchor) || IsForest(terrain, anchor));
        return capped ? Math.Min(baseline, 1) : baseline;
    }

    /// <summary>Tells what a mountain on the line does to a shot.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMountainLosBlockedState</c>. Air, armor and naval are blocked by a mountain strictly between the cells, and by a line that cannot be traced; infantry are exempt. The line comes from the shared path search, which also covers pairs across a pentagon.</para>
    /// <para>When to use: When a ranged order is checked.</para>
    /// <para>Expected outcome: The state of the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="attacker">The shooter's cell.</param>
    /// <param name="target">The target's cell.</param>
    /// <param name="type">The type of the shooter.</param>
    public static LineOfSight MountainLine(TacticalTerrain terrain, HexCell attacker, HexCell target, UnitType type)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        GameLog.Trace("Tracing the line from {0} to {1}", attacker, target);
        if (type is not (UnitType.Air or UnitType.Armor or UnitType.Naval))
        {
            return new LineOfSight(false, false, false);
        }

        if (HexRange.Path(attacker, target) is not { } path)
        {
            return new LineOfSight(true, true, true);
        }

        for (int index = 1; index < path.Length - 1; index++)
        {
            if (IsMountain(terrain, path[index]))
            {
                return new LineOfSight(true, true, false);
            }
        }

        return new LineOfSight(true, false, false);
    }

    /// <summary>Tells whether a direct shot passes range and mountain line of sight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalRangedDirectFirePassesTerrainAndRange</c>; it ignores who stands on the target.</para>
    /// <para>When to use: When ranged orders, return fire and target lists are checked.</para>
    /// <para>Expected outcome: False for a target outside the battle's cells, out of range or behind a mountain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cells">The cells of the battle.</param>
    /// <param name="type">The type of the shooter.</param>
    /// <param name="anchor">The shooter's terrain anchor cell.</param>
    /// <param name="target">The target's cell.</param>
    public static bool DirectShotPasses(TacticalTerrain terrain, IReadOnlySet<HexCell> cells, UnitType type, HexCell anchor, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(cells);
        if (!cells.Contains(target))
        {
            return false;
        }

        int range = MaxRange(terrain, type, anchor);
        return range >= 1 && HexRange.IsWithin(anchor, target, range) && !MountainLine(terrain, anchor, target, type).Blocked;
    }
}
