using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The movement points of a sub-unit in one beat, and the terrain bonus of a march.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>effectiveTacticalMovementPointBudgetForMarchLeg</c> (<c>tacticalTerrainCombatModifiers.ts</c>), <c>tacticalWeatherMovementBudget</c> and <c>src/shared/terrainBonusMarch.ts</c>.</para>
/// <para>When to use: When a march is checked, planned or listed for a sub-unit.</para>
/// <para>Expected outcome: Pure functions of the battle, the terrain and the mover.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarchBudgets
{
    /// <summary>Gives the cell that a sub-unit's terrain is read from.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMovementTerrainAnchorH3</c>: an embarked land unit reads its carrier's cell.</para>
    /// <para>When to use: By the budget and by the ranged-fire checks.</para>
    /// <para>Expected outcome: The carrier's cell when the unit is a land unit on a naval sub-unit, else its own cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="all">Every sub-unit of the battle.</param>
    public static Geometry.HexCell Anchor(SubUnit unit, IReadOnlyList<SubUnit> all)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(all);
        if (unit.EmbarkedOn is { } carrier && EnterCosts.IsLand(unit.Type))
        {
            SubUnit? naval = all.FirstOrDefault(other => other.Id == carrier && other.Type == UnitType.Naval);
            if (naval is not null)
            {
                return naval.Cell;
            }
        }

        return unit.Cell;
    }

    /// <summary>Gives the movement points a sub-unit has for a march leg.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>effectiveTacticalMovementPointBudgetForMarchLeg</c>. A land unit on an urban or rubble cell has 1, armor in forest has the infantry budget, every unit except air and missiles has at least 1, and weather may cap a slowed unit.</para>
    /// <para>When to use: At the start of each march check or search.</para>
    /// <para>Expected outcome: A whole number, 0 only for air and missiles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="all">Every sub-unit of the battle.</param>
    /// <param name="moveType">The type the unit marches as.</param>
    /// <param name="tags">The unit's weather tags.</param>
    public static int Effective(Battle battle, TacticalTerrain terrain, SubUnit unit, IReadOnlyList<SubUnit> all, UnitType moveType, ImmutableArray<WeatherState> tags)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(unit);
        GameLog.Trace("Reading the march budget of {0} in battle {1}", unit.Id, battle.Id);
        Geometry.HexCell anchor = Anchor(unit, all);
        int budget = BattleRanges.Movement(moveType);
        if (EnterCosts.IsLand(unit.Type))
        {
            if (terrain.Flags.Urban.Contains(anchor) || terrain.Flags.Rubble.Contains(anchor))
            {
                budget = 1;
            }
            else if (unit.Type == UnitType.Armor && terrain.CategoryAt(anchor) == TacticalMovementCategory.Forests)
            {
                budget = BattleRanges.Movement(UnitType.Infantry);
            }
        }

        if (budget == 0 && moveType != UnitType.Air && unit.Type != UnitType.Air && moveType != UnitType.Missile && unit.Type != UnitType.Missile)
        {
            return 1;
        }

        return WeatherBudget(unit.Type, budget, battle, tags);
    }

    /// <summary>Gives the terrain bonus category of a unit type born on a kind of ground.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>terrainBonusMarchCategoryFor</c>: a land unit may enter one cell of its birth ground that it otherwise could not, and a naval unit born on wetlands one wetlands cell. Water gives none.</para>
    /// <para>When to use: When the march context of a unit is built with the terrain bonus on.</para>
    /// <para>Expected outcome: The category, or null when the bonus is off, the birth ground is unknown or water, or the unit could enter that ground anyway.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enabled">Whether the terrain bonus is on.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="birth">The kind of ground the unit was born on, or null.</param>
    public static TacticalMovementCategory? TerrainBonusCategory(bool enabled, UnitType type, TerrainKind? birth)
    {
        if (!enabled || birth is not { } kind)
        {
            return null;
        }

        TacticalMovementCategory category = TacticalTerrain.CategoryOf(kind);
        if (category == TacticalMovementCategory.Water)
        {
            return null;
        }

        if (type == UnitType.Naval)
        {
            return category == TacticalMovementCategory.Wetlands ? category : null;
        }

        if (!EnterCosts.IsLand(type))
        {
            return null;
        }

        return double.IsFinite(EnterCosts.Of(type, category)) ? null : category;
    }

    /// <summary>Gives the terrain bonus category of a sub-unit for a march type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>terrainBonusMarchCategoryForMover</c>: the bonus applies only when the unit marches as its own type, so an embarked land unit has none.</para>
    /// <para>When to use: When the march context of a sub-unit is built.</para>
    /// <para>Expected outcome: As <see cref="TerrainBonusCategory"/>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="moveType">The type it marches as.</param>
    /// <param name="birth">The kind of ground the unit was born on, or null.</param>
    public static TacticalMovementCategory? TerrainBonusCategory(Battle battle, SubUnit unit, UnitType moveType, TerrainKind? birth)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(unit);
        return !battle.TerrainBonus || moveType != unit.Type ? null : TerrainBonusCategory(true, moveType, birth);
    }

    /// <summary>Applies the weather cap to a printed budget.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalWeatherMovementBudget</c>: a slowed unit keeps at most 2 points at Low and 1 at High, but never fewer than 1.</para>
    /// <para>When to use: By <see cref="Effective"/>.</para>
    /// <para>Expected outcome: The printed budget unless weather slows the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The sub-unit's own type.</param>
    /// <param name="printed">The budget before weather.</param>
    /// <param name="battle">The battle, which holds the weather.</param>
    /// <param name="tags">The unit's weather tags.</param>
    private static int WeatherBudget(UnitType type, int printed, Battle battle, ImmutableArray<WeatherState> tags)
    {
        if (battle.WeatherLevel == BonusLevel.Off || battle.Weather is not { } weather)
        {
            return printed;
        }

        ImmutableArray<WeatherState> own = tags.IsDefault ? [] : tags;
        if (!WeatherRules.Slows(type, weather, own, battle.WeatherLevel))
        {
            return printed;
        }

        int cap = battle.WeatherLevel == BonusLevel.High ? 1 : 2;
        return Math.Max(1, Math.Min(printed, cap));
    }
}
