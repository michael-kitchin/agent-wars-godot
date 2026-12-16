using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The text about the tools in the system prompt.</summary>
/// <remarks>
/// <para>Purpose: Writes the tools introduction, the usage guidance and the movement instruction.</para>
/// <para>When to use: Read by the system prompt.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ToolsText
{
    /// <summary>The suffix that tells a commander to record its plan in memory.</summary>
    /// <remarks>
    /// <para>Purpose: Appended to the movement instruction when memory is on.</para>
    /// <para>When to use: Read by the movement instruction.</para>
    /// <para>Expected outcome: A sentence that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MovementMemorySuffix = " Include a memoryUpdates entry (e.g. write key \"turn_objectives\" tier \"persistent\" content \"this turn's objectives\") in your final JSON to record your plan.";

    /// <summary>Writes the introduction of the tool list.</summary>
    /// <remarks>
    /// <para>Purpose: Says how to use the tools next to the briefing.</para>
    /// <para>When to use: Called when the Available Tools section is written.</para>
    /// <para>Expected outcome: Paragraphs and a final line break.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The tool flags</param>
    /// <param name="hasBriefing">Whether the host wrote a briefing</param>
    /// <param name="hasAirUnits">Whether the seat has an air unit</param>
    /// <param name="battle">Whether the prompt is a battle's, which names sub-units and drops the strategic tails</param>
    public static string Intro(ToolFlags flags, bool hasBriefing, bool hasAirUnits, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(flags);
        GameLog.Debug("Writing the tools introduction, briefing {0}, battle {1}", hasBriefing, battle);
        string? purpose = flags.PlanningEnabled ? "plan movement and assess the battlefield" : flags.AssessmentEnabled ? "assess the tactical situation" : null;
        if (purpose is null)
        {
            return "Use only the tools listed below. Do not call tools that are not in the list.\n";
        }

        if (!hasBriefing)
        {
            return $"Use these tools to {purpose} before submitting orders. You may use multiple rounds of tool calls and mix tool types if that helps."
                + (flags.MemoryEnabled ? " Memory: use memory_read as needed; persist notes via memoryUpdates in your final JSON." : string.Empty) + "\n";
        }

        if (battle)
        {
            return BattleIntro(flags, hasAirUnits);
        }

        var selective = new List<string>();
        if (flags.MemoryEnabled)
        {
            selective.Add("memory lookup (memory_read)");
        }

        if (flags.ProductionEnabled)
        {
            selective.Add("production queue checks/sets");
        }

        string copy = OptionCopyText.ToolsIntroCopySentence(hasAirUnits);
        const string marker = " Never copy a Target Hex";
        int at = copy.IndexOf(marker, StringComparison.Ordinal);
        string lead = at < 0 ? copy : copy[..at];
        string neverCopy = at < 0 ? string.Empty : copy[(at + 1)..];
        string copyLead = flags.PlanningEnabled
            ? $"When Best Options This Turn lists a target for a unit, copy it and do not call plan_route for it. When it lists none, call plan_route or leave the unit idle. {lead}"
            : lead;
        var paragraphs = new List<string> { $"Use the Commander's Briefing in the situation message for assessments and possible unit actions. {copyLead}", neverCopy };
        if (flags.OrdersEnabled)
        {
            paragraphs.Add("Standing-order status is already in the briefing; call query_orders only for a rare detail.");
        }

        if (selective.Count > 0)
        {
            paragraphs.Add($"Use tools selectively for {string.Join(" and ", selective)} when needed.");
        }

        return string.Join("\n\n", paragraphs.Where(paragraph => paragraph.Length > 0)) + "\n";
    }

    /// <summary>Writes the usage guidance.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how to use the tools well.</para>
    /// <para>When to use: Called when the Available Tools section is written.</para>
    /// <para>Expected outcome: A sub section, or an empty string when there are no lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The tool flags</param>
    /// <param name="hasBriefing">Whether the host wrote a briefing</param>
    /// <param name="battle">Whether the prompt is a battle's, which has no memory or production lines</param>
    public static string UsageGuidance(ToolFlags flags, bool hasBriefing, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(flags);
        GameLog.Debug("Writing the tool usage guidance, briefing {0}, battle {1}", hasBriefing, battle);
        var lines = new List<string>();
        if (hasBriefing)
        {
            lines.Add(battle
                ? "- The Commander's Briefing in the situation message already contains unit status, attention flags, and possible unit actions for this tactical beat. Use the briefing to decide targets and priorities."
                : "- The Commander's Briefing in the situation message already contains unit status, attention flags, possible unit actions, and supplemental hex intelligence for this turn. Use the briefing to decide targets and priorities.");
            if (battle && flags.AssessmentEnabled)
            {
                lines.Add("- assess_unit is optional. Call it only when the briefing does not show what that sub-unit can reach or shoot. On a shared cell, assess one sub-unit per parent.");
            }
        }
        else
        {
            if (flags.OrdersEnabled || flags.MemoryEnabled)
            {
                lines.Add("- Start by reviewing your standing order statuses and persistent strategic memory (both are in the situation message).");
            }

            if (flags.AssessmentEnabled)
            {
                lines.Add("- assess_unit is optional. Call it only when you cannot tell what that unit can reach or shoot.");
            }

            if (flags.PlanningEnabled)
            {
                lines.Add("- Use plan_route to understand multi-turn moves before issuing orders.");
            }
        }

        lines.Add("- Batch independent tool calls: when you need the same tool for several units or hexes, request all of those calls together in one reply as parallel tool calls instead of one call per reply. Wait for a result only when the next call's arguments depend on it.");
        if (flags.MemoryEnabled && !battle)
        {
            lines.Add("- memoryUpdates / tiers: \"persistent\" entries appear in every briefing (limit 5); \"stored\" are retrieved via memory_read (limit 15).");
        }

        if (flags.ProductionEnabled && !battle)
        {
            lines.Add("- Production: use query_production to inspect controlled-hex queues and constraints; use set_build_queue to set one unit type/count for a queue (this replaces existing queue entries). If skipping tools, you may include productionOrders in final JSON.");
        }

        return $"\n\n{HeadingText.Sub(SectionHeadings.ToolUsageGuidance)}\n\n{string.Join('\n', lines)}";
    }

    /// <summary>Writes the introduction of the tools of a battle that has a briefing.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's introduction names plan_route only when planning is on, and has no tails for orders, memory or production.</para>
    /// <para>When to use: By <see cref="Intro"/> for a battle with a briefing.</para>
    /// <para>Expected outcome: The briefing lead and the copy sentences, with a blank line between paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The tool flags</param>
    /// <param name="hasAirUnits">Whether the seat has an air unit</param>
    private static string BattleIntro(ToolFlags flags, bool hasAirUnits)
    {
        const string briefingLead = "Use the Commander's Briefing in the situation message for assessments and possible unit actions.";
        string copy = OptionCopyText.ToolsIntroCopySentence(hasAirUnits, true);
        const string marker = " Never copy a Target Hex";
        int at = copy.IndexOf(marker, StringComparison.Ordinal);
        string lead = at < 0 ? copy : copy[..at];
        string neverCopy = at < 0 ? string.Empty : copy[(at + 1)..];
        if (!flags.PlanningEnabled)
        {
            return $"{briefingLead} {lead}\n\n{neverCopy}\n";
        }

        string[] paragraphs = [$"{briefingLead} When Best Options This Turn lists a target for a sub-unit, copy it and do not call plan_route for it. When it lists none, call plan_route or leave the sub-unit idle. {lead}", neverCopy];
        return string.Join("\n\n", paragraphs.Where(paragraph => paragraph.Length > 0)) + "\n";
    }

    /// <summary>Writes the movement instruction of the answer format.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches where a move destination comes from.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: A sentence run that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The tool flags</param>
    /// <param name="hasBriefing">Whether the host wrote a briefing</param>
    /// <param name="battle">True for a battle, which has no advance row and asks for a reachable code.</param>
    public static string MovementInstruction(ToolFlags flags, bool hasBriefing, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(flags);
        GameLog.Debug("Writing the movement instruction, planning {0}, orders {1}", flags.PlanningEnabled, flags.OrdersEnabled);
        string memorySuffix = flags.MemoryEnabled ? MovementMemorySuffix : string.Empty;
        if (flags.PlanningEnabled)
        {
            string reachable = !battle ? string.Empty : hasBriefing
                ? " Copy a Best Options This Turn approach or move/melee Target Hex for that unit, or plan_route's orderToHexCode, not a guessed adjacent code."
                : " Copy plan_route's orderToHexCode exactly, not a guessed adjacent code.";
            string moveKinds = battle ? "approach or move/melee" : "approach, advance, or move/melee";
            return (hasBriefing
                ? $" For each explicit_move entry: set \"destination\" to a Target Hex from that unit's Best Options This Turn {moveKinds} row (copy the two-character code exactly), or to the exact orderToHexCode from that unit's plan_route result when the dest is not listed there."
                : " For each explicit_move entry: set \"destination\" to the exact orderToHexCode from that unit's plan_route result (copy the two-character code exactly).") + reachable;
        }

        if (flags.OrdersEnabled)
        {
            return " You have no movement planning tools: you cannot compute valid one-step explicit_move destinations yourself. Use assign_order in orders[] for standing missions; leave explicit_move / ranged_attack out unless you can copy valid briefing hex codes from the operational map only." + memorySuffix;
        }

        if (flags.FallbackMovementEnabled)
        {
            string hint = flags.MemoryEnabled ? " After your analysis, add memoryUpdates in final JSON if needed. " : string.Empty;
            return hint + "Without planning/standing-order tools, use explicit_move with \"destination\" set only to a move hex from the \"Adjacent cells (fallback)\" list. Omit explicit_move to stay; a destination on the unit's current cell is ignored as already arrived; the unit holds." + memorySuffix;
        }

        return " You have no movement planning tools: submit orders[] without explicit_move unless coordinates are trivially valid from the briefing." + memorySuffix;
    }

    /// <summary>The coordinates paragraphs of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalLatLngPreamble</c>: tells the commander that a battle's cells are two-character tactical codes.</para>
    /// <para>When to use: Under the Coordinates heading of a battle's system prompt.</para>
    /// <para>Expected outcome: Two paragraphs, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleCoordinatesPreamble =
        "Tactical battle map: the enclosing strategic hex's tactical cells plus up to three neighboring rings (cells beyond a regional map's edge are not part of the battle). Positions are two-character tactical briefing hex codes (A\u2013Z and 0\u20139) from the operational map and Unit Status table \u2014 copy exactly; never invent codes. Distances are tactical hex steps where shown.\n\nFinal JSON: use tactical briefing hex codes for cells and enemy sub-unit ids for targetUnitId. Never emit raw H3 strings or latitude/longitude pairs.";

    /// <summary>Writes the line that tells the commander which map it plays on.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map and says how to write cells.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: Two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The name of the map</param>
    /// <param name="resolution">The strategic H3 resolution</param>
    public static string CoordinatesPreamble(string label, int resolution)
    {
        GameLog.Debug("Writing the coordinates preamble of {0}", label);
        return $"{label}, H3 resolution {resolution}. Positions are two-character briefing hex codes (A–Z and 0–9) from the operational map and Unit Status table — copy exactly; never invent codes. Distances are hex counts where shown.\n\nFinal JSON: use briefing hex codes for cells; standing-order pursue uses enemy unit id (targetUnitId). Never emit raw H3 strings or latitude/longitude pairs.";
    }
}
