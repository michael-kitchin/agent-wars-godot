using System.Globalization;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>What the opening message of a consultation reads.</summary>
/// <remarks>
/// <para>Purpose: Carries the facts that decide which sentences the opening message holds.</para>
/// <para>When to use: Built once for each consultation.</para>
/// <para>Expected outcome: A positional record with the three attention flags as init properties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Tools">The tool flags</param>
/// <param name="Envelope">The gates of the answer</param>
/// <param name="HasBriefing">Whether the host wrote a briefing</param>
/// <param name="HasBestOptionsTable">Whether the briefing carries a Best Options table</param>
public sealed record OpeningMessageGates(ToolFlags Tools, EnvelopeGates Envelope, bool HasBriefing, bool HasBestOptionsTable)
{
    /// <summary>Whether the briefing flags production that needs a queue.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the sentence that asks for production orders.</para>
    /// <para>When to use: Read by the opening message.</para>
    /// <para>Expected outcome: True when the Production attention flag is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasProductionAttention { get; init; }

    /// <summary>Whether the briefing lists Campaign Orders.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the sentence that asks for campaign orders.</para>
    /// <para>When to use: Read by the opening message.</para>
    /// <para>Expected outcome: True when the Campaign Orders section is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasCampaignOrders { get; init; }

    /// <summary>Whether the briefing lists Operation Options.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the sentence that asks for a launch.</para>
    /// <para>When to use: Read by the opening message.</para>
    /// <para>Expected outcome: True when the Operation Options section is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasOperationOptions { get; init; }
}

/// <summary>The messages that follow the situation in a consultation.</summary>
/// <remarks>
/// <para>Purpose: Writes the opening request, the request for final orders and the repair request.</para>
/// <para>When to use: Read by the consultation loop.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConsultationText
{
    /// <summary>Writes the opening user message.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model what to do with the briefing and which fields to send.</para>
    /// <para>When to use: Called when a consultation starts.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">What the message reads</param>
    public static string Opening(OpeningMessageGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the opening message, briefing {0}", gates.HasBriefing);
        string fields = string.Join(", ", EnvelopeContract.Fields(gates.Envelope).Select(field => $"\"{field}\""));
        string situation = gates.HasBriefing ? "Use the Commander's Briefing above." : "Use the tools listed above.";
        string ban = gates.Envelope.Battle ? $" {AnswerFormatText.BattleStandingOrderBan}" : string.Empty;
        return $"{situation} {ActionClause(gates)}{ProductionClause(gates)} Then submit JSON with {fields}.{ban}";
    }

    /// <summary>Writes the action clause.</summary>
    /// <remarks>
    /// <para>Purpose: Says how to take moves from the tables or tools.</para>
    /// <para>When to use: Called when the opening message is written.</para>
    /// <para>Expected outcome: One or more sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">What the message reads</param>
    private static string ActionClause(OpeningMessageGates gates)
    {
        ToolFlags tools = gates.Tools;
        bool orders = tools.OrdersEnabled;
        if (tools.PlanningEnabled && gates.HasBriefing && gates.Envelope.Battle)
        {
            return gates.HasBestOptionsTable
                ? "Copy one move or approach row per sub-unit, and one ranged row only when the table lists one for that sub-unit; use the routing tool only for an unlisted destination."
                : "No options are listed this period; use the routing tool for destinations.";
        }

        if (tools.PlanningEnabled && gates.HasBriefing)
        {
            string options = gates.HasBestOptionsTable
                ? "Copy one option row per unit per action into the matching envelope field; use the routing tool only for an unlisted destination."
                : "No options are listed this period; use the routing tool for destinations.";
            string orderless = orders ? " Give the units in the orderless table standing orders." : string.Empty;
            string campaign = orders && gates.HasCampaignOrders ? " Give each unit in Campaign Orders the order its row names." : string.Empty;
            string operation = orders && gates.HasOperationOptions ? " Launch an operation from Operation Options if one is worth its cost." : string.Empty;
            return options + orderless + campaign + operation;
        }

        if (tools.PlanningEnabled)
        {
            return "Use the listed tools to derive destinations; there is no options table.";
        }

        if (orders)
        {
            return "Movement planning is unavailable; issue missions as standing orders in the envelope and leave movement empty.";
        }

        return tools.FallbackMovementEnabled
            ? "Use the fallback adjacent-cell listing above as the only source of move destinations."
            : "Point at the briefing and submit an empty orders array if you have no legal moves.";
    }

    /// <summary>Writes the production clause.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for production orders when the briefing flags them.</para>
    /// <para>When to use: Called when the opening message is written.</para>
    /// <para>Expected outcome: A sentence that begins with a space, or an empty string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">What the message reads</param>
    private static string ProductionClause(OpeningMessageGates gates) =>
        gates.HasBriefing && gates.Tools.ProductionEnabled && gates.HasProductionAttention
            ? " Queue production for every hex named in the Production attention flag."
            : string.Empty;

    /// <summary>Writes the request that follows the last tool round.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model that tools are gone and orders are due.</para>
    /// <para>When to use: Called when the tool rounds run out.</para>
    /// <para>Expected outcome: Two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxToolRounds">The number of rounds the model had</param>
    public static string FinalOrdersRequest(int maxToolRounds)
    {
        GameLog.Debug("Writing the final orders request after {0} rounds", maxToolRounds);
        return string.Create(CultureInfo.InvariantCulture, $"You have used all {maxToolRounds} tool rounds, and tools are no longer available. ") + "Reply now with your final orders as one JSON object in the response format from the system prompt.";
    }

    /// <summary>Writes the request that follows a reply that was not JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the exact shape to send.</para>
    /// <para>When to use: Called when a reply cannot be read.</para>
    /// <para>Expected outcome: Two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    public static string RepairRequest(EnvelopeGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the repair request");
        return "Your previous response was not parseable JSON. Reply now with compact JSON only (no prose, no markdown, no code fences, no extra whitespace) "
            + $"using exactly this top-level object schema: {EnvelopeContract.RepairSchemaText(gates)}. Omit optional arrays when empty.";
    }
}
