using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>How a cell's ground changes the movement of a unit type, as the terrain tooltip tells it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>movementEffectSymbolForUnit</c> and <c>tacticalCellBlocksEntry</c>. The symbol <c>x</c> is a block, <c>-</c> a slow step and <c>+</c> a fast one. Air drops and the march preview use the block.</para>
/// <para>When to use: By the drop checks, the legal destinations and the tool texts that say a cell cannot be entered.</para>
/// <para>Expected outcome: Pure functions of the cell's flags.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MovementEffects
{
    /// <summary>The facts of one cell that decide its movement effect.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>TerrainEffectsInput</c> without its parent terrain texts, which the port's typed kinds make unnecessary.</para>
    /// <para>When to use: Build it with <see cref="InputOf"/> for a battle cell.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Kind">The cell's terrain kind.</param>
    /// <param name="IsUrban">Whether the cell is urban.</param>
    /// <param name="IsRubble">Whether the cell is rubble.</param>
    /// <param name="IsSeaport">Whether the cell is a seaport.</param>
    /// <param name="HasRoad">Whether any side of the cell carries a road.</param>
    /// <param name="HasRail">Whether any side of the cell carries a railway.</param>
    public sealed record CellInput(TerrainKind Kind, bool IsUrban, bool IsRubble, bool IsSeaport, bool HasRoad, bool HasRail);

    /// <summary>What a cell does to a unit type's movement.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>x</c>, <c>-</c> and <c>+</c> symbols, with none for no effect.</para>
    /// <para>When to use: Read from <see cref="Symbol"/>.</para>
    /// <para>Expected outcome: One effect for each unit type and cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public enum Effect
    {
        /// <summary>The cell changes nothing.</summary>
        /// <remarks>
        /// <para>Purpose: A plain step.</para>
        /// <para>When to use: Read from a symbol.</para>
        /// <para>Expected outcome: No mark.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        None,

        /// <summary>The unit cannot enter.</summary>
        /// <remarks>
        /// <para>Purpose: The reference's <c>x</c>.</para>
        /// <para>When to use: Read from a symbol.</para>
        /// <para>Expected outcome: The march and the drop refuse the cell.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        Blocked,

        /// <summary>The step costs more.</summary>
        /// <remarks>
        /// <para>Purpose: The reference's <c>-</c>.</para>
        /// <para>When to use: Read from a symbol.</para>
        /// <para>Expected outcome: A mark in the tooltip.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        Slow,

        /// <summary>A road or railway speeds the step.</summary>
        /// <remarks>
        /// <para>Purpose: The reference's <c>+</c>.</para>
        /// <para>When to use: Read from a symbol.</para>
        /// <para>Expected outcome: A mark in the tooltip.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        Fast,
    }

    /// <summary>Reads the movement facts of a battle cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>terrainEffectsInputForBattleCell</c>.</para>
    /// <para>When to use: Before <see cref="Symbol"/> or <see cref="Blocks"/>.</para>
    /// <para>Expected outcome: The kind, the flags and whether any side has a road or railway.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static CellInput InputOf(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        terrain.Lines.TryGetValue(cell, out TransportMasks? masks);
        return new CellInput(terrain.KindAt(cell), terrain.Flags.Urban.Contains(cell), terrain.Flags.Rubble.Contains(cell), terrain.Flags.Seaports.Contains(cell), masks?.Road.Contains(true) == true, masks?.Rail.Contains(true) == true);
    }

    /// <summary>Gives the movement effect of a cell for infantry, armor or naval.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>movementEffectSymbolForUnit</c>. A road or railway gives a fast step to land units unless the cell is rubble. Rubble and urban cells and expensive ground give a slow step, and ground the unit cannot enter gives a block, except that water is never a block for land units and land is never a block for naval units.</para>
    /// <para>When to use: By <see cref="Blocks"/> and the tooltip texts.</para>
    /// <para>Expected outcome: One effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">Infantry, armor or naval.</param>
    /// <param name="input">The cell's facts.</param>
    public static Effect Symbol(UnitType type, CellInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        TacticalMovementCategory category = TacticalTerrain.CategoryOf(input.Kind);
        bool land = EnterCosts.IsLand(type);
        if (!input.IsRubble && (input.HasRoad || input.HasRail) && land)
        {
            return Effect.Fast;
        }

        if (input.IsRubble && land)
        {
            if (double.IsInfinity(EnterCosts.Of(type, category)))
            {
                return Suppressed(type, category) ? Effect.None : Effect.Blocked;
            }

            return input.HasRoad || input.HasRail ? Effect.None : Effect.Slow;
        }

        if (input.IsUrban)
        {
            return land ? Effect.Slow : Effect.None;
        }

        double cost = EnterCosts.Of(type, category);
        if (double.IsInfinity(cost))
        {
            return Suppressed(type, category) ? Effect.None : Effect.Blocked;
        }

        return cost == 2 ? Effect.Slow : Effect.None;
    }

    /// <summary>Tells whether a cell blocks entry for a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellBlocksEntry</c>. A terrain bonus stop is never a block. A naval unit is blocked unless the cell is navigable, and a land unit when its effect is a block.</para>
    /// <para>When to use: By the drop checks and the march preview.</para>
    /// <para>Expected outcome: True when the unit cannot enter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">Infantry, armor or naval.</param>
    /// <param name="input">The cell's facts.</param>
    /// <param name="allowsTerrainBonusStop">Whether the unit may stop on this cell by the terrain bonus.</param>
    public static bool Blocks(UnitType type, CellInput input, bool allowsTerrainBonusStop)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (allowsTerrainBonusStop)
        {
            return false;
        }

        return type == UnitType.Naval ? !(input.IsSeaport || EnterCosts.WaterOrCoastal(input.Kind)) : Symbol(type, input) == Effect.Blocked;
    }

    /// <summary>Tells whether a block is left out of the tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>shouldSuppressMovementBlock</c>: naval units are not shown blocked on land, and land units are not shown blocked on water.</para>
    /// <para>When to use: By <see cref="Symbol"/> only.</para>
    /// <para>Expected outcome: True when no block is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="category">The cell's category.</param>
    private static bool Suppressed(UnitType type, TacticalMovementCategory category) =>
        type == UnitType.Naval ? category is not (TacticalMovementCategory.Water or TacticalMovementCategory.Coastal) : EnterCosts.IsLand(type) && category == TacticalMovementCategory.Water;
}
