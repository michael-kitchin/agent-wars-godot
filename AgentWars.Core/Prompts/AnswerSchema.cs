using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The JSON schema that holds a model to the answer's shape.</summary>
/// <remarks>
/// <para>Purpose: Writes the response format that structured outputs send, in the reference's order of properties.</para>
/// <para>When to use: Called when a consultation asks for structured outputs.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AnswerSchema
{
    /// <summary>The name of the schema.</summary>
    /// <remarks>
    /// <para>Purpose: Names it in the request.</para>
    /// <para>When to use: Read by the response format.</para>
    /// <para>Expected outcome: <c>orders_envelope</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Name = "orders_envelope";

    /// <summary>The hireable unit types.</summary>
    /// <remarks>
    /// <para>Purpose: Limits a raise row.</para>
    /// <para>When to use: Read by the production row.</para>
    /// <para>Expected outcome: Four names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] HireableTypes = ["infantry", "armor", "naval", "air"];

    /// <summary>The standing order types.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each its own branch.</para>
    /// <para>When to use: Read by the order schema.</para>
    /// <para>Expected outcome: Five names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] StandingOrderTypes = ["defend", "march", "pursue", "patrol", "hold_fire"];

    /// <summary>The actions of a production row.</summary>
    /// <remarks>
    /// <para>Purpose: Gives one branch for each.</para>
    /// <para>When to use: Read by the production field.</para>
    /// <para>Expected outcome: Four names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] ProductionActions = ["set_build_queue", "raise_mercenaries", "rehire_mercenary", "dismiss_mercenary"];

    /// <summary>The targets of an air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the targetType of a strike.</para>
    /// <para>When to use: Read by the strike row.</para>
    /// <para>Expected outcome: Four names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] AirStrikeTargets = ["units", "urban", "airport", "seaport"];

    /// <summary>The list fields that the schema requires whenever it offers them, in field order.</summary>
    /// <remarks>
    /// <para>Purpose: A model that writes only the required fields would otherwise never strike, launch, ferry, drop, build or record a decision, and an empty list changes nothing in any of these readers. The other lists stay optional because filling each one costs something or its empty list means something: held fire gives up shots, operations retarget, memory updates churn and an empty callbacks list clears the subscriptions.</para>
    /// <para>When to use: Read by the response format, and by the tests that compare it with the reference's.</para>
    /// <para>Expected outcome: Six names in the order of <see cref="EnvelopeContract"/>'s fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> RequiredLists { get; } = ["airStrikes", "ferryOrders", "airDrops", "missileLaunches", "productionOrders", "agreementDecisions"];

    /// <summary>Builds a string schema.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each use a fresh node, since a node has one parent.</para>
    /// <para>When to use: Called wherever a string is allowed.</para>
    /// <para>Expected outcome: An object with type string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonObject Str() => new() { ["type"] = "string" };

    /// <summary>Builds an array of strings schema.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each use a fresh node.</para>
    /// <para>When to use: Called wherever a list of strings is allowed.</para>
    /// <para>Expected outcome: An array schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonObject Strs() => new() { ["type"] = "array", ["items"] = Str() };

    /// <summary>Builds an enumeration schema.</summary>
    /// <remarks>
    /// <para>Purpose: Limits a string to some values.</para>
    /// <para>When to use: Called by the row schemas.</para>
    /// <para>Expected outcome: An object with type and enum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The allowed values</param>
    private static JsonObject Enum(IEnumerable<string> values) => new() { ["type"] = "string", ["enum"] = new JsonArray([.. values.Select(value => (JsonNode)JsonValue.Create(value))]) };

    /// <summary>Builds a closed object schema.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects fields that are not listed.</para>
    /// <para>When to use: Called by the row schemas.</para>
    /// <para>Expected outcome: An object schema with required names and no extra properties.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="properties">The properties in order</param>
    /// <param name="required">The required names</param>
    private static JsonObject Closed(JsonObject properties, params string[] required) => new()
    {
        ["type"] = "object",
        ["properties"] = properties,
        ["required"] = new JsonArray([.. required.Select(name => (JsonNode)JsonValue.Create(name))]),
        ["additionalProperties"] = false,
    };

    /// <summary>Builds an array schema.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps a row schema in a list.</para>
    /// <para>When to use: Called by the field schemas.</para>
    /// <para>Expected outcome: An array schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The row schema</param>
    private static JsonObject Arr(JsonNode items) => new() { ["type"] = "array", ["items"] = items };

    /// <summary>Builds an object of properties in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a row list its properties inline.</para>
    /// <para>When to use: Called by the row schemas.</para>
    /// <para>Expected outcome: The object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pairs">The names and schemas</param>
    private static JsonObject Props(params (string Name, JsonNode Schema)[] pairs)
    {
        var result = new JsonObject();
        foreach ((string name, JsonNode schema) in pairs)
        {
            result[name] = schema;
        }

        return result;
    }

    /// <summary>Builds the schema of one production row.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each action its own shape.</para>
    /// <para>When to use: Called by the production field.</para>
    /// <para>Expected outcome: A closed object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The action's name</param>
    private static JsonObject ProductionRow(string action)
    {
        if (action is "rehire_mercenary" or "dismiss_mercenary")
        {
            return Closed(Props(("action", Enum([action])), ("unitId", Str())), "action", "unitId");
        }

        JsonObject unitType = Enum(action == "raise_mercenaries" ? HireableTypes : ProductionSubmitText.QueueItemTypes);
        return Closed(Props(("action", Enum([action])), ("hex", Str()), ("unitType", unitType), ("count", new JsonObject { ["type"] = "integer" })), "action", "hex", "unitType", "count");
    }

    /// <summary>Builds the schema of a standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each order type its own branch with its required keys.</para>
    /// <para>When to use: Called by the order row.</para>
    /// <para>Expected outcome: An anyOf of closed objects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonObject StandingOrder()
    {
        var branches = new JsonArray();
        foreach (string type in StandingOrderTypes)
        {
            string[] required = type switch
            {
                "march" => ["type", "destination"],
                "defend" => ["type", "defendHex"],
                "pursue" => ["type", "targetUnitId"],
                "patrol" => ["type", "waypoints"],
                _ => ["type"],
            };
            branches.Add(Closed(
                Props(
                    ("type", Enum([type])),
                    ("destination", Str()),
                    ("defendHex", Str()),
                    ("waypoints", Strs()),
                    ("targetUnitId", Str()),
                    ("engageRange", new JsonObject { ["type"] = "number" }),
                    ("maxDistance", new JsonObject { ["type"] = "number" }),
                    ("avoidEnemies", new JsonObject { ["type"] = "boolean" }),
                    ("engageEnRoute", new JsonObject { ["type"] = "boolean" })),
                required));
        }

        return new JsonObject { ["anyOf"] = branches };
    }

    /// <summary>Builds the schema of one order row.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each action its own keys and required names.</para>
    /// <para>When to use: Called by the orders field.</para>
    /// <para>Expected outcome: An array of anyOf branches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actions">The legal actions</param>
    private static JsonObject OrderRows(ImmutableArray<string> actions)
    {
        var branches = new JsonArray();
        foreach (string action in actions)
        {
            if (action == "ranged_attack")
            {
                branches.Add(Closed(Props(("action", Enum(["ranged_attack"])), ("unitId", Str()), ("unitIds", Strs()), ("targetHexCode", Str())), "action", "targetHexCode"));
                branches.Add(Closed(Props(("action", Enum(["ranged_attack"])), ("unitId", Str()), ("unitIds", Strs()), ("targetUnitId", Str())), "action", "targetUnitId"));
                continue;
            }

            string[] keys = action switch
            {
                "explicit_move" or "disembark" => ["destination"],
                "embark" => ["navalUnitId"],
                "transport_move" => ["navalUnitId", "destination"],
                "assign_order" => ["order"],
                _ => [],
            };
            string[] required = keys;
            var properties = Props(("action", Enum([action])), ("unitId", Str()), ("unitIds", Strs()));
            foreach (string key in keys)
            {
                properties[key] = key switch
                {
                    "order" => StandingOrder(),
                    _ => Str(),
                };
            }

            branches.Add(Closed(properties, ["action", .. required]));
        }

        return new JsonObject { ["anyOf"] = branches };
    }

    /// <summary>Builds the schema of one field.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each field of the answer its shape.</para>
    /// <para>When to use: Called for each field the gates allow.</para>
    /// <para>Expected outcome: The field's schema.</para>
    /// <para>Exceptions: An argument exception for a field it does not know.</para>
    /// </remarks>
    /// <param name="field">The field's name</param>
    /// <param name="actions">The legal order actions</param>
    /// <param name="battle">Whether the answer is a battle's</param>
    private static JsonObject Field(string field, ImmutableArray<string> actions, bool battle)
    {
        switch (field)
        {
            case "strategy":
            case "propaganda":
            case "campaignTarget":
                return Str();
            case "orders":
                return Arr(OrderRows(actions));
            case "exitBattle":
                return new JsonObject { ["type"] = "boolean" };
            case "airStrikes":
                {
                    JsonObject Actors() => Props(("unitId", Str()), ("unitIds", Strs()), ("targetType", Enum(AirStrikeTargets)));
                    JsonObject byHex = Actors();
                    byHex["targetHexCode"] = Str();
                    JsonObject byUnit = Actors();
                    byUnit["targetUnitId"] = Str();
                    return Arr(new JsonObject { ["anyOf"] = new JsonArray(Closed(byHex, "targetType", "targetHexCode"), Closed(byUnit, "targetType", "targetUnitId")) });
                }

            case "ferryOrders":
            case "airDrops":
                return Arr(Closed(Props(("unitId", Str()), ("unitIds", Strs()), ("destination", Str())), "destination"));
            case "missileLaunches":
                return Arr(Closed(Props(("unitId", Str()), ("unitIds", Strs()), ("targetHexCode", Str())), "targetHexCode"));
            case "callbacks":
                {
                    JsonObject parameters = Closed(Props(("n", new JsonObject { ["type"] = "integer" }), ("unitId", Str()), ("side", Str()), ("severity", Str()), ("targetType", Enum(["urban", "airport", "seaport"])), ("hex", Str())));
                    return Arr(Closed(Props(("event", Enum(CallbackVocabularyText.Taught.Where(row => !battle || row.Event != "unit_arrived").Select(row => row.Event))), ("params", parameters)), "event"));
                }

            case "memoryUpdates":
                return Arr(new JsonObject
                {
                    ["anyOf"] = new JsonArray(
                        Closed(Props(("action", Enum(["write"])), ("key", Str()), ("content", Str()), ("tier", Enum(["persistent", "stored"]))), "action", "key", "content", "tier"),
                        Closed(Props(("action", Enum(["delete"])), ("key", Str())), "action", "key")),
                });
            case "productionOrders":
                return Arr(new JsonObject { ["anyOf"] = new JsonArray([.. ProductionActions.Select(action => (JsonNode)ProductionRow(action))]) });
            case "posture":
                return Enum(Enum<Campaigns.Posture>());
            case "agreementDecisions":
                return Arr(Closed(Props(("id", new JsonObject { ["type"] = "integer" }), ("decision", Enum(["keep", "break"])), ("reason", Str())), "id", "decision"));
            case "operations":
                return Arr(Closed(Props(("action", Str()), ("option", Str()), ("id", Str()), ("objective", Str()), ("method", Str()))));
            case "holdAutomaticFireAgainst":
                return Strs();
            default:
                throw new ArgumentException($"No schema for the answer field {field}", nameof(field));
        }
    }

    /// <summary>Lists the names of an enumeration in lower case.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the postures.</para>
    /// <para>When to use: Called by the posture field.</para>
    /// <para>Expected outcome: The names in declaration order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<string> Enum<T>()
        where T : struct, System.Enum => System.Enum.GetValues<T>().Select(value => value.ToString().ToLowerInvariant());

    /// <summary>Builds the response format of a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the model to the fields and rows the gates allow.</para>
    /// <para>When to use: Called when a consultation asks for structured outputs.</para>
    /// <para>Expected outcome: A response format whose schema is not strict, so a provider that ignores it still reaches the reader.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer</param>
    public static JsonObject ResponseFormat(EnvelopeGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        ImmutableArray<string> fields = EnvelopeContract.Fields(gates);
        GameLog.Debug("Writing the answer schema of {0} fields", fields.Length);
        ImmutableArray<string> actions = EnvelopeContract.LegalOrderActions(gates.IncludeNavalActions, gates.IncludeStandingOrderActions, gates.IncludeAirActions);
        var properties = new JsonObject();
        foreach (string field in fields)
        {
            properties[field] = Field(field, actions, gates.Battle);
        }

        List<string> required = ["strategy", "propaganda", "orders"];
        if (fields.Contains("exitBattle"))
        {
            required.Add("exitBattle");
        }

        if (fields.Contains("posture"))
        {
            required.Add("posture");
        }

        // The reference left these lists optional. Requiring each, even as an empty list, makes the model decide about it on every turn.
        required.AddRange(RequiredLists.Where(fields.Contains));

        return new JsonObject
        {
            ["type"] = "json_schema",
            ["json_schema"] = new JsonObject { ["name"] = Name, ["strict"] = false, ["schema"] = Closed(properties, [.. required]) },
        };
    }
}
