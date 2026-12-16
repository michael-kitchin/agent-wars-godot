using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>The one line that the prompt gives each tool.</summary>
/// <remarks>
/// <para>Purpose: Keeps the listed tools' wording in the reference's order.</para>
/// <para>When to use: Read by the Available Tools section.</para>
/// <para>Expected outcome: Static members.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ToolPromptLines
{
    /// <summary>The sentence about naval routes.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that a ship may route to a land hex.</para>
    /// <para>When to use: Dropped when the seat has no ship.</para>
    /// <para>Expected outcome: A sentence that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalPlanRouteSuffix = " For naval units, you may pass a land unit's briefing hex code as destination; the route will be to the nearest water/coastal hex to that position so the naval can get in range.";

    /// <summary>The sentence about air routes.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that an air route is an airport chain.</para>
    /// <para>When to use: Dropped when the seat has no air unit.</para>
    /// <para>Expected outcome: A sentence that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AirPlanRouteSuffix = " For an air unit, the result is the airport chain to that airport and its hop count; copy its orderToHexCode into ferryOrders.destination, not explicit_move.";

    /// <summary>The hint for moving a ship toward a land target.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches to copy a listed hex or route.</para>
    /// <para>When to use: Read by the combat rules.</para>
    /// <para>Expected outcome: A sentence that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalPlanRouteLandTargetHint = " To move a naval unit toward a land target, copy a Best Options Target Hex for that naval unit if listed; otherwise call plan_route with that land unit's briefing hex code as the destination.";

    /// <summary>The lines that a battle writes in place of the shared ones.</summary>
    /// <remarks>
    /// <para>Purpose: Battle tools follow battle rules (cells, beats, battle range and line of sight), so their lines say so.</para>
    /// <para>When to use: Read by <see cref="For"/> for a battle.</para>
    /// <para>Expected outcome: Two lines. A tool without one keeps its shared line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableDictionary<string, string> BattleLines = ImmutableDictionary.CreateRange(StringComparer.Ordinal,
    [
        KeyValuePair.Create("assess_unit", "assess_unit(unitId, radius?) - Battle briefing on one sub-unit: enemies and friendlies within radius cells, which enemies it can shoot and which can shoot it this beat, whether it can make melee contact this beat, and beats to reach each unit."),
        KeyValuePair.Create("estimate_combat", "estimate_combat(engagementType, attackers, targetHex, defenders?) - Predict a ranged or melee engagement under battle range, terrain, and line-of-sight rules, from beat-start positions. Returns win probability, expected casualties, and an assessment. Does not cover air strikes. Best Options already gives Odds for a listed fight. Use this for a fight the table does not list."),
    ]);

    /// <summary>The tools in the order that the prompt lists them.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the numbering of the list.</para>
    /// <para>When to use: Read by the lines.</para>
    /// <para>Expected outcome: Thirteen names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Order = ["plan_route", "check_distance", "get_map", "rules", "assess_unit", "assess_hex", "estimate_combat", "memory_read", "query_orders", "query_production", "set_build_queue", "query_mercenaries", "hire_mercenaries"];

    /// <summary>Gives the line of one tool.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the tool's call shape and use.</para>
    /// <para>When to use: Called when the tool list is written.</para>
    /// <para>Expected outcome: The line, with the sentences for ships and aircraft dropped when the seat has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The tool's name</param>
    /// <param name="hasNaval">Whether the seat owns a ship</param>
    /// <param name="hasAir">Whether the seat owns an air unit</param>
    public static string For(string name, bool hasNaval, bool hasAir, bool battle = false)
    {
        GameLog.Trace("Writing the prompt line of {0}, battle {1}", name, battle);
        if (battle && BattleLines.TryGetValue(name, out string? line))
        {
            return line;
        }

        return name switch
        {
            "plan_route" => "plan_route(unitId, destination, options?) - Path and orderToHexCode. Skip this tool when the dest is already a Best Options This Turn Target Hex for that unit (copy approach/move/melee into explicit_move, ferry into ferryOrders). Otherwise copy orderToHexCode into explicit_move.destination."
                + (hasNaval ? NavalPlanRouteSuffix : string.Empty) + (hasAir && !battle ? AirPlanRouteSuffix : string.Empty),
            "check_distance" => "check_distance(from, to, unitType) - Quick distance and turn estimate between two hexes. Use to compare options; skip plan_route when the dest is already a Best Options Target Hex for that unit.",
            "get_map" => "get_map(center, radius?) - The map around a cell. Radius is 0 to 8 grid steps, default 2. Use it for cells outside the map in the briefing.",
            "rules" => $"rules(topic) - Full rules for one topic. Topics: {string.Join(", ", RulesTool.Topics)}.",
            "assess_unit" => "assess_unit(unitId, radius?) - Tactical briefing on one of your units: nearby enemies and friendlies, threats, and what you can attack this turn.",
            "assess_hex" => "assess_hex(position, forUnitType?) - Intelligence on a hex: terrain, units present, units in range, chokepoint analysis.",
            "estimate_combat" => "estimate_combat(engagementType, attackers, targetHex, defenders?) - Predict the outcome of a ranged or melee engagement. Returns win probability, expected casualties, and a tactical assessment. Best Options already gives Odds for a listed fight. Use this for a fight the table does not list.",
            "memory_read" => "memory_read(key?, tags?, tier?, all?) - Retrieve memories by key, tag, or tier.",
            "query_orders" => "query_orders(unitId?, all?) - Check standing order statuses.",
            "query_production" => "query_production(hex?, all?) - Read production queue status and available unit types by controlled hex.",
            "set_build_queue" => "set_build_queue(hex, unitType, count) - Set one queue unit type/count and replace any previous entries for that hex.",
            "query_mercenaries" => "query_mercenaries(hex?) - Read your treasury, upkeep, and hire orders, or what you can hire in one cell.",
            "hire_mercenaries" => "hire_mercenaries(action, hex?, unitType?, count?, unitId?, orderId?) - Raise mercenaries in a cell, rehire a Neutral unit, or cancel a hire order. The fee is taken when the order is placed and returned if you cancel it. Orders fill at the end of the turn.",
            _ => throw new ArgumentException($"Unknown tool {name}", nameof(name)),
        };
    }
}
