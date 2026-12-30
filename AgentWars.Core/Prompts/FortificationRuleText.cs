using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the fortification rules of a prompt.</summary>
/// <remarks>
/// <para>Purpose: States what fortifications do and what they cost.</para>
/// <para>When to use: Called by the rules sections and the rules tool.</para>
/// <para>Expected outcome: Static text that equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FortificationRuleText
{
    /// <summary>The strategic fortification rule.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the rule, as three paragraphs.</para>
    /// <para>When to use: Returned by <see cref="Build"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string StrategicRule =
        "Fortifications: a hex's controller may fortify its intact city cells through production, one cell per item. Every hit that would destroy one of the controller's units in a fortified hex destroys one fortification instead, until none remain. Control of a fortified hex cannot change while any fortification remains.\n\n" +
        "Units alone in an enemy fortified hex roll their attack against the fortifications each turn. A ranged_attack may target an explored enemy fortified hex that holds no units. This is the one ranged target you may order without a Best Options row.\n\n" +
        "Air strikes and missiles remove a cell's fortification before they can destroy the cell.";

    /// <summary>Writes the fortification rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches fortifications to a seat that can build or meet them.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: Null when the gate is off, and otherwise the rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose the clauses.</param>
    public static string? Build(RuleTextGates gates)
    {
        GameLog.Trace("Writing the fortification rule, included {0}", gates.IncludeFortificationRule);
        return gates.IncludeFortificationRule ? StrategicRule : null;
    }

    /// <summary>Writes the fortification part of the production cost line.</summary>
    /// <remarks>
    /// <para>Purpose: States the price of one fortified city cell.</para>
    /// <para>When to use: Called when the production rules are written.</para>
    /// <para>Expected outcome: The part, such as <c>fortification cost 5 per city cell (queue unitType "fortification", one cell per item)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that give the loaded map's costs.</param>
    public static string ProductionPart(RuleTextGates gates)
    {
        // A fortification keeps the map's unadjusted infantry price on purpose, also with step losses.
        int cost = gates.Rules.InfantryCost;
        GameLog.Trace("Writing the fortification production part, cost {0}", cost);
        return string.Create(CultureInfo.InvariantCulture, $"fortification cost {cost} per city cell (queue unitType \"fortification\", one cell per item)");
    }
}
