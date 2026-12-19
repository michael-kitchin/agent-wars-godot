using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>The tool switches that decide which parts of the prompt are written.</summary>
/// <remarks>
/// <para>Purpose: Turns a list of tool names into the flags that the prompt text reads.</para>
/// <para>When to use: Built once for each consultation.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="PlanningEnabled">Whether a routing tool is listed</param>
/// <param name="AssessmentEnabled">Whether an assessment tool is listed</param>
/// <param name="EstimationEnabled">Whether the combat estimate is listed</param>
/// <param name="OrdersEnabled">Whether the order query is listed</param>
/// <param name="MemoryEnabled">Whether the memory read is listed</param>
/// <param name="ProductionEnabled">Whether a production tool is listed</param>
public sealed record ToolFlags(bool PlanningEnabled, bool AssessmentEnabled, bool EstimationEnabled, bool OrdersEnabled, bool MemoryEnabled, bool ProductionEnabled)
{
    /// <summary>Whether the seat has neither a routing tool nor orders.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the adjacent cell fallback wording.</para>
    /// <para>When to use: Read by the movement instruction.</para>
    /// <para>Expected outcome: True when planning and orders are both off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FallbackMovementEnabled => !PlanningEnabled && !OrdersEnabled;
}

/// <summary>One group of tools that a match may switch on or off.</summary>
/// <remarks>
/// <para>Purpose: Names the tools of a group.</para>
/// <para>When to use: Read by the registry.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The group's identifier</param>
/// <param name="Label">The group's label</param>
/// <param name="ToolNames">The tools of the group</param>
public sealed record ToolGroup(string Id, string Label, ImmutableArray<string> ToolNames);

