using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>The definitions of the commander's tools as a model receives them.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>openRouterToolCatalog.ts</c>: each tool's name, description and parameter schema, in the order the reference lists them.</para>
/// <para>When to use: When a request to a model offers tools.</para>
/// <para>Expected outcome: Function definitions whose JSON is exactly the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ToolCatalog
{
    /// <summary>The JSON schema pattern of a briefing hex code.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the model that a hex argument is a two character code, as the briefing prints them.</para>
    /// <para>When to use: By <c>Hex</c> for every hex parameter of every tool.</para>
    /// <para>Expected outcome: The pattern <c>^[A-Z0-9]{2}$</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string HexPattern = "^[A-Z0-9]{2}$";

    /// <summary>The unit types that can be named as a perspective in assess_hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the values the reference accepts for <c>forUnitType</c>.</para>
    /// <para>When to use: As the enum of that parameter.</para>
    /// <para>Expected outcome: Five unit type names, in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<string> BuildUnitTypes = ["infantry", "armor", "naval", "air", "missile"];

    /// <summary>The things a build queue can hold.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the values the reference accepts for the <c>unitType</c> of set_build_queue: the unit types, fortifications and credits.</para>
    /// <para>When to use: As the enum of that parameter.</para>
    /// <para>Expected outcome: Seven names, in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<string> BuildQueueItems = ["infantry", "armor", "naval", "air", "missile", "fortification", "credits"];

    /// <summary>The unit types a seat can raise from mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the values the reference accepts for the <c>unitType</c> of hire_mercenaries, which leaves out missiles.</para>
    /// <para>When to use: As the enum of that parameter.</para>
    /// <para>Expected outcome: Four unit type names, in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<string> HireableTypes = ["infantry", "armor", "naval", "air"];

    /// <summary>Gives the definitions of the enabled tools.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildToolDefinitions</c>. The catalog's own order is kept, whatever order the names come in.</para>
    /// <para>When to use: When a request is built.</para>
    /// <para>Expected outcome: One <c>function</c> object for each enabled tool that the catalog holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enabledToolNames">The enabled tools, or null for all of them.</param>
    public static JsonArray Definitions(IEnumerable<string>? enabledToolNames)
    {
        GameLog.Debug("Writing the tool definitions");
        HashSet<string>? enabled = enabledToolNames is null ? null : [.. enabledToolNames];
        return new JsonArray([.. All().Where(tool => enabled is null || enabled.Contains(tool.Name)).Select(tool => (JsonNode)new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject { ["name"] = tool.Name, ["description"] = tool.Description, ["parameters"] = tool.Parameters },
        })]);
    }

    /// <summary>One tool of the catalog.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the parts of a definition until they are written.</para>
    /// <para>When to use: Inside this class.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Name">The tool's name.</param>
    /// <param name="Description">The description the model reads.</param>
    /// <param name="Parameters">The parameter schema.</param>
    private sealed record Tool(string Name, string Description, JsonObject Parameters);

    /// <summary>Writes the whole catalog.</summary>
    /// <remarks>
    /// <para>Purpose: Every definition is built fresh, because a JSON node can have only one parent.</para>
    /// <para>When to use: By <see cref="Definitions"/>.</para>
    /// <para>Expected outcome: The tools in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<Tool> All()
    {
        string topics = string.Join(", ", RulesTool.Topics);
        yield return new Tool(
            "plan_route",
            "Compute a route for a unit. Land and naval units receive a hex-by-hex march. An air unit receives the airport chain for a ferry, not a hex-by-hex march. Use it to confirm a longer airport chain before committing.",
            Schema(
                [
                    ("unitId", Text("ID of the unit to route (e.g. a1-t1)")),
                    ("destination", Hex("Target cell as two-character briefing hex code from the operational map")),
                    ("options", new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = Properties([("avoidEnemies", Typed("boolean", "Route around known enemy positions (default true)")), ("maxTurns", Typed("number", "Stop if route exceeds this many turns"))]),
                    }),
                ],
                "unitId", "destination"));
        yield return new Tool(
            "check_distance",
            "Quick distance and turn estimate between two hexes for a unit type. Use to compare options before requesting full routes.",
            Schema(
                [
                    ("from", Hex("Origin briefing hex code")),
                    ("to", Hex("Destination briefing hex code")),
                    ("unitType", Enumerated(["infantry", "armor", "naval", "air"], "Unit type for movement budget")),
                ],
                "from", "to", "unitType"));
        yield return new Tool(
            "get_map",
            "The map around a cell. Radius is 0 to 8 grid steps, default 2. Use it for cells outside the map in the briefing.",
            Schema([("center", Hex("Cell to center on, as a briefing hex code")), ("radius", Typed("number", "Grid steps from 0 to 8. Default 2."))], "center"));
        yield return new Tool(
            "rules",
            $"Full rules for one topic. Topics: {topics}.",
            Schema([("topic", Enumerated(RulesTool.Topics, "Which rule to print in full"))], "topic"));
        yield return new Tool(
            "assess_unit",
            "Tactical briefing on one of your units: nearby enemies and friendlies, threats, and what you can attack now (this turn, or this beat in a battle).",
            Schema(
                [
                    ("unitId", Text("ID of the unit to assess (e.g. a1-t1)")),
                    ("radius", Typed("number", "How far out to scan in hexes (default 4); battle cells during a battle. Ignored when fog of war is off on the strategic map: all units are included using H3 grid hops.")),
                ],
                "unitId"));
        yield return new Tool(
            "assess_hex",
            "Intelligence on a hex: terrain, units present, units that can attack it, chokepoint analysis.",
            Schema([("position", Hex("Cell to assess as briefing hex code")), ("forUnitType", Enumerated(BuildUnitTypes, "Assess from this unit type perspective (for chokepoint)"))], "position"));
        yield return new Tool(
            "estimate_combat",
            "Predict the outcome of a single ranged or melee engagement. Returns win probability, expected casualties, and a tactical assessment. Melee results average both random attacker/defender role assignments. During a battle, air strikes are not covered. Best Options already gives Odds for a listed fight. Use this for a fight the table does not list.",
            Schema(
                [
                    ("engagementType", Enumerated(["ranged", "melee"], "Type of engagement")),
                    ("attackers", Side("Attackers: either units (IDs) or assumed (type, count)", "Attacking unit IDs", "Hypothetical attackers by type and count (for what-if)")),
                    ("targetHex", Hex("Defender cell as briefing hex code")),
                    ("defenders", Side("Optional. If omitted, defenders at target hex are used.", "Defender unit IDs (overrides auto-detect)", "Hypothetical defenders by type and count")),
                ],
                "engagementType", "attackers", "targetHex"));
        yield return new Tool(
            "memory_read",
            "Retrieve memories by key, tag, or tier. Use to access stored-tier memories.",
            Schema(
                [
                    ("key", Text("Read a specific memory by key")),
                    ("tags", new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" }, ["description"] = "Memories matching any of these tags" }),
                    ("tier", Enumerated(["persistent", "stored"], "Filter by tier")),
                    ("all", Typed("boolean", "Read all active memories (default false)")),
                ]));
        yield return new Tool(
            "query_orders",
            "Check standing order statuses for a unit or all units.",
            Schema([("unitId", Text("Query a specific unit's standing order")), ("all", Typed("boolean", "Query all standing orders (default false)"))]));
        yield return new Tool(
            "query_production",
            "Read production queue status for one controlled hex or all controlled hexes.",
            Schema([("hex", Hex("Optional briefing hex code for one queue")), ("all", Typed("boolean", "When true, returns all controlled-hex production queues"))]));
        yield return new Tool(
            "set_build_queue",
            "Set one production unit type/count for a controlled hex, replacing existing queue entries.",
            Schema(
                [
                    ("hex", Hex("Controlled cell as briefing hex code")),
                    ("unitType", Enumerated(BuildQueueItems, "Unit type to keep in queue")),
                    ("count", Typed("number", "Build count (1..99) for the selected unit type")),
                ],
                "hex", "unitType", "count"));
        yield return new Tool(
            "query_mercenaries",
            "Read your treasury, upkeep, and hire orders, or what you can hire in one cell.",
            Schema([("hex", Hex("Optional briefing hex code for one cell"))]));
        yield return new Tool(
            "hire_mercenaries",
            "Raise mercenaries in a cell, rehire a Neutral unit, or cancel a hire order. The fee is taken when the order is placed and returned if you cancel it. Orders fill at the end of the turn.",
            Schema(
                [
                    ("action", Enumerated(["raise", "rehire", "cancel"], "raise, rehire, or cancel")),
                    ("hex", Hex("Cell to raise in, as a briefing hex code")),
                    ("unitType", Enumerated(HireableTypes, "Unit type to raise")),
                    ("count", Typed("number", "How many to raise (1..99)")),
                    ("unitId", Text("Neutral unit to rehire")),
                    ("orderId", Typed("number", "Hire order to cancel")),
                ],
                "action"));
    }

    /// <summary>Writes a parameter schema.</summary>
    /// <remarks>
    /// <para>Purpose: An object with its properties and, when there are any, its required names.</para>
    /// <para>When to use: For each tool.</para>
    /// <para>Expected outcome: The schema, with the keys in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="properties">The properties, in order.</param>
    /// <param name="required">The required names.</param>
    private static JsonObject Schema((string Name, JsonNode Schema)[] properties, params string[] required)
    {
        var schema = new JsonObject { ["type"] = "object", ["properties"] = Properties(properties) };
        if (required.Length > 0)
        {
            schema["required"] = new JsonArray([.. required.Select(name => (JsonNode)name)]);
        }

        return schema;
    }

    /// <summary>Writes the properties of a schema.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order the reference wrote them in.</para>
    /// <para>When to use: By <see cref="Schema"/>.</para>
    /// <para>Expected outcome: The object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="properties">The properties, in order.</param>
    private static JsonObject Properties((string Name, JsonNode Schema)[] properties)
    {
        var fields = new JsonObject();
        foreach ((string name, JsonNode schema) in properties)
        {
            fields[name] = schema;
        }

        return fields;
    }

    /// <summary>Writes a text property.</summary>
    /// <remarks>
    /// <para>Purpose: A string with a description.</para>
    /// <para>When to use: For plain text arguments.</para>
    /// <para>Expected outcome: The schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="description">The description.</param>
    private static JsonObject Text(string description) => Typed("string", description);

    /// <summary>Writes a property of a named type.</summary>
    /// <remarks>
    /// <para>Purpose: A type and a description.</para>
    /// <para>When to use: For strings, numbers and booleans.</para>
    /// <para>Expected outcome: The schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The JSON type.</param>
    /// <param name="description">The description.</param>
    private static JsonObject Typed(string type, string description) => new() { ["type"] = type, ["description"] = description };

    /// <summary>Writes a briefing hex code property.</summary>
    /// <remarks>
    /// <para>Purpose: Two upper-case letters or digits.</para>
    /// <para>When to use: For every hex argument.</para>
    /// <para>Expected outcome: The schema with its pattern.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="description">The description.</param>
    private static JsonObject Hex(string description) => new() { ["type"] = "string", ["pattern"] = HexPattern, ["description"] = description };

    /// <summary>Writes a property that takes one of a list of texts.</summary>
    /// <remarks>
    /// <para>Purpose: A string with an enum.</para>
    /// <para>When to use: For arguments with fixed choices.</para>
    /// <para>Expected outcome: The schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The choices.</param>
    /// <param name="description">The description.</param>
    private static JsonObject Enumerated(IEnumerable<string> values, string description) =>
        new() { ["type"] = "string", ["enum"] = new JsonArray([.. values.Select(value => (JsonNode)value)]), ["description"] = description };

    /// <summary>Writes one side of an estimate.</summary>
    /// <remarks>
    /// <para>Purpose: Units by ID or assumed units by type and count.</para>
    /// <para>When to use: For <c>attackers</c> and <c>defenders</c>.</para>
    /// <para>Expected outcome: The schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="description">The description of the side.</param>
    /// <param name="unitsDescription">The description of the unit IDs.</param>
    /// <param name="assumedDescription">The description of the assumed units.</param>
    private static JsonObject Side(string description, string unitsDescription, string assumedDescription) => new()
    {
        ["type"] = "object",
        ["properties"] = Properties(
        [
            ("units", new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" }, ["description"] = unitsDescription }),
            ("assumed", new JsonObject
            {
                ["type"] = "array",
                ["items"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = Properties([("type", new JsonObject { ["type"] = "string" }), ("count", new JsonObject { ["type"] = "number" })]),
                    ["required"] = new JsonArray("type", "count"),
                },
                ["description"] = assumedDescription,
            }),
        ]),
        ["description"] = description,
    };
}
