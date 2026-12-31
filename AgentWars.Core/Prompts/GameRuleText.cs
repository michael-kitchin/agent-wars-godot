using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Logging;
using AgentWars.Core.Movement;
using AgentWars.Core.Production;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the engine facts that a strategic prompt teaches.</summary>
/// <remarks>
/// <para>Purpose: Gives one wording for each rule, with every number read from the engine's own constants, so a rules change fails a test instead of drifting from the prompt.</para>
/// <para>When to use: Called by the system prompt builder and the rules tool.</para>
/// <para>Expected outcome: Static text that equals the reference's byte for byte. The tactical wording is in <see cref="BattleRuleText"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GameRuleText
{
    /// <summary>The unit types that can be queued, in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: The stats and cost lines walk them in this order.</para>
    /// <para>When to use: Used by the builders below.</para>
    /// <para>Expected outcome: Infantry, armor, naval, air and missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] BuildTypes = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>The sentence about naval movement.</summary>
    /// <remarks>
    /// <para>Purpose: Names where ships may go.</para>
    /// <para>When to use: Quoted by the naval clause.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalMovementRule = "Naval units move on water/coastal hexes.";

    /// <summary>The part of the cost line that names the sea access a ship needs.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the requirement.</para>
    /// <para>When to use: Quoted by the cost line.</para>
    /// <para>Expected outcome: The reference's phrase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NavalSeaAccessPart = "water or coast in or next to the hex";

    /// <summary>Writes the line of combat statistics.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the die, the hit rule and each type's attack, defense and reach.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: One paragraph that starts with <c>Combat:</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAirUnits">Whether the air type is listed.</param>
    public static string CombatStatsLine(bool hasAirUnits)
    {
        GameLog.Trace("Writing the combat stats line, air {0}", hasAirUnits);
        IEnumerable<string> parts = BuildTypes
            .Where(type => type != UnitType.Missile && (hasAirUnits || type != UnitType.Air))
            .Select(type =>
            {
                int reach = CombatValues.WeaponRange(type);
                string reachClause = reach >= 1 ? $", range {reach}" : ", melee only";
                return $"{StoredText.Of(type)}: {CombatValues.Attack(type)} attack / {CombatValues.Defense(type)} defense{reachClause}";
            });
        return $"Combat: d{CombatValues.DieSides} per shot — an attack hits on a roll at or below its attack value and a defensive melee roll hits at or below its defense value, after the changes below. " +
            $"Penalties and cover never lower an attack value below {CombatValues.MinAttack} before bonuses, and no value exceeds {CombatValues.MaxHit}. {string.Join("; ", parts)}.";
    }

    /// <summary>Writes the order in which a turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the steps.</para>
    /// <para>When to use: Called when the rules are written and by the rules tool.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string ResolutionOrder()
    {
        GameLog.Trace("Writing the resolution order rule");
        return "This turn resolves as embark, then missile launches, then air strikes, then air drops, then ranged fire, then movement, then ferry, then cargo sync, then melee.";
    }

    /// <summary>Writes the order in which hits land.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches which unit takes a hit first.</para>
    /// <para>When to use: Called when the rules are written and by the rules tool.</para>
    /// <para>Expected outcome: One or two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="includeMissileCasualty">Whether the missile sentence is added.</param>
    public static string CasualtySort(bool includeMissileCasualty)
    {
        GameLog.Trace("Writing the casualty sort rule, missiles {0}", includeMissileCasualty);
        string order = "Hits land on the lowest-defense unit in the target stack first, then in the fixed type order infantry, armor, naval, air.";
        return includeMissileCasualty ? $"{order} {MissileRuleText.CasualtyOrderSentence}" : order;
    }

    /// <summary>Writes the origin bonus rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the bonus that a unit gets where it was built.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: Null when the origin bonus is off, and otherwise one paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose the clauses.</param>
    public static string? OriginBonus(RuleTextGates gates)
    {
        GameLog.Trace("Writing the origin bonus rule at level {0}", gates.Bonuses.Origin);
        if (gates.Bonuses.Origin == BonusLevel.Off)
        {
            return null;
        }

        int amount = gates.Bonuses.Origin == BonusLevel.High ? 4 : 2;
        List<string> parts =
        [
            $"Origin bonus is on: a unit in a hex in the area where it was built adds {amount} to every attack or defense value it rolls there, including ranged fire, return fire, melee, and air-strike counter-fire. " +
                "That area is its birth country in a global game and its origin area in a regional game.",
        ];
        if (gates.HasAirUnits)
        {
            parts.Add("An air unit qualifies by the hex of its base, whatever it strikes.");
        }

        parts.Add("Casualty order still uses the printed defense values.");
        return string.Join(' ', parts);
    }

    /// <summary>Writes the rule about stacking and the moves that make contact.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that friendly units may share a hex.</para>
    /// <para>When to use: Called when the rules are written and by the rules tool.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string DestinationOccupancy()
    {
        GameLog.Trace("Writing the destination occupancy rule");
        return "Friendly units may stack on the same cell. Copy a move/melee Target Hex even when it holds an enemy — that is how contact is made this period. Approach Target Hexes omit stay-put friendlies; a cell a friendly is leaving this period is a legal dest.";
    }

    /// <summary>Writes the movement budget rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how far each type moves in one turn.</para>
    /// <para>When to use: Called when the rules are written and by the rules tool.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standingOrdersEnabled">Whether a move beyond the budget becomes a standing march.</param>
    public static string MovementBudget(bool standingOrdersEnabled)
    {
        GameLog.Trace("Writing the movement budget rule, standing orders {0}", standingOrdersEnabled);
        return $"Movement budgets in clear weather: {OneTurnMoves.RangeOf(UnitType.Infantry)} cell for infantry, " +
            $"{OneTurnMoves.RangeOf(UnitType.Armor)} for armor and naval, and air never marches. " +
            "When the weather sentence states a lower budget for a unit that lacks that weather, that lower number is this turn's budget. " +
            "Armor that enters a rugged, arctic, or city hex ends its move there. Armor already on that hex may leave. " +
            "A longer route continues on the next turn, and the turn count includes that halt. " +
            (standingOrdersEnabled
                ? "An explicit_move farther than this turn's budget becomes a standing march to that hex."
                : "An explicit_move farther than this turn's budget is dropped, not shortened to the first step.");
    }

    /// <summary>Writes the rule about ranged reach.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that infantry has no strategic ranged attack.</para>
    /// <para>When to use: Called when the rules are written and by the rules tool.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string RangedReach()
    {
        GameLog.Trace("Writing the ranged reach rule");
        return "Infantry has no strategic ranged_attack (melee only); use movement and melee.";
    }

    /// <summary>Writes the hold fire rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how to stop a unit from engaging.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: Two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string HoldFire()
    {
        GameLog.Trace("Writing the hold fire rule");
        return "A unit that should not engage is given a fire-withholding standing order, which suppresses automatic engagement for that unit until replaced. Leaving a unit without an attack is not the same as ordering it to hold fire.";
    }

    /// <summary>Writes the production income rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how production points are earned and spent.</para>
    /// <para>When to use: Called when the production rules are written.</para>
    /// <para>Expected outcome: Two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string ProductionIncome()
    {
        GameLog.Trace("Writing the production income rule");
        return "A controlled cell earns production points equal to its urban count each turn and spends them in queue order. " +
            "A queue that is building keeps its unspent points toward the next item. A paused queue loses its points at the end of the turn.";
    }

    /// <summary>Writes the line of production costs.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the price and the prerequisites of each unit type, and of fortifications and credits.</para>
    /// <para>When to use: Called when the production rules are written.</para>
    /// <para>Expected outcome: One line that starts with <c>Rules:</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that give the loaded map's costs.</param>
    public static string ProductionCostLine(RuleTextGates gates)
    {
        GameLog.Trace("Writing the production cost line");
        IEnumerable<string> parts = BuildTypes.Select(type =>
        {
            List<string> extras = [string.Create(CultureInfo.InvariantCulture, $"min urban {BuildRules.MinimumUrbanCells(gates.Rules, type)}")];
            if (type == UnitType.Naval)
            {
                extras.Add("min seaports 1");
                extras.Add(NavalSeaAccessPart);
            }

            if (type == UnitType.Air)
            {
                extras.Add("requires airport");
            }

            return string.Create(CultureInfo.InvariantCulture, $"{StoredText.Of(type)} cost {BuildRules.UnitCost(gates.Rules, gates.Settings, type)} ({string.Join(" + ", extras)})");
        });
        return $"Rules: {string.Join(", ", parts)}. {FortificationRuleText.ProductionPart(gates)}. {MercenaryRuleText.CreditsProductionPart(gates)}.";
    }

    /// <summary>Writes the rule about how old a report of an enemy may be.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches when intel is dropped.</para>
    /// <para>When to use: Called by the reading guide.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string IntelStaleness()
    {
        GameLog.Trace("Writing the intel staleness rule");
        return string.Create(CultureInfo.InvariantCulture, $"A last-known enemy position is a report with an age; a report older than {IntelRefresh.StaleTurns} turns is dropped rather than shown as old.");
    }

    /// <summary>Writes the naval clause.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that ships fire on land targets and how they approach.</para>
    /// <para>When to use: Called when the rules are written and by the rules tool.</para>
    /// <para>Expected outcome: One paragraph that starts with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string NavalClause()
    {
        GameLog.Trace("Writing the naval clause");
        int range = CombatValues.WeaponRange(UnitType.Naval);
        return string.Create(
            CultureInfo.InvariantCulture,
            $" Naval units fire on land targets within {range} cells (range {range}). Add ranged_attack when a naval unit is within {range} cells of an enemy at turn start. {NavalMovementRule} To engage a land target, move to the nearest water or coastal cell within range.");
    }

    /// <summary>Writes the paragraph about ranged attacks.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the limits on ranged attacks and where to find their targets.</para>
    /// <para>When to use: Called when the resolution paragraph is written.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose the clauses.</param>
    private static string AttackConstraints(RuleTextGates gates)
    {
        string listedRows = gates.HasAirUnits ? "ranged or air-strike row" : "ranged row";
        string tempo = $"Copy each {listedRows} that Best Options This Turn lists for that unit, and choose among those listed rows. " +
            "Do not invent a target the table does not list. Those attacks resolve from turn-start positions and do not prevent movement in the same turn.";
        return $"At most one ranged_attack per unit from turn-start range; use exactly one of targetHexCode (enemy cell from the map) or targetUnitId{gates.RangedTargetHint}. " +
            "A unit may fire at a cell and move into that same cell in the same turn; the shot resolves first. " +
            $"{RangedReach()} {tempo} Drop invalid attacks before submit.";
    }

    /// <summary>Writes one subsection of the rules.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each rule its heading, and leaves out a rule with no text.</para>
    /// <para>When to use: Called for each subsection of the rules.</para>
    /// <para>Expected outcome: The heading and its paragraphs, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The subsection title.</param>
    /// <param name="paragraphs">The paragraphs in order.</param>
    internal static string Subsection(string title, IEnumerable<string> paragraphs)
    {
        List<string> body = [.. paragraphs.Select(paragraph => paragraph.Trim()).Where(paragraph => paragraph.Length > 0)];
        return body.Count == 0 ? string.Empty : $"{HeadingText.Sub(title)}\n\n{string.Join("\n\n", body)}";
    }

    /// <summary>Splits a mercenary rule into paragraphs.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the mercenary section one paragraph for each rule.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: The paragraphs, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose how much of the rules prints, and the match's prices.</param>
    private static IEnumerable<string> MercenaryParagraphs(RuleTextGates gates)
    {
        string text = gates.MercenaryRule switch
        {
            MercenaryRuleLevel.Full => MercenaryRuleText.Full(gates.Settings),
            MercenaryRuleLevel.Upkeep => MercenaryRuleText.UpkeepOnly(gates.Settings),
            _ => string.Empty,
        };
        return text.Split("\n\n").Select(paragraph => paragraph.Trim()).Where(paragraph => paragraph.Length > 0);
    }

    /// <summary>Writes the whole Rules section.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers every rule the seat may use under its subsection heading.</para>
    /// <para>When to use: Called by the system prompt builder.</para>
    /// <para>Expected outcome: The subsections that have text, joined by a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose the clauses.</param>
    public static string BuildRulesSections(RuleTextGates gates)
    {
        GameLog.Debug("Writing the rules sections");
        string resolution = string.Join(' ', ResolutionOrder(), "Ranged uses pre-move positions.", AttackConstraints(gates));
        string[] naval = gates.HasNavalUnits || gates.CanBuildNaval ? [NavalClause().Trim(), gates.NavalPlanRouteHint] : [];
        string air = AirRuleText.Build(gates);
        string missile = MissileRuleText.Build(gates);
        string? fortification = FortificationRuleText.Build(gates);
        string? weather = EnvironmentRuleText.Weather(gates.Bonuses.Weather, gates.IncludeWeatherAirSentence);
        string[] sections =
        [
            Subsection(SubsectionHeadings.Combat, [CombatStatsLine(gates.HasAirUnits), CasualtySort(gates.IncludeMissileCasualty), StrengthRuleText.StepLosses(gates) ?? string.Empty, StrengthRuleText.Rank(gates) ?? string.Empty, gates.ExtraCombatText]),
            Subsection(SubsectionHeadings.Bonuses, [OriginBonus(gates) ?? string.Empty, TechRuleText.Build(gates.Rules, gates.Bonuses.Tech) ?? string.Empty]),
            Subsection(SubsectionHeadings.Weather, weather is null ? [] : [weather, StrengthRuleText.Attrition(gates) ?? string.Empty]),
            Subsection(SubsectionHeadings.TerrainCover, [EnvironmentRuleText.TerrainCover()]),
            Subsection(SubsectionHeadings.ResolutionOrder, [resolution]),
            Subsection(SubsectionHeadings.Movement, [MovementBudget(gates.OrdersEnabled), DestinationOccupancy()]),
            Subsection(SubsectionHeadings.NavalUnits, naval),
            Subsection(SubsectionHeadings.AirUnits, [air]),
            Subsection(SubsectionHeadings.Missiles, [missile]),
            Subsection(SubsectionHeadings.Fortifications, fortification is null ? [] : [fortification]),
            Subsection(SubsectionHeadings.HoldingFire, gates.OrdersEnabled ? [HoldFire()] : []),
            Subsection(SubsectionHeadings.Production, gates.ProductionRules),
            Subsection(SectionHeadings.Mercenaries, MercenaryParagraphs(gates)),
            Subsection(SubsectionHeadings.RuleLookup, gates.RulesPointer.Length > 0 ? [gates.RulesPointer] : []),
        ];
        StringBuilder text = new();
        foreach (string section in sections.Where(section => section.Length > 0))
        {
            text.Append(text.Length == 0 ? string.Empty : "\n\n").Append(section);
        }

        return text.ToString();
    }

    /// <summary>Writes the paragraphs of the production rules.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches costs, caps, income and where building is allowed.</para>
    /// <para>When to use: Called when the rules are written for a seat that can queue production.</para>
    /// <para>Expected outcome: Five paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that give the loaded map's costs.</param>
    /// <param name="caps">The deployment cap of each unit type.</param>
    public static ImmutableArray<string> ProductionRuleParagraphs(RuleTextGates gates, UnitCaps caps)
    {
        GameLog.Debug("Writing the production rule paragraphs");
        string capLine = string.Join(", ", BuildTypes.Select(type => string.Create(CultureInfo.InvariantCulture, $"{StoredText.Of(type)} {caps.For(type)}")));
        return
        [
            ProductionCostLine(gates),
            $"Deployment caps (per side): {capLine}.",
            ProductionIncome(),
            MercenaryRuleText.Buildability(),
            "Production progress/spawn resolves after Ready, after combat and control resolution.",
        ];
    }
}
