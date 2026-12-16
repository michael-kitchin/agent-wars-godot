using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Text;

namespace AgentWars.Core.Prompts;

/// <summary>The fields an answer may carry, as the system prompt names them.</summary>
/// <remarks>
/// <para>Purpose: Keeps the gates of the answer's shape in one record.</para>
/// <para>When to use: Built once for each consultation by the system prompt.</para>
/// <para>Expected outcome: A positional record with init properties for the optional fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IncludeAirActions">Whether the seat owns an air unit</param>
/// <param name="IncludeMemoryUpdates">Whether the memory tools are listed</param>
/// <param name="IncludeProductionOrders">Whether the production tools are listed</param>
public sealed record EnvelopeGates(bool IncludeAirActions, bool IncludeMemoryUpdates, bool IncludeProductionOrders)
{
    /// <summary>Whether the seat owns a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the missile launches field.</para>
    /// <para>When to use: Read by the field list.</para>
    /// <para>Expected outcome: True when the seat has a missile unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeMissileActions { get; init; }

    /// <summary>Whether standing orders are issued.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on assign and cancel.</para>
    /// <para>When to use: Read by the order actions.</para>
    /// <para>Expected outcome: True when the order tools are listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeStandingOrderActions { get; init; } = true;

    /// <summary>Whether the seat owns a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the sealift actions.</para>
    /// <para>When to use: Read by the order actions.</para>
    /// <para>Expected outcome: True when the seat has a naval unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeNavalActions { get; init; } = true;

    /// <summary>Whether the answer may name a campaign target.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the campaignTarget field.</para>
    /// <para>When to use: Read by the field list.</para>
    /// <para>Expected outcome: True in a campaign match with orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeCampaignTarget { get; init; }

    /// <summary>Whether the answer may launch operations.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the operations field.</para>
    /// <para>When to use: Read by the field list.</para>
    /// <para>Expected outcome: True when orders are on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeOperations { get; init; }

    /// <summary>Whether the answer names a posture.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the posture field.</para>
    /// <para>When to use: Read by the field list.</para>
    /// <para>Expected outcome: True when orders are on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludePosture { get; init; }

    /// <summary>Whether the answer may record decisions about agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the agreement decisions field.</para>
    /// <para>When to use: Read by the field list and by the paragraph that teaches the field.</para>
    /// <para>Expected outcome: True while agreements are in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeAgreementDecisions { get; init; }

    /// <summary>Whether the answer is a battle's.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's answer has no standing orders, memory, production, missile, campaign, operation, posture or agreement fields.</para>
    /// <para>When to use: Set for a consultation in a tactical battle.</para>
    /// <para>Expected outcome: False for the strategic answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Battle { get; init; }

    /// <summary>Whether the answer may carry <c>exitBattle</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Only a battle between two commanders that may end early asks for the field.</para>
    /// <para>When to use: Set for a battle in which the commander may ask to leave.</para>
    /// <para>Expected outcome: False leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeExitBattle { get; init; }
}

