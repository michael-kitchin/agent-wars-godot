using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Text;

namespace AgentWars.Core.CommanderTools;

/// <summary>Runs the tool calls of a model against a consultation's workspace.</summary>
/// <remarks>
/// <para>Purpose: Ports the dispatch of <c>requestOrdersToolDispatch.ts</c> and the checks of <c>requestOrdersToolLoop.ts</c> that come before it: a tool that is not enabled, arguments that are not JSON and hex codes that are not on the map.</para>
/// <para>When to use: For each tool call in a consultation, in the order the model made them.</para>
/// <para>Expected outcome: The text the model reads as the tool's answer, written the way the reference's <c>JSON.stringify</c> writes it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ToolRunner
{
    /// <summary>The handler of each tool, by the tool's name.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's dispatch table. Each handler takes the parsed arguments and the workspace and gives the answer object.</para>
    /// <para>When to use: Looked up by <see cref="Run"/> after the enabled-tool and hex checks pass.</para>
    /// <para>Expected outcome: One entry for each tool of the catalog, with ordinal name comparison.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly FrozenDictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>> Tools = new Dictionary<string, Func<JsonNode?, ConsultWorkspace, JsonObject>>(StringComparer.Ordinal)
    {
        ["plan_route"] = RouteTool.Run,
        ["check_distance"] = DistanceTool.Run,
        ["get_map"] = MapTool.Run,
        ["rules"] = (arguments, workspace) => RulesTool.Run(arguments, workspace.Map.Profile.Rules, workspace.State.Settings.Bonuses),
        ["assess_unit"] = AssessUnitTool.Run,
        ["assess_hex"] = AssessHexTool.Run,
        ["estimate_combat"] = EstimateCombatTool.Run,
        ["memory_read"] = MemoryTool.Run,
        ["query_orders"] = OrdersTool.Run,
        ["query_production"] = ProductionTools.QueryProduction,
        ["set_build_queue"] = ProductionTools.SetBuildQueue,
        ["query_mercenaries"] = MercenaryTools.QueryMercenaries,
        ["hire_mercenaries"] = MercenaryTools.HireMercenaries,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The tools that answer in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each tool name to its battle form. assess_hex is offered by no battle group but still answers the reference's refusal if a model names it.</para>
    /// <para>When to use: Looked up when the workspace holds a battle view.</para>
    /// <para>Expected outcome: One entry for each tool that has a battle form.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly FrozenDictionary<string, Func<JsonNode?, BattleView, JsonObject>> BattleTools = new Dictionary<string, Func<JsonNode?, BattleView, JsonObject>>(StringComparer.Ordinal)
    {
        ["plan_route"] = BattleRouteTool.PlanRoute,
        ["check_distance"] = BattleRouteTool.CheckDistance,
        ["get_map"] = BattleMapTool.Run,
        ["rules"] = (arguments, view) => RulesTool.Run(arguments, view.Context.Map.Profile.Rules, view.Context.State.Settings.Bonuses, true),
        ["assess_unit"] = BattleAssessTool.Run,
        ["assess_hex"] = (_, _) => ToolArguments.Error("assess_hex is not available during tactical battles."),
        ["estimate_combat"] = BattleEstimateTool.Run,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Runs one tool call.</summary>
    /// <remarks>
    /// <para>Purpose: A call to a tool that is not enabled gets the reference's refusal. Arguments that do not parse as JSON count as an empty object, so the tool answers with its own usage error. A hex code of the right shape that is not on the map refuses the whole call. A tool that throws answers with an error, as the reference's tools do, so the model can go on without it.</para>
    /// <para>When to use: For each tool call of a model.</para>
    /// <para>Expected outcome: The answer as JSON text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="enabledTools">The names of the tools the model was offered.</param>
    /// <param name="toolName">The tool the model called.</param>
    /// <param name="argumentsText">The arguments as the model wrote them.</param>
    public static string Run(ConsultWorkspace workspace, IReadOnlySet<string> enabledTools, string toolName, string? argumentsText)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(enabledTools);
        ArgumentNullException.ThrowIfNull(toolName);
        if (!enabledTools.Contains(toolName))
        {
            return ReferenceJson.Write(ToolArguments.Error($"Tool {toolName} is disabled."));
        }

        // Logged only here, because a name that is not enabled is the model's own text.
        GameLog.Debug("Running the tool {0}", toolName);
        Func<JsonNode?, ConsultWorkspace, JsonObject> tool = workspace.Battle is not null
            ? BattleTool(toolName)
            : Tools.TryGetValue(toolName, out Func<JsonNode?, ConsultWorkspace, JsonObject>? found)
                ? found
                : (_, _) => ToolArguments.Error($"Unknown tool: {toolName}");
        return Execute(workspace, toolName, argumentsText, tool);
    }

    /// <summary>Runs one tool function behind the fault guard.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the checks and the guard that wrap every tool, apart from the lookup, so that a test can hand in a tool that throws.</para>
    /// <para>When to use: By <see cref="Run"/> once the tool is known to be enabled, and by tests of the guard.</para>
    /// <para>Expected outcome: The answer as JSON text, the refusal for an unknown hex code, or the internal-error answer when the tool throws. The exception goes to the log and never into the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="toolName">The tool the model called.</param>
    /// <param name="argumentsText">The arguments as the model wrote them.</param>
    /// <param name="tool">The function to call with the parsed arguments.</param>
    internal static string Execute(ConsultWorkspace workspace, string toolName, string? argumentsText, Func<JsonNode?, ConsultWorkspace, JsonObject> tool)
    {
        try
        {
            JsonNode? arguments = Parse(argumentsText);
            JsonObject? refused = workspace.Battle is { } battle
                ? ToolHexCodes.Gate(toolName, arguments, code => battle.Area.TryCell(code) is not null)
                : ToolHexCodes.Gate(toolName, arguments, workspace.View.Codes);
            if (refused is not null)
            {
                return ReferenceJson.Write(refused);
            }

            return ReferenceJson.Write(tool(arguments, workspace));
        }
#pragma warning disable CA1031 // A fault in one tool must not cost the seat its whole consultation.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The tool {0} failed for {1}", toolName, workspace.Seat);
            return ReferenceJson.Write(ToolArguments.Error("The tool failed due to an internal error."));
        }
    }

    /// <summary>Finds the battle form of a tool.</summary>
    /// <remarks>
    /// <para>Purpose: Binds a battle tool to the workspace's battle view.</para>
    /// <para>When to use: When the workspace holds a battle.</para>
    /// <para>Expected outcome: The tool, or one that answers the unknown tool refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="toolName">The tool that was named</param>
    private static Func<JsonNode?, ConsultWorkspace, JsonObject> BattleTool(string toolName) =>
        BattleTools.TryGetValue(toolName, out Func<JsonNode?, BattleView, JsonObject>? found)
            ? (arguments, workspace) => found(arguments, workspace.Battle ?? throw new InvalidOperationException("The workspace holds no battle."))
            : (_, _) => ToolArguments.Error($"Unknown tool: {toolName}");

    /// <summary>Reads the arguments of a call.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>JSON.parse(arguments || '{}')</c> with its fallback to an empty object when the text is not JSON.</para>
    /// <para>When to use: By <see cref="Execute"/>.</para>
    /// <para>Expected outcome: The parsed value, which may be null for the text <c>null</c>, or an empty object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static JsonNode? Parse(string? text)
    {
        try
        {
            return ReplyJson.ParseNode(string.IsNullOrEmpty(text) ? "{}" : text);
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }
}
