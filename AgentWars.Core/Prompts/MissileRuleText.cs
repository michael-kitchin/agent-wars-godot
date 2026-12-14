using AgentWars.Core.Combat;
using AgentWars.Core.Logging;
using AgentWars.Core.Production;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the missile rules of a prompt.</summary>
/// <remarks>
/// <para>Purpose: States how a missile is built and launched.</para>
/// <para>When to use: Called by the rules sections and the rules tool.</para>
/// <para>Expected outcome: Static text that equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MissileRuleText
{
    /// <summary>The sentence that puts missiles last in the casualty order.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the rule.</para>
    /// <para>When to use: Added to the casualty sort rule.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CasualtyOrderSentence = "Missiles are always hit last.";

    /// <summary>Writes the missile rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches launching to a seat with a missile, and building to a seat that can build one.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: An empty text when the seat has no use for it, otherwise two or three paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose the clauses.</param>
    public static string Build(RuleTextGates gates)
    {
        GameLog.Trace("Writing the missile rule, has {0} can build {1}", gates.HasMissileUnits, gates.CanBuildMissile);
        if (!gates.HasMissileUnits && !gates.CanBuildMissile)
        {
            return string.Empty;
        }

        int range = gates.Rules.MissileRangeHexes;
        int attack = CombatValues.Attack(UnitType.Air);
        string launch = $"Launches resolve before air strikes and always hit: each city, airport, and seaport cell in the target hex is destroyed when its own d20 roll is at or below the air unit's attack of {attack}, and every air unit based there is destroyed when an airport cell is destroyed. Other units in the hex are unharmed.";
        if (gates.HasMissileUnits)
        {
            return string.Join(
                "\n\n",
                $"A missile never moves and is spent when it launches. Launch it with a missileLaunches entry at any hex you have explored within {range} hexes.",
                launch,
                "A missile keeps its hold_fire order and takes no other standing order.");
        }

        return string.Join(
            "\n\n",
            $"A missile is built in a city with at least {BuildRules.MinimumUrbanCells(gates.Rules, UnitType.Missile)} urban cells. It never moves and is spent when it launches. It reaches any explored hex within {range} hexes of the hex where it was built.",
            $"A launch always hits: each city, airport, and seaport cell in the target hex is destroyed when its own d20 roll is at or below the air unit's attack of {attack}, and every air unit based there is destroyed when an airport cell is destroyed. Other units in the hex are unharmed.");
    }
}
