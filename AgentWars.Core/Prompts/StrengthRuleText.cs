using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Service;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>The rules text of step losses and weather attrition.</summary>
/// <remarks>
/// <para>Purpose: Tells a commander what step losses change, with every number read from the rules that apply it.</para>
/// <para>When to use: Beside the casualty and weather rules of a prompt or a rules lookup.</para>
/// <para>Expected outcome: Null when the rule does not apply, so a match with step losses off reads as before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrengthRuleText
{
    /// <summary>The rule of step losses on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: Hits, who takes them, anti-air, repair and damaged units in battles.</para>
    /// <para>When to use: In the combat rules of a turn.</para>
    /// <para>Expected outcome: Null with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the rules.</param>
    public static string? StepLosses(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        if (!gates.Settings.StepLosses)
        {
            return null;
        }

        GameLog.Trace("Writing the step losses rule");
        int Hits(UnitType type) => UnitStrength.MaxHits(gates.Settings, type);
        int Price(UnitType type) => StrengthPrices.RepairPrice(gates.Rules, gates.Settings, type);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Step losses are on. A unit takes more than one hit to destroy: infantry {Hits(UnitType.Infantry)}, armor {Hits(UnitType.Armor)}, naval {Hits(UnitType.Naval)}, air {Hits(UnitType.Air)}, missile {Hits(UnitType.Missile)}. "
            + $"A damaged unit fights at full strength. The casualty order still picks the type that takes a hit, and within that type the hit goes to the unit with the most hits left. A fortification takes a hit before any unit does, even one that would only damage it. "
            + $"Each defender that can fire at air rolls anti-air until the aircraft is destroyed, and each success costs it one hit. Unit Status shows a unit's hits left out of its hits as Strength, such as 2/3, and the same for an enemy unit in view. "
            + $"At the end of a turn a damaged unit that is not aboard a carrier regains one hit in a city its side controls where no other side, Neutral included, has a unit, when the city's stored points and city cells pay the price: "
            + $"infantry {Price(UnitType.Infantry)}, armor {Price(UnitType.Armor)}, naval {Price(UnitType.Naval)} (needs a seaport), air {Price(UnitType.Air)} (needs an airport). The most damaged unit is repaired first, and the price comes out of the city's production. "
            + $"A damaged unit brings fewer sub-units into a tactical battle: {BattleCounts()}.");
    }

    /// <summary>The rule of step losses inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Damaged units bring fewer sub-units, and a battle wears a unit down without removing it while a sub-unit survives.</para>
    /// <para>When to use: In the combat rules of a battle.</para>
    /// <para>Expected outcome: Null with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the rules.</param>
    public static string? BattleStepLosses(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        int Hits(UnitType type) => UnitStrength.MaxHits(gates.Settings, type);
        return gates.Settings.StepLosses
            ? $"Step losses are on. A damaged unit brought fewer sub-units into this battle: {BattleCounts()}. A sub-unit takes the same number of hits as a unit of its type: infantry {Hits(UnitType.Infantry)}, armor {Hits(UnitType.Armor)}, naval {Hits(UnitType.Naval)}, air {Hits(UnitType.Air)}, missile {Hits(UnitType.Missile)}. "
                + $"The casualty order still picks the type that takes a hit, and within that type the hit goes to the sub-unit with the most hits left. A fortification takes a hit before any sub-unit does. A damaged sub-unit fights at full strength, and nothing is repaired during a battle. "
                + $"After the battle each unit keeps the damage that its lost sub-units stand for, and no unit is removed while one of its sub-units survives."
            : null;
    }

    /// <summary>Writes what rank is and what it gives.</summary>
    /// <remarks>
    /// <para>Purpose: A commander learns the two benefits of its experienced units. The numbers come from the rank rules.</para>
    /// <para>When to use: With the casualty and weather rules.</para>
    /// <para>Expected outcome: One paragraph, or null with step losses off.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null gates.</para>
    /// </remarks>
    /// <param name="gates">The match's settings and map.</param>
    public static string? Rank(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        if (!gates.Settings.StepLosses)
        {
            return null;
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"Units earn rank from fights in which they were under fire: Seasoned at {ServiceRanks.SeasonedAt}, Veteran at {ServiceRanks.VeteranAt}, Old Guard at {ServiceRanks.OldGuardAt}. "
            + $"Veteran and Old Guard infantry and armor never lose a step to the weather. Old Guard units are repaired for half price, rounded up. Rank changes no roll.");
    }

    /// <summary>The rule of weather attrition.</summary>
    /// <remarks>
    /// <para>Purpose: Who rolls, the odds on this map, and what shelters.</para>
    /// <para>When to use: In the weather rules of a turn.</para>
    /// <para>Expected outcome: Null with step losses or the weather bonus off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the rules.</param>
    public static string? Attrition(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        BonusLevel level = gates.Settings.Bonuses.Weather;
        if (!gates.Settings.StepLosses || level == BonusLevel.Off)
        {
            return null;
        }

        GameLog.Trace("Writing the attrition rule");
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Weather attrition: at the end of a turn, each infantry and armor unit in rain, snow, or heat that it is not tagged for rolls a d20 and loses one hit on {AttritionRules.Threshold(gates.MapId, level)} or lower. "
            + $"Attrition never takes a unit's last hit, and a carried unit does not roll. "
            + $"A unit is sheltered in a hex its side controls with at least {gates.Rules.NavalMinUrbanCells} intact city cells.");
    }

    /// <summary>The sub-units of damaged units.</summary>
    /// <remarks>
    /// <para>Purpose: The same words for both rules that name them.</para>
    /// <para>When to use: By the step losses rules.</para>
    /// <para>Expected outcome: The counts of each type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string BattleCounts()
    {
        static int Count(UnitType type, int hits) => BattleStrength.Count(type, hits);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"infantry {Count(UnitType.Infantry, 1)} instead of {Count(UnitType.Infantry, 2)} with 1 hit left; "
            + $"armor and naval {Count(UnitType.Armor, 2)} with 2 hits left and {Count(UnitType.Armor, 1)} with 1, instead of {Count(UnitType.Armor, 3)}; "
            + $"air {Count(UnitType.Air, 1)} instead of {Count(UnitType.Air, 2)} with 1 hit left");
    }
}
