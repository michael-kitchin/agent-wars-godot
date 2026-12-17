using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The movement points a unit pays to enter a battle cell, and the cells it may stand on.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalTerrainMovement.ts</c> (combat rules 12.4): the enter cost of each terrain category, and whether a land or naval unit may be on a cell without a carrier.</para>
/// <para>When to use: By the march cost, the planner, the order checks and placement.</para>
/// <para>Expected outcome: Pure functions. Infinity means the unit cannot enter.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EnterCosts
{
    /// <summary>Tells whether a unit type marches over land.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isLandUnitType</c>.</para>
    /// <para>When to use: Wherever infantry and armor are treated alike.</para>
    /// <para>Expected outcome: True for infantry and armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static bool IsLand(UnitType type) => type is UnitType.Infantry or UnitType.Armor;

    /// <summary>Gives the movement points a unit pays to enter a cell of a category.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalEnterHexMovementCost</c>. Infantry pays 1 on open ground, 2 in forest and mountains, and cannot enter water. Armor pays 1 on plains and desert, 2 in forest and on the coast, and cannot enter mountains, wetlands, arctic or water. Naval pays 1 on water and coast only.</para>
    /// <para>When to use: When a march step is priced.</para>
    /// <para>Expected outcome: A positive number, or <see cref="double.PositiveInfinity"/>. Air and missile units always give infinity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type that moves.</param>
    /// <param name="category">The cell's movement category.</param>
    public static double Of(UnitType type, TacticalMovementCategory category) => type switch
    {
        UnitType.Infantry => category switch
        {
            TacticalMovementCategory.Forests or TacticalMovementCategory.Mountains => 2,
            TacticalMovementCategory.Water => double.PositiveInfinity,
            _ => 1,
        },
        UnitType.Armor => category switch
        {
            TacticalMovementCategory.Forests or TacticalMovementCategory.Coastal => 2,
            TacticalMovementCategory.Mountains or TacticalMovementCategory.Wetlands or TacticalMovementCategory.Arctic or TacticalMovementCategory.Water => double.PositiveInfinity,
            _ => 1,
        },
        UnitType.Naval => category is TacticalMovementCategory.Water or TacticalMovementCategory.Coastal ? 1 : double.PositiveInfinity,
        _ => double.PositiveInfinity,
    };

    /// <summary>Tells whether a land unit may stand on a cell with no carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalLandUnitMayOccupyCellWithoutTransport</c>. Urban and rubble cells always allow it, and any other cell does when the unit's enter cost for it is finite.</para>
    /// <para>When to use: By the march rules that treat blocked ground specially.</para>
    /// <para>Expected outcome: False for a unit that is not infantry or armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="terrain">The battle's terrain.</param>
    public static bool MayOccupyWithoutTransport(UnitType type, HexCell cell, TacticalTerrain terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        GameLog.Trace("Checking whether {0} may stand on {1} without a carrier", type, cell);
        if (!IsLand(type))
        {
            return false;
        }

        return terrain.Flags.Urban.Contains(cell) || terrain.Flags.Rubble.Contains(cell) || double.IsFinite(Of(type, terrain.CategoryAt(cell)));
    }

    /// <summary>Tells whether a land unit is kept off a cell unless a line leads onto it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>landTerrainBlocksWithoutTransport</c>.</para>
    /// <para>When to use: By the land march cost and the relaxation rule.</para>
    /// <para>Expected outcome: False for a unit that is not infantry or armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static bool BlocksWithoutTransport(UnitType type, TacticalTerrain terrain, HexCell cell) =>
        IsLand(type) && !MayOccupyWithoutTransport(type, cell, terrain);

    /// <summary>Tells whether a naval unit may sail into a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isNavalTacticalCellNavigable</c>: a seaport, water or coast.</para>
    /// <para>When to use: By the naval step cost and the ferry checks.</para>
    /// <para>Expected outcome: True for a seaport cell, or when the cell's kind is water or coastal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static bool NavalNavigable(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return terrain.Flags.Seaports.Contains(cell) || WaterOrCoastal(terrain.KindAt(cell));
    }

    /// <summary>Tells whether a kind is water or coast for naval routing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>nativeTacticalTerrainKindIsWaterOrCoastalForNavalRouting</c>.</para>
    /// <para>When to use: By <see cref="NavalNavigable"/> and the seaport-to-seaport rule.</para>
    /// <para>Expected outcome: True for water and coastal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static bool WaterOrCoastal(TerrainKind kind) => kind is TerrainKind.Water or TerrainKind.Coastal;

    /// <summary>Gives the unit type that a unit marches as.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMovementUnitTypeForPathfinding</c>: a land unit that is embarked moves as a naval unit.</para>
    /// <para>When to use: When a march is checked or planned for a sub-unit.</para>
    /// <para>Expected outcome: The unit's own type, or naval for an embarked land unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    public static UnitType MovesAs(SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.Type != UnitType.Air && IsLand(unit.Type) && unit.EmbarkedOn is not null ? UnitType.Naval : unit.Type;
    }
}
