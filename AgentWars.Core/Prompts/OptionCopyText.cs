using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The text that teaches a commander to copy rows of the Best Options table.</summary>
/// <remarks>
/// <para>Purpose: Keeps the copy rules in one wording for the coaching and the tools introduction.</para>
/// <para>When to use: Read by the coaching builders and the tools introduction.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OptionCopyText
{
    /// <summary>The number of infantry an air unit carries.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the airlift capacity in the copy rules.</para>
    /// <para>When to use: Read by the copy text and the tools block.</para>
    /// <para>Expected outcome: Two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AirliftInfantryCapacity = 2;

    /// <summary>Writes the clause that maps option rows to envelope fields.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches which field each kind of row goes into.</para>
    /// <para>When to use: Called by the copy or routing bullet.</para>
    /// <para>Expected outcome: The clause, with its three paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAirUnits">Whether the seat has an air unit</param>
    /// <param name="includeFerryMapping">Whether the ferry mapping is written</param>
    /// <param name="battle">True to name sub-units and leave out the advance row.</param>
    public static string MappingClause(bool hasAirUnits, bool includeFerryMapping, bool battle = false)
    {
        GameLog.Debug("Writing the option copy mapping clause, battle {0}", battle);
        string actor = battle ? "sub-unit" : "unit";
        string ferry = includeFerryMapping ? "; copy a ferry Target Hex into ferryOrders" : string.Empty;
        string air = hasAirUnits ? "; copy an air strike Target Hex into airStrikes; copy an air drop Target Hex into airDrops" : string.Empty;
        string airChoice = hasAirUnits
            ? $" An air {actor} picks only one of air strike, air drop, and ferry. When its Aboard column lists fewer than {AirliftInfantryCapacity} infantry, embark infantry {actor}s from its hex in the same orders list, one embark row each."
            : string.Empty;
        string moveKinds = battle ? "approach or move/melee" : "approach, advance, or move/melee";
        return $"Copy a Target Hex from a row listing that {actor} into explicit_move.destination ({moveKinds}); copy a ranged Target Hex or Target Unit into a ranged_attack entry"
            + ferry + air
            + $".\n\n  Each {actor} gets at most one move and one shot: pick one row per action type and copy its Unit IDs into one unitIds array; do not copy overlapping rows that relist the same {actor}."
            + airChoice
            + $"\n\n  Never copy a Target Hex from a row that does not list that {actor}; if that {actor} has no row, call plan_route or leave it idle.";
    }

    /// <summary>Writes the bullet that says how to find a destination.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches copying a listed row before routing.</para>
    /// <para>When to use: Called when the using the briefing coaching is written.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    /// <param name="battle">True for the bullet of a battle, which names sub-units and the beat.</param>
    public static string CopyOrRoutingBullet(CoachingGates gates, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the copy or routing bullet, planning {0}", gates.PlanningEnabled);
        string actor = battle ? "sub-unit" : "unit";
        if (!gates.PlanningEnabled)
        {
            return $"- Destinations come only from the adjacent-cell listing; the {actor}'s own cell means hold.";
        }

        return $"- When Best Options This Turn lists a target for a {actor}, copy it and do not call plan_route for it. When it lists none, call plan_route or leave the {actor} idle. "
            + $"Best Options This Turn Target Hexes are already {(battle ? "this-beat" : "this-turn")} legal destinations. "
            + MappingClause(gates.HasAirUnits, gates.HasAirUnits, battle);
    }

    /// <summary>Writes the copy sentence of the tools introduction.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the copy rules in the introduction of the tool list.</para>
    /// <para>When to use: Called when the tools introduction is written.</para>
    /// <para>Expected outcome: One sentence run, which begins with the copy rule and ends with the never copy rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAirUnits">Whether the seat has an air unit</param>
    /// <param name="battle">Whether the sentence is for a battle, which names sub-units and has no advance move</param>
    public static string ToolsIntroCopySentence(bool hasAirUnits, bool battle = false)
    {
        GameLog.Debug("Writing the tools introduction copy sentence, battle {0}", battle);
        string actor = battle ? "sub-unit" : "unit";
        string oneStep = battle ? string.Empty : " when you need a one-step move";
        string movePhrase = battle ? "approach and move/melee" : "approach, advance, and move/melee";
        string ferry = hasAirUnits ? "; copy ferry Target Hexes into ferryOrders and air drop Target Hexes into airDrops" : string.Empty;
        string air = hasAirUnits ? "; copy air strike Target Hexes into airStrikes" : string.Empty;
        string airChoice = hasAirUnits ? $" An air {actor} picks only one of air strike, air drop, and ferry." : string.Empty;
        return $"Copy Best Options This Turn {movePhrase} Target Hexes into explicit_move{oneStep}; "
            + $"copy ranged Target Hexes or Target Units into ranged_attack{ferry}{air}; "
            + $"pick one row per {actor} per action."
            + airChoice
            + $" Never copy a Target Hex from a row that does not list that {actor}.";
    }
}
