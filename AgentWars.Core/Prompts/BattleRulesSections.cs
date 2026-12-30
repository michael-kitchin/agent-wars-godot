using System.Text;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The Rules section of the system prompt of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical branch of <c>buildRulesSections</c>: the same subsections as the strategic rules, written in their battle forms, with no standing orders, holding fire, production or mercenary text.</para>
/// <para>When to use: By the system prompt of a battle consultation.</para>
/// <para>Expected outcome: Static text that equals the reference's byte for byte.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRulesSections
{
    /// <summary>Writes the rules of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the battle subsections that have text under their headings.</para>
    /// <para>When to use: Once for each battle system prompt.</para>
    /// <para>Expected outcome: The subsections, separated by one blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the battle's rules.</param>
    public static string Build(RuleTextGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the rules sections of a battle");
        string resolution = string.Join(' ', BattleRuleText.ResolutionOrder(), "Ranged uses pre-move positions.", AttackConstraints(gates));
        string[] naval = gates.HasNavalUnits ? [BattleRuleText.NavalClause().Trim(), gates.NavalPlanRouteHint] : [];
        string? weather = EnvironmentRuleText.Weather(gates.Bonuses.Weather, gates.IncludeWeatherAirSentence, true);
        string? fortification = BattleRuleText.Fortification(false, gates.HasFortifiedCells);
        string[] sections =
        [
            GameRuleText.Subsection(SubsectionHeadings.Combat, [BattleRuleText.CombatStatsLine(gates.HasAirUnits, gates.TacticalTypesPresent), GameRuleText.CasualtySort(gates.IncludeMissileCasualty), StrengthRuleText.BattleStepLosses(gates) ?? string.Empty, gates.ExtraCombatText]),
            GameRuleText.Subsection(SubsectionHeadings.Bonuses, [BattleRuleText.OriginBonus(gates) ?? string.Empty, TechRuleText.Build(gates.Rules, gates.Bonuses.Tech) ?? string.Empty]),
            GameRuleText.Subsection(SubsectionHeadings.Weather, weather is null ? [] : [weather]),
            GameRuleText.Subsection(SubsectionHeadings.TerrainCover, [EnvironmentRuleText.TerrainCover(true)]),
            GameRuleText.Subsection(SubsectionHeadings.ResolutionOrder, [resolution]),
            GameRuleText.Subsection(SubsectionHeadings.Movement, [BattleRuleText.MovementBudget(), GameRuleText.DestinationOccupancy()]),
            GameRuleText.Subsection(SubsectionHeadings.NavalUnits, naval),
            GameRuleText.Subsection(SubsectionHeadings.AirUnits, [BattleRuleText.Air(gates)]),
            GameRuleText.Subsection(SubsectionHeadings.Missiles, [BattleRuleText.Missile(gates)]),
            GameRuleText.Subsection(SubsectionHeadings.Fortifications, fortification is null ? [] : [fortification]),
            GameRuleText.Subsection(SubsectionHeadings.RuleLookup, gates.RulesPointer.Length > 0 ? [gates.RulesPointer] : []),
        ];
        StringBuilder text = new();
        foreach (string section in sections.Where(section => section.Length > 0))
        {
            text.Append(text.Length == 0 ? string.Empty : "\n\n").Append(section);
        }

        return text.ToString();
    }

    /// <summary>Writes the attack constraints of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildAttackConstraintsClause</c> with the period noun beat.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The clause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the battle's rules.</param>
    private static string AttackConstraints(RuleTextGates gates)
    {
        string listedRows = gates.HasAirUnits ? "ranged or air-strike row" : "ranged row";
        string tempo = $"Copy each {listedRows} that Best Options This Turn lists for that unit, and choose among those listed rows. "
            + "Do not invent a target the table does not list. Those attacks resolve from beat-start positions and do not prevent movement in the same beat.";
        return $"At most one ranged_attack per unit from beat-start range; use exactly one of targetHexCode (enemy cell from the map) or targetUnitId{gates.RangedTargetHint}. "
            + "A unit may fire at a cell and move into that same cell in the same beat; the shot resolves first. "
            + $"{BattleRuleText.RangedReach(gates.IncludeMountainLineOfSight)} {tempo} Drop invalid attacks before submit.";
    }
}