/// <summary>The registry of the commander's tool groups.</summary>
/// <remarks>
/// <para>Purpose: Maps group ids to tool names, in the reference's order.</para>
/// <para>When to use: Read by the prompt, the tool list and the consultation.</para>
/// <para>Expected outcome: Static members.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ToolGroups
{
    /// <summary>The routing tools.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tools of the planning group.</para>
    /// <para>When to use: Read by the flags.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Pathfinding = ["plan_route", "check_distance"];

    /// <summary>The reference tools.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tools that print rules and maps.</para>
    /// <para>When to use: Read by the planning group.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Reference = ["get_map", "rules"];

    /// <summary>The assessment tools.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tools that brief a unit or a hex.</para>
    /// <para>When to use: Read by the flags.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Assessment = ["assess_unit", "assess_hex"];

    /// <summary>The combat estimate tool.</summary>
    /// <remarks>
    /// <para>Purpose: Names the one estimation tool.</para>
    /// <para>When to use: Read by the flags.</para>
    /// <para>Expected outcome: One name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Estimation = ["estimate_combat"];

    /// <summary>The memory tool.</summary>
    /// <remarks>
    /// <para>Purpose: Names the one memory tool.</para>
    /// <para>When to use: Read by the flags.</para>
    /// <para>Expected outcome: One name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Memory = ["memory_read"];

    /// <summary>The order tool.</summary>
    /// <remarks>
    /// <para>Purpose: Names the one order query.</para>
    /// <para>When to use: Read by the flags.</para>
    /// <para>Expected outcome: One name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Orders = ["query_orders"];

    /// <summary>The production tools.</summary>
    /// <remarks>
    /// <para>Purpose: Names the queue tools.</para>
    /// <para>When to use: Read by the flags.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Production = ["query_production", "set_build_queue"];

    /// <summary>The mercenary tools.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hire tools, which ride with the production group.</para>
    /// <para>When to use: Read by the registry.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Mercenary = ["query_mercenaries", "hire_mercenaries"];

    /// <summary>The id of the precomputation group.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation counts its precomputed assessments under this group, which has no tools.</para>
    /// <para>When to use: By the registry and by the consultation's counts.</para>
    /// <para>Expected outcome: The text precomputation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PrecomputationId = "precomputation";

    /// <summary>The registry.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the groups in the reference's order.</para>
    /// <para>When to use: Read by the group lookups.</para>
    /// <para>Expected outcome: Seven groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<ToolGroup> Registry =
    [
        new(PrecomputationId, "Precomputation", []),
        new("planning", "Planning", [.. Pathfinding, .. Reference]),
        new("assessment", "Assessment", Assessment),
        new("estimation", "Estimation", Estimation),
        new("memory", "Memory", Memory),
        new("orders", "Orders", Orders),
        new("production", "Production", [.. Production, .. Mercenary]),
    ];

    /// <summary>Lists the tools of the enabled groups.</summary>
    /// <remarks>
    /// <para>Purpose: Turns group ids into tool names in registry order.</para>
    /// <para>When to use: Called when a consultation picks its tools.</para>
    /// <para>Expected outcome: The tool names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enabledGroupIds">The ids of the enabled groups</param>
    public static ImmutableArray<string> NamesForGroups(IEnumerable<string> enabledGroupIds)
    {
        ArgumentNullException.ThrowIfNull(enabledGroupIds);
        HashSet<string> set = [.. enabledGroupIds];
        return [.. Registry.Where(group => set.Contains(group.Id)).SelectMany(group => group.ToolNames)];
    }

    /// <summary>Lists every tool of every group.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the default when no list was requested.</para>
    /// <para>When to use: Called when a consultation picks its tools.</para>
    /// <para>Expected outcome: The tool names in registry order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> AllNames() => [.. Registry.SelectMany(group => group.ToolNames)];

    /// <summary>Picks the tools of a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Drops the assessment and estimation tools when the host writes the briefing.</para>
    /// <para>When to use: Called when a consultation starts.</para>
    /// <para>Expected outcome: The tool names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="requested">The requested tools, or null for all</param>
    /// <param name="usePrecomputation">Whether the host writes the briefing</param>
    /// <param name="battle">Whether the consultation is in a battle, which drops the tools that have no battle form</param>
    public static ImmutableArray<string> ForConsult(IReadOnlyList<string>? requested, bool usePrecomputation, bool battle = false)
    {
        GameLog.Debug("Picking the consultation tools, precomputed {0}, battle {1}", usePrecomputation, battle);
        ImmutableArray<string> basis = requested is null ? AllNames() : [.. requested];
        if (usePrecomputation)
        {
            HashSet<string> excluded = [.. Assessment, .. Estimation];
            basis = [.. basis.Where(name => !excluded.Contains(name))];
        }

        return battle ? ForBattle(basis) : basis;
    }

    /// <summary>The tool groups that a battle never offers.</summary>
    /// <remarks>
    /// <para>Purpose: Memory, standing orders and production are strategic-turn concepts with no meaning inside a battle beat.</para>
    /// <para>When to use: Read by <see cref="ForBattle"/>.</para>
    /// <para>Expected outcome: Three group ids.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> BattleExcludedGroups = ["memory", "orders", "production"];

    /// <summary>The tools that a battle never offers even when their group is on.</summary>
    /// <remarks>
    /// <para>Purpose: <c>assess_hex</c> has no battle form, while the rest of its group does.</para>
    /// <para>When to use: Read by <see cref="ForBattle"/>.</para>
    /// <para>Expected outcome: One tool name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> BattleExcludedTools = ["assess_hex"];

    /// <summary>Narrows a tool list to the tools that work in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>filterToolNamesForTacticalBattle</c>. A battle honors the toggles for planning, assessment and estimation, and drops what has no battle form.</para>
    /// <para>When to use: When a battle consultation picks its tools.</para>
    /// <para>Expected outcome: The input order, without the tools of the excluded groups and the excluded tools. A tool in no group stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="toolNames">The tool names</param>
    public static ImmutableArray<string> ForBattle(IEnumerable<string> toolNames)
    {
        ArgumentNullException.ThrowIfNull(toolNames);
        GameLog.Trace("Narrowing the tools of a battle");
        HashSet<string> excluded = [.. BattleExcludedTools, .. Registry.Where(group => BattleExcludedGroups.Contains(group.Id)).SelectMany(group => group.ToolNames)];
        return [.. toolNames.Where(name => !excluded.Contains(name))];
    }

    /// <summary>Turns a list of tool names into flags.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the prompt which parts to write.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: The flags; with no list every tool counts as enabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enabledToolNames">The tool names, or null for all</param>
    public static ToolFlags FlagsFor(IEnumerable<string>? enabledToolNames)
    {
        HashSet<string> set = enabledToolNames is null ? [.. AllNames()] : [.. enabledToolNames];
        bool Has(ImmutableArray<string> names) => names.Any(set.Contains);
        return new ToolFlags(Has(Pathfinding), Has(Assessment), Has(Estimation), Has(Orders), Has(Memory), Has(Production));
    }
}
