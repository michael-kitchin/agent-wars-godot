using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Text;

namespace AgentWars.Core.Prompts;

/// <summary>The clauses that vary with the tools a seat has.</summary>
/// <remarks>
/// <para>Purpose: Carries the three clauses that the tool flags decide.</para>
/// <para>When to use: Built by the system prompt from the tool flags.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MovementOrderInstruction">How to choose a move destination</param>
/// <param name="SubmitMemoryClause">How to write memory</param>
/// <param name="ProductionSubmitClause">How to queue production</param>
public sealed record AnswerFormatClauses(string MovementOrderInstruction, string SubmitMemoryClause, string ProductionSubmitClause, HoldFireWording? HoldFire = null);

/// <summary>The Response Format section of the system prompt.</summary>
/// <remarks>
/// <para>Purpose: Teaches the shape of an answer and gives an example.</para>
/// <para>When to use: Read by the system prompt.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AnswerFormatText
{
    /// <summary>The sentence that forbids standing orders in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tactical standing order prohibition, which the actions list and the opening message both end with.</para>
    /// <para>When to use: In the prompt of a battle consultation.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleStandingOrderBan = "Do not emit assign_order or cancel_order for tactical sub-unit ids.";

    /// <summary>The slot of each field in the header line.</summary>
    /// <remarks>
    /// <para>Purpose: Shows each field with a placeholder.</para>
    /// <para>When to use: Read by the header.</para>
    /// <para>Expected outcome: One entry for each field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string> HeaderSlots = new(StringComparer.Ordinal)
    {
        ["strategy"] = "\"strategy\": \"<one-line>\"",
        ["propaganda"] = "\"propaganda\": \"<broadcast>\"",
        ["orders"] = "\"orders\": [ ... ]",
        ["exitBattle"] = "\"exitBattle\": false",
        ["airStrikes"] = "\"airStrikes\": [ ... ]",
        ["ferryOrders"] = "\"ferryOrders\": [ ... ]",
        ["airDrops"] = "\"airDrops\": [ ... ]",
        ["missileLaunches"] = "\"missileLaunches\": [ ... ]",
        ["callbacks"] = "\"callbacks\": [...]",
        ["memoryUpdates"] = "\"memoryUpdates\": [...]",
        ["productionOrders"] = "\"productionOrders\": [...]",
        ["campaignTarget"] = "\"campaignTarget\": \"<optional hex code>\"",
        ["operations"] = "\"operations\": [...]",
        ["posture"] = "\"posture\": \"<posture>\"",
        ["agreementDecisions"] = "\"agreementDecisions\": [...]",
        ["holdAutomaticFireAgainst"] = "\"holdAutomaticFireAgainst\": [...]",
    };

    /// <summary>Writes the list of order actions.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the fields of each action.</para>
    /// <para>When to use: Called when the contract is written.</para>
    /// <para>Expected outcome: An Actions heading, bullets and a closing sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    private static string OrderActionList(EnvelopeGates gates)
    {
        bool standing = gates.IncludeStandingOrderActions && !gates.Battle;
        string moveNoun = gates.Battle ? "beat's march" : "turn's move";
        string rangedReach = gates.Battle ? "every type with a tactical reach, infantry included" : "units with a strategic ranged reach of at least one, never infantry";
        var bullets = new List<string>();
        if (standing)
        {
            string airNote = gates.IncludeAirActions
                ? " Air units never move hex by hex, so \"march\", \"patrol\", and \"pursue\" are rejected for them — use airStrikes for attacks, ferryOrders to reposition, airDrops to land embarked infantry, or a \"defend\" order to keep striking targets in range."
                : string.Empty;
            bullets.Add("- assign_order: include \"order\": { \"type\": \"defend\"|\"march\"|\"pursue\"|\"patrol\"|\"hold_fire\", ... }. Required fields per type: \"march\" needs \"destination\" (one two-character briefing hex code); \"defend\" needs \"defendHex\" (one hex code); \"patrol\" needs \"waypoints\" (an array of two or more hex codes, visited in order then looped — a single \"destination\" is not a valid patrol); \"pursue\" needs \"targetUnitId\" (an enemy unit id string); \"hold_fire\" needs no extra fields." + airNote);
            bullets.Add("- cancel_order");
        }

        bullets.Add($"- explicit_move: include \"destination\": briefing hex code for this {moveNoun}; auto-debarks embarked cargo before marching.");
        bullets.Add($"- ranged_attack: include exactly one of targetHexCode or targetUnitId; {rangedReach}.");
        if (gates.IncludeNavalActions)
        {
            bullets.Add("- transport_move: include \"navalUnitId\" and \"destination\" hex code.");
        }

        if (gates.IncludeNavalActions || gates.IncludeAirActions)
        {
            bullets.Add("- disembark: include \"unitId\" and \"destination\" hex code — clears cargo assignment then moves in one action.");
            bullets.Add("- embark: include \"unitId\" and \"navalUnitId\".");
        }

        string tail = gates.Battle
            ? BattleStandingOrderBan
            : standing
            ? "assign_order place fields are operational-map briefing hex codes, not plan_route orderToHexCode; they may be multi-turn goals. Best Options Target Hexes are this-turn dests only."
            : "Best Options Target Hexes are this-turn dests only.";
        return $"Actions:\n\n{string.Join('\n', bullets)}\n\n{tail}";
    }

    /// <summary>Writes the answer contract.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches every field of the answer and its limits.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: Paragraphs joined by a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    /// <param name="clauses">The clauses that vary with the tools</param>
    /// <param name="structuredOutputs">Whether the model is held to a JSON schema</param>
    public static string Contract(EnvelopeGates gates, AnswerFormatClauses clauses, bool structuredOutputs)
    {
        ArgumentNullException.ThrowIfNull(gates);
        ArgumentNullException.ThrowIfNull(clauses);
        GameLog.Debug("Writing the answer contract, structured {0}", structuredOutputs);
        ImmutableArray<string> fields = EnvelopeContract.Fields(gates);
        string period = gates.Battle ? "beat" : "turn";
        string header = $"Submit your final JSON only (one compact JSON object, no markdown fence, no extra whitespace, no comments): {{ {string.Join(", ", fields.Select(field => HeaderSlots[field]))} }}.";
        string[] strict =
        [
            "Strict schema: top-level must be a JSON object with \"strategy\" (string), \"propaganda\" (string), and \"orders\" (array); do not return a top-level array.",
            $"The \"strategy\" field is a one-line summary of your plan for this {period}.",
            PropagandaRuleText.FieldParagraph(period),
        ];
        string air = gates.IncludeAirActions
            ? "Top-level air actions: airStrikes[] entries use { \"unitId\" or \"unitIds\", exactly one of \"targetHexCode\" or \"targetUnitId\", \"targetType\": \"units\"|\"urban\"|\"airport\"|\"seaport\" }, ferryOrders[] entries use { \"unitId\" or \"unitIds\", \"destination\": \"<hex code>\" }, airDrops[] entries use { \"unitId\" or \"unitIds\", \"destination\": \"<hex code>\" }. Always send \"airStrikes\", as [] only when no air unit should strike. Always send \"ferryOrders\", as [] only when no air unit should ferry. Always send \"airDrops\", as [] only when no air unit should drop its infantry. "
            : string.Empty;
        string missile = gates.IncludeMissileActions
            ? "Top-level missile launches: missileLaunches[] entries use { \"unitId\" or \"unitIds\", \"targetHexCode\" }; each missile launches once and is spent. Always send \"missileLaunches\", as [] only when no missile should launch. "
            : string.Empty;
        string memoryLimits = gates.IncludeMemoryUpdates ? EnvelopeContract.MemoryWriteLimits() : string.Empty;
        string memory = string.Join(' ', new[] { clauses.SubmitMemoryClause, memoryLimits }.Select(part => part.Trim()).Where(part => part.Length > 0));
        string campaign = gates.IncludeCampaignTarget
            ? "Optional \"campaignTarget\": the hex code of an enemy city for your ground campaign, as a string. Omit it to keep the target. Sending the current target does not restart its phase. The engine keeps your target until you take it, it stops being an enemy city, or no ground unit can reach it by land or by a campaign lift. An unknown or unreachable city is dropped."
            : string.Empty;
        string operations = gates.IncludeOperations
            ? "Optional \"operations\": launch or cancel an operation. To launch a row of Operation Options, add {\"action\":\"launch\",\"option\":\"<letter>\"}. To launch against a city that is not listed, add {\"action\":\"launch\",\"objective\":\"<hex code>\",\"method\":\"land\"}, \"sea\", or \"air\"; the engine builds the operation if your free units can reach it, and the next briefing says why if they cannot. To call one off, add {\"action\":\"cancel\",\"id\":\"<operation id>\"} with an id from the Active Operations section. At most one launch per turn. Omit the array to change nothing. A land launch gives your ground campaign a new target, the same as \"campaignTarget\"."
            : string.Empty;
        string posture = gates.IncludePosture
            ? string.Create(CultureInfo.InvariantCulture, $"Required \"posture\": one of {EnvelopeContract.PostureNames()}. Send your current posture to keep it. A new posture holds for {Campaigns.Postures.MinHoldTurns} turns before it can change; the Posture section of the briefing says when.")
            : string.Empty;
        var paragraphs = new List<string>();
        if (!structuredOutputs)
        {
            paragraphs.Add(header);
        }

        paragraphs.AddRange(structuredOutputs ? strict[1..] : strict);
        paragraphs.Add($"The \"orders\" array is processed in list order. Each entry includes \"action\" and \"unitId\" or \"unitIds\" (copy several ids from one Best Options row into unitIds instead of one object per unit).");
        paragraphs.Add(OrderActionList(gates));
        paragraphs.Add(air.Trim());
        paragraphs.Add(missile.Trim());
        paragraphs.AddRange(EnvelopeContract.InvalidOutputRules(gates, structuredOutputs).Split("\n\n"));
        paragraphs.Add(clauses.MovementOrderInstruction.Trim());
        paragraphs.AddRange(EnvelopeContract.CallbackContract(gates.Battle).Split("\n\n"));
        paragraphs.Add(campaign);
        paragraphs.Add(operations);
        paragraphs.Add(posture);
        paragraphs.Add(gates.IncludeAgreementDecisions ? DiplomacyRuleText.DecisionsParagraph : string.Empty);
        paragraphs.Add(HoldAutomaticFireAgainstRuleText.Paragraph(clauses.HoldFire, period));
        paragraphs.Add(memory);
        paragraphs.AddRange(clauses.ProductionSubmitClause.Split("\n\n"));
        return string.Join("\n\n", paragraphs.Select(part => part.Trim()).Where(part => part.Length > 0));
    }

    /// <summary>Writes the example answer.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the shape of a good answer with placeholders.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: A sentence and one line of compact JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the example</param>
    public static string Example(EnvelopeGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the example answer");
        bool standing = gates.IncludeStandingOrderActions && !gates.Battle;
        JsonArray orders = gates.Battle
            ?
            [
                new JsonObject { ["action"] = "explicit_move", ["unitIds"] = new JsonArray("a1-t1-s1", "a1-t1-s2"), ["destination"] = "CD" },
                new JsonObject { ["action"] = "ranged_attack", ["unitIds"] = new JsonArray("a1-t1-s1", "a1-t1-s2"), ["targetUnitId"] = "h1-i1-s1" },
            ]
            : standing
            ?
            [
                new JsonObject { ["action"] = "assign_order", ["unitId"] = "a1-i1", ["order"] = new JsonObject { ["type"] = "march", ["destination"] = "CD" } },
                new JsonObject { ["action"] = "assign_order", ["unitId"] = "a1-n2", ["order"] = new JsonObject { ["type"] = "patrol", ["waypoints"] = new JsonArray("CD", "CF") } },
                new JsonObject { ["action"] = "explicit_move", ["unitIds"] = new JsonArray("a1-t1", "a1-t3"), ["destination"] = "CF" },
                new JsonObject { ["action"] = "ranged_attack", ["unitId"] = "a1-n1", ["targetUnitId"] = "h1-i1" },
            ]
            :
            [
                new JsonObject { ["action"] = "explicit_move", ["unitIds"] = new JsonArray("a1-t1", "a1-t3"), ["destination"] = "CD" },
                new JsonObject { ["action"] = "ranged_attack", ["unitIds"] = new JsonArray("a1-n1"), ["targetUnitId"] = "h1-i1" },
            ];
        var example = new JsonObject();
        foreach (string field in EnvelopeContract.Fields(new EnvelopeGates(gates.IncludeAirActions, gates.IncludeMemoryUpdates, gates.IncludeProductionOrders) { IncludeMissileActions = gates.IncludeMissileActions, IncludeStandingOrderActions = standing, Battle = gates.Battle, IncludeExitBattle = gates.IncludeExitBattle }))
        {
            switch (field)
            {
                case "strategy": example["strategy"] = gates.Battle ? "Close with observed enemies this beat using explicit moves and fire." : "Close with observed enemies and keep production moving."; break;
                case "propaganda": example["propaganda"] = "<one new broadcast to your people, in your own voice>"; break;
                case "orders": example["orders"] = orders; break;
                case "exitBattle": example["exitBattle"] = false; break;
                case "airStrikes": example["airStrikes"] = new JsonArray(); break;
                case "ferryOrders": example["ferryOrders"] = new JsonArray(); break;
                case "airDrops": example["airDrops"] = new JsonArray(); break;
                case "missileLaunches": example["missileLaunches"] = EnvelopeContract.ExampleMissileLaunches(); break;
                case "callbacks": example["callbacks"] = EnvelopeContract.ExampleCallbacks(); break;
                case "memoryUpdates": example["memoryUpdates"] = EnvelopeContract.ExampleMemoryUpdates(); break;
                case "productionOrders": example["productionOrders"] = EnvelopeContract.ExampleProductionOrders(); break;
                default: break;
            }
        }

        return "Example (illustrative only — use briefing hex codes and unit ids from this operational map, not these placeholders). Emit compact JSON with no markdown fence:\n" + ReferenceJson.Write(example);
    }
}