/// <summary>The shape of an answer and the clauses that teach it.</summary>
/// <remarks>
/// <para>Purpose: Gives the system prompt, the repair request and the answer schema one list of fields.</para>
/// <para>When to use: Read by the answer format text, the repair request and the schema.</para>
/// <para>Expected outcome: Static members.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EnvelopeContract
{
    /// <summary>The fields of an answer in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the order in which the prompt and the schema name fields.</para>
    /// <para>When to use: Read by the field filter.</para>
    /// <para>Expected outcome: Sixteen names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> FieldOrder =
    [
        "strategy", "propaganda", "orders", "exitBattle", "airStrikes", "ferryOrders", "airDrops", "missileLaunches",
        "callbacks", "memoryUpdates", "productionOrders", "campaignTarget", "operations", "posture", "agreementDecisions", "holdAutomaticFireAgainst",
    ];

    /// <summary>Picks the fields that the gates allow.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the field order of the reference.</para>
    /// <para>When to use: Called wherever the answer's shape is written.</para>
    /// <para>Expected outcome: The allowed field names in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    public static ImmutableArray<string> Fields(EnvelopeGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Picking the envelope fields");
        return [.. FieldOrder.Where(field => field switch
        {
            "strategy" or "propaganda" or "orders" or "callbacks" or "holdAutomaticFireAgainst" => true,
            "exitBattle" => gates.IncludeExitBattle,
            "airStrikes" or "ferryOrders" or "airDrops" => gates.IncludeAirActions,
            "missileLaunches" => !gates.Battle && gates.IncludeMissileActions,
            "memoryUpdates" => !gates.Battle && gates.IncludeMemoryUpdates,
            "productionOrders" => !gates.Battle && gates.IncludeProductionOrders,
            "campaignTarget" => !gates.Battle && gates.IncludeCampaignTarget,
            "operations" => !gates.Battle && gates.IncludeOperations,
            "posture" => !gates.Battle && gates.IncludePosture,
            "agreementDecisions" => !gates.Battle && gates.IncludeAgreementDecisions,
            _ => false,
        })];
    }

    /// <summary>Builds the gates of a consultation's answer from what the seat has and what its tools allow.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the prompt text and the answer schema on the same gates.</para>
    /// <para>When to use: Called by the system prompt and the schema's caller.</para>
    /// <para>Expected outcome: Gates with the campaign, operation and posture fields on when orders are on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The tool flags</param>
    /// <param name="hasAir">Whether the seat owns an air unit</param>
    /// <param name="hasNaval">Whether the seat owns a ship</param>
    /// <param name="hasMissile">Whether the seat owns a missile</param>
    public static EnvelopeGates GatesFor(ToolFlags flags, bool hasAir, bool hasNaval, bool hasMissile, bool agreementDecisions = false)
    {
        ArgumentNullException.ThrowIfNull(flags);
        return new EnvelopeGates(hasAir, flags.MemoryEnabled, flags.ProductionEnabled)
        {
            IncludeMissileActions = hasMissile,
            IncludeStandingOrderActions = flags.OrdersEnabled,
            IncludeNavalActions = hasNaval,
            IncludeCampaignTarget = flags.OrdersEnabled,
            IncludeOperations = flags.OrdersEnabled,
            IncludePosture = flags.OrdersEnabled,
            IncludeAgreementDecisions = agreementDecisions,
        };
    }

    /// <summary>Lists the order actions that an answer may carry.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the prompt and the schema one list.</para>
    /// <para>When to use: Called when the answer schema is written.</para>
    /// <para>Expected outcome: The action names in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="includeNaval">Whether ship actions are legal</param>
    /// <param name="includeStanding">Whether standing orders are legal</param>
    /// <param name="includeAir">Whether an air unit may embark</param>
    public static ImmutableArray<string> LegalOrderActions(bool includeNaval, bool includeStanding, bool includeAir)
    {
        GameLog.Trace("Listing the legal order actions");
        string[] shared = ["explicit_move", "ranged_attack", "embark", "transport_move", "disembark"];
        IEnumerable<string> actions = includeStanding ? ["assign_order", "cancel_order", .. shared] : shared;
        return [.. actions.Where(action => action switch
        {
            "transport_move" => includeNaval,
            "embark" or "disembark" => includeNaval || includeAir,
            _ => true,
        })];
    }

    /// <summary>Writes the clause that lists what makes an answer invalid.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the drops and limits of the order reader.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: One or two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    /// <param name="omitSchemaRestatement">Whether the schema sentences are left out</param>
    public static string InvalidOutputRules(EnvelopeGates gates, bool omitSchemaRestatement)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the invalid output rules, schema omitted {0}", omitSchemaRestatement);
        string[] shared =
        [
            "The top level must be a JSON object; a top-level array is invalid.",
            "Do not use top-level movementOrders or rangedAttacks (legacy).",
            "An entry missing a required field is dropped without comment.",
            gates.IncludeAirActions
                ? "More than one ranged or air action for the same unit in the same period is not honoured."
                : "More than one ranged action for the same unit in the same period is not honoured.",
            "Raw H3 strings and latitude/longitude pairs are never valid field values.",
            "Friendly stacking is legal; a cell holding an enemy is legal as move/melee contact.",
        ];
        var rest = new List<string>(shared[2..]);
        if (gates.Battle)
        {
            rest.Add("Memory updates and production orders are not accepted this beat.");
            rest.Add("Strategic hex codes are never valid field values this beat.");
            rest.Add("An explicit_move to the sub-unit's current cell is ignored as already arrived; the unit holds.");
        }
        else
        {
            rest.Add("A march or explicit_move to the unit's current cell is ignored as already arrived; the unit holds.");
            if (gates.IncludeAirActions)
            {
                rest.Add("Air units cannot be given march, patrol, or pursue orders.");
            }

            if (gates.IncludeMissileActions)
            {
                rest.Add("Missiles cannot be given march, patrol, pursue, defend, or ranged orders; use missileLaunches.");
            }

            rest.Add("Infantry cannot be given a strategic ranged_attack.");
        }

        string drops = string.Join(' ', rest);
        return omitSchemaRestatement ? drops : $"{shared[0]} {shared[1]}\n\n{drops}";
    }

    /// <summary>Writes the clause that teaches callbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that each answer replaces the list, and which events exist.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: Two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">True for the contract of a battle, whose subscriptions name sub-units and end with the battle.</param>
    public static string CallbackContract(bool battle = false)
    {
        GameLog.Debug("Writing the callback contract, battle {0}", battle);
        const string replaceRule = "Each response replaces the whole callbacks list; omit the array or send [] to clear every subscription.";
        string lead = battle
            ? "Include optional \"callbacks\" for re-consultation: use tactical sub-unit ids (not strategic parent ids) for unit-scoped events (e.g. unit_destroyed, unit_engaged); subscriptions are evaluated after each tactical beat when event-driven mode is on and are cleared when the battle ends. " + replaceRule
            : "Include optional \"callbacks\" for re-consultation planning. " + replaceRule;
        return lead + "\n\n" + CallbackVocabularyText.Clause(battle);
    }

    /// <summary>Writes the clause that gives the limits of a memory write.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the key and content limits.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: One sentence run that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string MemoryWriteLimits()
    {
        GameLog.Debug("Writing the memory write limits");
        return $" Memory write keys are at most {MemoryLimits.KeyMaxLength} characters and may contain only letters, digits, hyphen, and underscore; content is at most {MemoryLimits.ContentMaxLength} characters.";
    }

    /// <summary>The example rows that the prompt and the repair request share.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the examples in one place.</para>
    /// <para>When to use: Read by the example block and the repair text.</para>
    /// <para>Expected outcome: Fresh JSON nodes, so no caller shares a node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static JsonArray ExampleMissileLaunches() => [new JsonObject { ["unitId"] = "a1-m1", ["targetHexCode"] = "CK" }];

    /// <summary>The callbacks example.</summary>
    /// <remarks>
    /// <para>Purpose: Shows one subscription.</para>
    /// <para>When to use: Read by the example block and the repair text.</para>
    /// <para>Expected outcome: A fresh array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static JsonArray ExampleCallbacks() => [new JsonObject { ["event"] = "infrastructure_destroyed", ["params"] = new JsonObject { ["targetType"] = "airport", ["hex"] = "CD" } }];

    /// <summary>The memory updates example.</summary>
    /// <remarks>
    /// <para>Purpose: Shows one persistent write.</para>
    /// <para>When to use: Read by the example block and the repair text.</para>
    /// <para>Expected outcome: A fresh array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static JsonArray ExampleMemoryUpdates() => [new JsonObject { ["action"] = "write", ["key"] = "turn_objectives", ["tier"] = "persistent", ["content"] = "Close with observed enemies; keep air and naval production moving." }];

    /// <summary>The production orders example.</summary>
    /// <remarks>
    /// <para>Purpose: Shows one queue row.</para>
    /// <para>When to use: Read by the example block and the repair text.</para>
    /// <para>Expected outcome: A fresh array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static JsonArray ExampleProductionOrders() => [new JsonObject { ["action"] = "set_build_queue", ["hex"] = "CF", ["unitType"] = "air", ["count"] = 1 }];

    /// <summary>Writes the schema that the repair request quotes.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a commander whose reply was not JSON the exact shape to send.</para>
    /// <para>When to use: Called when a repair request is written.</para>
    /// <para>Expected outcome: Compact JSON followed by a note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    public static string RepairSchemaText(EnvelopeGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the repair schema");
        JsonArray orders =
        [
            new JsonObject { ["unitId"] = "a1-t1", ["action"] = "explicit_move", ["destination"] = "CG" },
            new JsonObject { ["unitId"] = "a1-t1", ["action"] = "ranged_attack", ["targetHexCode"] = "CH" },
        ];
        if (gates.Battle)
        {
            orders =
            [
                new JsonObject { ["unitIds"] = new JsonArray("a1-t1-s1", "a1-t1-s2"), ["action"] = "explicit_move", ["destination"] = "AB" },
                new JsonObject { ["unitId"] = "a1-t1-s3", ["action"] = "ranged_attack", ["targetUnitId"] = "h1-i1-s1" },
            ];
        }
        else if (gates.IncludeStandingOrderActions)
        {
            orders.Insert(0, new JsonObject { ["unitId"] = "a1-t1", ["action"] = "assign_order", ["order"] = new JsonObject { ["type"] = "march", ["destination"] = "CF" } });
            orders.Add(new JsonObject { ["unitId"] = "a1-t1", ["action"] = "cancel_order" });
        }

        var example = new JsonObject();
        foreach (string field in Fields(gates))
        {
            switch (field)
            {
                case "strategy": example["strategy"] = "..."; break;
                case "propaganda": example["propaganda"] = "..."; break;
                case "orders": example["orders"] = orders; break;
                case "exitBattle": example["exitBattle"] = false; break;
                case "airStrikes": example["airStrikes"] = new JsonArray(new JsonObject { ["unitId"] = "a1-a1", ["targetHexCode"] = "CI", ["targetType"] = "units" }); break;
                case "ferryOrders": example["ferryOrders"] = new JsonArray(new JsonObject { ["unitId"] = "a1-a2", ["destination"] = "CJ" }); break;
                case "airDrops": example["airDrops"] = new JsonArray(new JsonObject { ["unitId"] = "a1-a2", ["destination"] = "CK" }); break;
                case "missileLaunches": example["missileLaunches"] = ExampleMissileLaunches(); break;
                case "callbacks": example["callbacks"] = ExampleCallbacks(); break;
                case "memoryUpdates": example["memoryUpdates"] = ExampleMemoryUpdates(); break;
                case "productionOrders": example["productionOrders"] = ExampleProductionOrders(); break;
                case "operations": example["operations"] = new JsonArray(); break;
                case "agreementDecisions": example["agreementDecisions"] = new JsonArray(); break;
                default: break;
            }
        }

        return $"{ReferenceJson.Write(example)} (orders[] only; no movementOrders/rangedAttacks; never a top-level array)";
    }

    /// <summary>Lists the postures a commander may name.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the names in the answer format.</para>
    /// <para>When to use: Read by the posture paragraph and the schema.</para>
    /// <para>Expected outcome: The four names in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string PostureNames() => string.Join(", ", Enum.GetValues<Posture>().Select(Postures.Name));
}
