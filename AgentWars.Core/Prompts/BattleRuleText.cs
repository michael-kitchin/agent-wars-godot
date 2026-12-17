using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Logging;
using AgentWars.Core.Storage;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>The rule text of a tactical battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical branches of <c>gameRuleText.ts</c>, <c>gameRuleAirText.ts</c>, <c>gameRuleMissileText.ts</c> and <c>gameRuleFortificationText.ts</c>. A battle counts in beats and cells, moves by points and fires under battle range.</para>
/// <para>When to use: By the rules tool and the system prompt of a battle consultation.</para>
/// <para>Expected outcome: Text that equals the reference's, character for character.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRuleText
{
    /// <summary>The unit types the combat line may name, in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>ALL_BUILD_UNIT_TYPES</c>.</para>
    /// <para>When to use: By <see cref="CombatStatsLine"/>.</para>
    /// <para>Expected outcome: Infantry, armor, naval, air and missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] BuildTypes = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>The sentence that explains armor's terrain bonus entry.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>TERRAIN_BONUS_MOVEMENT_PROMPT_SENTENCE</c>.</para>
    /// <para>When to use: In the terrain bonus rule.</para>
    /// <para>Expected outcome: One sentence group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TerrainBonusEntry =
        "Terrain bonus movement: an armor unit may enter one cell of its birth terrain kind that it otherwise could not "
        + "enter, unless that kind is water, and a naval unit born on wetlands may enter one wetlands cell the same way. "
        + "That entry uses the rest of the beat and the unit stops there; the next beat it may continue normally or make "
        + "another such entry. Routes, distances, and beat estimates use these entries only when they arrive in fewer beats. "
        + "Roads, rails, urban cells, rubble, and seaport rules are unchanged, so a road or rail through blocked terrain "
        + "still allows several cells per beat.";

    /// <summary>The fortification rule of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how fortified cells hold units and absorb hits.</para>
    /// <para>When to use: By <see cref="Fortification"/>.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FortificationRule =
        "Fortified cells (F for yours, f for the enemy's) belong to the controller of their hex, and enemy units cannot enter them. Inside the battle hex, each fortified cell absorbs one hit aimed at its owner's units on that cell, and fire at it removes the fortification first.";

    /// <summary>Writes the combat line of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildCombatStatsLine</c> in its tactical form: the reach clause uses the battle's ranged ranges and an air unit strikes anywhere.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: The line. When types are named only those are listed, and missiles never are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAirUnits">Whether air units may be listed when no types are named</param>
    /// <param name="typesPresent">The types that stand in the battle, or empty for all</param>
    public static string CombatStatsLine(bool hasAirUnits, IReadOnlyCollection<UnitType> typesPresent)
    {
        ArgumentNullException.ThrowIfNull(typesPresent);
        GameLog.Trace("Writing the battle combat stats line, air {0}", hasAirUnits);
        IEnumerable<UnitType> unrestricted = BuildTypes.Where(type => hasAirUnits || type != UnitType.Air);
        List<UnitType> narrowed = typesPresent.Count > 0 ? [.. BuildTypes.Where(typesPresent.Contains)] : [.. unrestricted];
        IEnumerable<string> parts = (narrowed.Count > 0 ? narrowed : [.. unrestricted])
            .Where(type => type != UnitType.Missile)
            .Select(type => $"{StoredText.Of(type)}: {CombatValues.Attack(type)} attack / {CombatValues.Defense(type)} defense{ReachClause(type)}");
        return $"Combat: d{CombatValues.DieSides} per shot — an attack hits on a roll at or below its attack value and a defensive melee roll hits at or below its defense value, after the changes below. "
            + $"Penalties and cover never lower an attack value below {CombatValues.MinAttack} before bonuses, and no value exceeds {CombatValues.MaxHit}. {string.Join("; ", parts)}.";
    }

    /// <summary>Writes the order a beat resolves in.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tactical form of <c>buildResolutionOrderRule</c>: no missile launches and no production step.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string ResolutionOrder()
    {
        GameLog.Trace("Writing the battle resolution order rule");
        return "This beat resolves as embark, then air strikes, then air drops, then ranged fire, then movement, then ferry, then cargo sync, then melee, with no production step.";
    }

    /// <summary>Writes what entering a road, rail, urban or rubble cell costs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalLandEnterCostRule</c>.</para>
    /// <para>When to use: By <see cref="MovementBudget"/>.</para>
    /// <para>Expected outcome: Four sentences group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string LandEnterCost()
    {
        GameLog.Trace("Writing the battle enter cost rule");
        return $"Entering an intact road cell costs 1/{ReferenceNumbers.ToText(RoadRailLinks.RoadMultiplier)} point and an intact rail cell costs 1/{ReferenceNumbers.ToText(RoadRailLinks.RailMultiplier)} point, for every terrain, for infantry and armor. "
            + "That cell may be entered from a neighbor that is not on the line, including terrain the unit could not otherwise enter, and a blocked line cell may be left only onto terrain the unit can enter without a line or onto another intact line cell. "
            + "Entering an urban cell with no road or rail costs 1. "
            + "Rubble with no road or rail costs 2. Rubble on a road or rail costs 1 where the unit could already enter, and does not open blocked terrain.";
    }

    /// <summary>Writes the point budgets of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tactical form of <c>buildMovementBudgetRule</c>.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string MovementBudget()
    {
        GameLog.Trace("Writing the battle movement budget rule");
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Clear of weather, the point budget is {BattleRanges.Movement(UnitType.Infantry)} points for infantry, {BattleRanges.Movement(UnitType.Armor)} for armor, {BattleRanges.Movement(UnitType.Naval)} for naval, and air does not march. ")
            + "Infantry or armor whose current cell is urban or rubble has a 1-point budget this beat, not the type baseline. "
            + "Armor in forest is penalised to the infantry baseline. "
            + $"{LandEnterCost()} "
            + "A non-air unit always retains at least one point. "
            + "A destination beyond this beat's budget is clamped to the first reachable leg rather than rejected; when the planner cannot use the destination at all but a neighbouring footprint cell still closes on it, the engine may take that single step instead. "
            + "When that shortened step is not the ordered cell and the sub-unit can already shoot an enemy from its current cell, the move is dropped and the sub-unit stays there, unless the shortened step enters a cell that holds an enemy.";
    }

    /// <summary>Writes the ranged reach rule of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tactical form of <c>buildRangedReachRule</c>.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: One paragraph, with the mountain sentences when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="includeMountainLineOfSight">Whether to add the mountain sentences</param>
    public static string RangedReach(bool includeMountainLineOfSight)
    {
        GameLog.Trace("Writing the battle ranged reach rule, mountain {0}", includeMountainLineOfSight);
        string mountain = includeMountainLineOfSight
            ? "A mountain cell between the shooter and the target blocks armor and naval shots. The cell the shooter stands on and the target cell do not. Infantry is exempt. Air strikes and ferry are not blocked by mountains. "
            : string.Empty;
        return string.Create(CultureInfo.InvariantCulture, $"Infantry and armor fire at their tactical baselines (infantry {BattleRanges.Ranged(UnitType.Infantry)}, armor {BattleRanges.Ranged(UnitType.Armor)}); ")
            + "forest, urban, or rubble on the attacker's cell caps infantry and armor to range 1. "
            + mountain
            + "Close to melee when out of range.";
    }

    /// <summary>Writes the naval clause of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildNavalClause</c> for a beat. The reference keeps the strategic range of 2 here.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: The clause with its leading space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string NavalClause()
    {
        GameLog.Trace("Writing the battle naval clause");
        int range = CombatValues.WeaponRange(UnitType.Naval);
        return string.Create(
            CultureInfo.InvariantCulture,
            $" Naval units fire on land targets within {range} cells (range {range}). Add ranged_attack when a naval unit is within {range} cells of an enemy at beat start. {GameRuleText.NavalMovementRule} To engage a land target, move to the nearest water or coastal cell within range.");
    }

    /// <summary>Writes the origin and terrain bonus rule of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildOriginBonusRule</c> in its tactical form, where the terrain bonus also applies.</para>
    /// <para>When to use: By the battle rules.</para>
    /// <para>Expected outcome: Null when neither bonus is on, otherwise one paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the prompt</param>
    public static string? OriginBonus(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Trace("Writing the battle origin bonus rule");
        bool origin = gates.Bonuses.Origin != BonusLevel.Off;
        bool terrain = gates.Bonuses.Terrain != BonusLevel.Off;
        if (!origin && !terrain)
        {
            return null;
        }

        int originAmount = Amount(gates.Bonuses.Origin);
        int terrainAmount = Amount(gates.Bonuses.Terrain);
        List<string> parts = [];
        if (origin)
        {
            parts.Add($"Origin bonus is on: a unit on a cell in the area where it was built {RollClause(originAmount)}. That area is its birth country in a global game and its origin area in a regional game.");
        }

        if (terrain)
        {
            string entry = gates.IncludeArmorTerrainEntry ? $" {TerrainBonusEntry}" : string.Empty;
            parts.Add($"Terrain bonus is on: a unit on a cell whose terrain kind matches its birth terrain kind {RollClause(terrainAmount)}; urban and rubble do not change a cell's terrain kind.{entry}");
        }

        if (origin && terrain)
        {
            parts.Add($"The two bonuses do not stack; the most is +{Math.Max(originAmount, terrainAmount)}.");
        }

        if (gates.HasAirUnits)
        {
            parts.Add("An air unit qualifies by the cell of its base, whatever it strikes.");
        }

        parts.Add("Casualty order still uses the printed defense values.");
        return string.Join(' ', parts);
    }

    /// <summary>Writes the air rule of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tactical branch of <c>buildAirEmploymentRule</c>.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: Empty when no air unit is present, otherwise one paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the prompt</param>
    public static string Air(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Trace("Writing the battle air rule, has air {0}", gates.HasAirUnits);
        return gates.HasAirUnits
            ? string.Create(CultureInfo.InvariantCulture, $"An air unit strikes and drops anywhere in the battle footprint and ferries one hop between intact airport cells. An air sub-unit carries up to {OptionCopyText.AirliftInfantryCapacity} infantry sub-units, and a drop lands all of them. A drop onto a cell fortified by the other side is illegal. A drop onto an enemy cell is fought in melee if both remain.")
            : string.Empty;
    }

    /// <summary>Writes the missile rule of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tactical branch of <c>buildMissileEmploymentRule</c>: a missile sub-unit never moves or fires.</para>
    /// <para>When to use: By the rules tool and the battle rules.</para>
    /// <para>Expected outcome: Empty when no missile is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the prompt</param>
    public static string Missile(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Trace("Writing the battle missile rule, has missiles {0}", gates.HasMissileUnits);
        return gates.HasMissileUnits ? "Missile sub-units never move or fire." : string.Empty;
    }

    /// <summary>Writes the fortification rule of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tactical branch of <c>buildFortificationRule</c>.</para>
    /// <para>When to use: By the rules tool, which forces the rule on, and by the battle rules, which name it only when a cell is fortified.</para>
    /// <para>Expected outcome: The rule, or null when it is not wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="forced">True to write the rule whatever the battle holds</param>
    /// <param name="hasFortifiedCells">Whether a cell of the battle is fortified</param>
    public static string? Fortification(bool forced, bool hasFortifiedCells)
    {
        GameLog.Trace("Writing the battle fortification rule, forced {0}", forced);
        return forced || hasFortifiedCells ? FortificationRule : null;
    }

    /// <summary>Writes the reach clause of one type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatReachClause</c> in its tactical form.</para>
    /// <para>When to use: By <see cref="CombatStatsLine"/>.</para>
    /// <para>Expected outcome: The strike clause for air, a range, or melee only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type</param>
    private static string ReachClause(UnitType type)
    {
        if (type == UnitType.Air)
        {
            return ", strike anywhere in the battle";
        }

        int reach = BattleRanges.Ranged(type);
        return reach >= 1 ? $", range {reach}" : ", melee only";
    }

    /// <summary>Writes what a bonus adds to a roll.</summary>
    /// <remarks>
    /// <para>Purpose: Both bonus sentences share the clause.</para>
    /// <para>When to use: By <see cref="OriginBonus"/>.</para>
    /// <para>Expected outcome: The clause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="amount">The bonus amount</param>
    private static string RollClause(int amount) => $"adds {amount.ToString(CultureInfo.InvariantCulture)} to every attack or defense value it rolls there";

    /// <summary>Gives the hit bonus of a bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Low gives 2 and high gives 4.</para>
    /// <para>When to use: For an active level.</para>
    /// <para>Expected outcome: The amount.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level</param>
    private static int Amount(BonusLevel level) => level == BonusLevel.High ? 4 : 2;
}
