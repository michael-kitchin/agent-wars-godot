using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Checks the JSON schema that holds a model to the answer's shape.</summary>
/// <remarks>
/// <para>Purpose: Compares the response format of every exported request that has one, and ports the reference's cases on the schema.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every response format is equal as text, and the schema follows its gates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AnswerFormatTests
{
    /// <summary>Compares every exported response format with the written one.</summary>
    /// <remarks>
    /// <para>Purpose: The parity check of the answer schema, including the order of its properties.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 56 response formats, all equal as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedResponseFormatIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                if (JsonNode.Parse(ExportedAi.Text(step.Json.GetProperty("request")))?["response_format"] is not { } wanted)
                {
                    continue;
                }

                count++;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                CommanderView view = CommanderView.For(map, state, seat);
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step)));
                IEnumerable<MatchUnit> own = view.Units.Where(unit => unit.Owner.Seat == seat);
                EnvelopeGates gates = EnvelopeContract.GatesFor(flags, own.Any(unit => unit.Type == UnitType.Air), own.Any(unit => unit.Type == UnitType.Naval), own.Any(unit => unit.Type == UnitType.Missile));
                string got = ReferenceJson.Write(AnswerSchema.ResponseFormat(gates));
                string expected = ReferenceJson.Write(WithListsRequired(wanted));
                if (!string.Equals(got, expected, StringComparison.Ordinal))
                {
                    int at = 0;
                    while (at < got.Length && at < expected.Length && got[at] == expected[at])
                    {
                        at++;
                    }

                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName} at {at}: got [{got[Math.Max(0, at - 60)..Math.Min(got.Length, at + 100)]}] expected [{expected[Math.Max(0, at - 60)..Math.Min(expected.Length, at + 100)]}]");
                }
            }
        }

        Assert.Equal(56, count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Requires each offered list of <see cref="AnswerSchema.RequiredLists"/> in a reference response format.</summary>
    /// <remarks>
    /// <para>Purpose: The reference left those lists optional, and the port requires them on purpose, so that a model that writes only the required fields still answers about them.</para>
    /// <para>When to use: By <see cref="EveryExportedResponseFormatIsTheReferences"/>.</para>
    /// <para>Expected outcome: The same format with each list that the schema has as a property added at the end of the required names, in list order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="format">The reference's response format.</param>
    private static JsonNode WithListsRequired(JsonNode format)
    {
        JsonNode copy = format.DeepClone();
        if (copy["json_schema"]?["schema"] is JsonObject schema && schema["required"] is JsonArray required)
        {
            foreach (string name in AnswerSchema.RequiredLists.Where(name => schema["properties"]?[name] is not null))
            {
                required.Add(name);
            }
        }

        return copy;
    }

    /// <summary>Returns the schema of a set of gates.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases below.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The object schema inside the response format.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer.</param>
    private static JsonObject SchemaOf(EnvelopeGates gates) => AnswerSchema.ResponseFormat(gates)["json_schema"]?["schema"]?.AsObject() ?? throw new InvalidOperationException("No schema.");

    /// <summary>Checks that the schema is closed, lists the gated fields in order and requires the right ones.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases on the shape of the schema.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The properties follow the field order, posture and the required lists are required when offered, and the optional fields are not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSchemaListsTheGatedFieldsInOrder()
    {
        EnvelopeGates all = new(true, true, true) { IncludeMissileActions = true, IncludeCampaignTarget = true, IncludeOperations = true, IncludePosture = true };
        JsonObject response = AnswerSchema.ResponseFormat(all);
        Assert.Equal("json_schema", (string?)response["type"]);
        Assert.False((bool?)response["json_schema"]?["strict"]);
        JsonObject schema = SchemaOf(all);
        Assert.Equal(EnvelopeContract.Fields(all), schema["properties"]?.AsObject().Select(pair => pair.Key));
        Assert.Equal(["strategy", "propaganda", "orders", "posture", "airStrikes", "ferryOrders", "airDrops", "missileLaunches", "productionOrders"], schema["required"]?.AsArray().Select(node => (string?)node));
        Assert.False((bool?)schema["additionalProperties"]);
        Assert.Equal("{\"type\":\"array\",\"items\":{\"type\":\"string\"}}", ReferenceJson.Write(schema["properties"]?["holdAutomaticFireAgainst"]));
        Assert.Equal("{\"type\":\"string\",\"enum\":[\"overland\",\"maritime\",\"strangle\",\"blitz\"]}", ReferenceJson.Write(schema["properties"]?["posture"]));
        Assert.Equal("{\"type\":\"string\"}", ReferenceJson.Write(schema["properties"]?["campaignTarget"]));
        JsonObject bare = SchemaOf(new EnvelopeGates(false, false, false));
        Assert.Equal(["strategy", "propaganda", "orders"], bare["required"]?.AsArray().Select(node => (string?)node));
        Assert.DoesNotContain("posture", bare["properties"]?.AsObject().Select(pair => pair.Key) ?? []);
    }

    /// <summary>Checks that a battle requires the air lists only with an air sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: A battle offers the air lists, so the schema must require them there too.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three air lists are required with air and absent without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAir">Whether the commander has an air sub-unit.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABattleRequiresTheAirListsWithAnAirUnit(bool hasAir)
    {
        EnvelopeGates gates = new(hasAir, false, false) { Battle = true, IncludeExitBattle = true, IncludeStandingOrderActions = false };
        string?[] required = [.. SchemaOf(gates)["required"]?.AsArray().Select(node => (string?)node) ?? []];
        Assert.Equal(hasAir ? ["strategy", "propaganda", "orders", "exitBattle", "airStrikes", "ferryOrders", "airDrops"] : ["strategy", "propaganda", "orders", "exitBattle"], required);
    }

    /// <summary>Checks that the agreement decisions are required exactly when they are offered.</summary>
    /// <remarks>
    /// <para>Purpose: The list is a property only while agreements are in play.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Required with agreements on, and neither a property nor required with them off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AgreementDecisionsAreRequiredWhenOffered()
    {
        JsonObject on = SchemaOf(new EnvelopeGates(false, false, false) { IncludeAgreementDecisions = true });
        Assert.Contains("agreementDecisions", on["required"]?.AsArray().Select(node => (string?)node) ?? []);
        JsonObject off = SchemaOf(new EnvelopeGates(false, false, false));
        Assert.DoesNotContain("agreementDecisions", off["required"]?.AsArray().Select(node => (string?)node) ?? []);
        Assert.DoesNotContain("agreementDecisions", off["properties"]?.AsObject().Select(pair => pair.Key) ?? []);
    }

    /// <summary>Checks that the contract teaches each required list with its "Always send" sentence.</summary>
    /// <remarks>
    /// <para>Purpose: A model learns from the text when an empty list is right, in a battle as on the world map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air sentences with an air unit only, the missile sentence with a missile and the agreement sentence with agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">Whether the contract is a battle's.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheContractTeachesEachRequiredList(bool battle)
    {
        string[] air =
        [
            "Always send \"airStrikes\", as [] only when no air unit should strike.",
            "Always send \"ferryOrders\", as [] only when no air unit should ferry.",
            "Always send \"airDrops\", as [] only when no air unit should drop its infantry.",
        ];
        const string Missile = "Always send \"missileLaunches\", as [] only when no missile should launch.";
        const string Agreement = "Always send \"agreementDecisions\", as [] only when you record no decision.";
        string with = ContractOf(new EnvelopeGates(true, false, false) { Battle = battle, IncludeMissileActions = true, IncludeAgreementDecisions = true });
        Assert.All(air, sentence => Assert.Contains(sentence, with, StringComparison.Ordinal));
        Assert.Contains(Missile, with, StringComparison.Ordinal);
        Assert.Contains(Agreement, with, StringComparison.Ordinal);
        string without = ContractOf(new EnvelopeGates(false, false, false) { Battle = battle });
        Assert.All(air, sentence => Assert.DoesNotContain(sentence, without, StringComparison.Ordinal));
        Assert.DoesNotContain(Missile, without, StringComparison.Ordinal);
        Assert.DoesNotContain(Agreement, without, StringComparison.Ordinal);
    }

    /// <summary>Writes the answer contract of a set of gates with no extra clauses.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the case above.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The contract text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the answer.</param>
    private static string ContractOf(EnvelopeGates gates) => AnswerFormatText.Contract(gates, new AnswerFormatClauses(string.Empty, string.Empty, string.Empty, null), true);

    /// <summary>Checks the operations rows, which are loose on purpose.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's case that a bad operation stays a drop reason.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: All five properties are strings, nothing is required, and there is no anyOf.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOperationsRowsAreLoose()
    {
        JsonObject items = SchemaOf(new EnvelopeGates(false, false, false) { IncludeOperations = true })["properties"]?["operations"]?["items"]?.AsObject() ?? throw new InvalidOperationException();
        Assert.Equal(["action", "option", "id", "objective", "method"], items["properties"]?.AsObject().Select(pair => pair.Key));
        Assert.Empty(items["required"]?.AsArray() ?? []);
        Assert.False(items.ContainsKey("anyOf"));
        Assert.All(items["properties"]?.AsObject() ?? [], pair => Assert.Equal("{\"type\":\"string\"}", ReferenceJson.Write(pair.Value)));
    }

    /// <summary>Checks the order rows, the strike rows and the production rows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases on the branches of each row.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One branch for each action, two for a ranged attack, and four production actions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRowsHaveOneBranchForEachShape()
    {
        EnvelopeGates all = new(true, true, true);
        JsonObject properties = SchemaOf(all)["properties"]?.AsObject() ?? throw new InvalidOperationException();
        JsonArray orders = properties["orders"]?["items"]?["anyOf"]?.AsArray() ?? throw new InvalidOperationException();
        Assert.Equal(8, orders.Count);
        Assert.Equal(["assign_order", "cancel_order", "explicit_move", "ranged_attack", "ranged_attack", "embark", "transport_move", "disembark"], orders.Select(branch => (string?)branch?["properties"]?["action"]?["enum"]?[0]));
        JsonObject assign = orders[0]?.AsObject() ?? throw new InvalidOperationException();
        Assert.Equal(["action", "order"], assign["required"]?.AsArray().Select(node => (string?)node));
        Assert.Equal(5, assign["properties"]?["order"]?["anyOf"]?.AsArray().Count);
        Assert.Equal(["action", "targetHexCode"], orders[3]?["required"]?.AsArray().Select(node => (string?)node));
        Assert.Equal(["action", "targetUnitId"], orders[4]?["required"]?.AsArray().Select(node => (string?)node));
        Assert.Equal(2, properties["airStrikes"]?["items"]?["anyOf"]?.AsArray().Count);
        JsonArray production = properties["productionOrders"]?["items"]?["anyOf"]?.AsArray() ?? throw new InvalidOperationException();
        Assert.Equal(4, production.Count);
        Assert.Contains("fortification", ReferenceJson.Write(production[0]), StringComparison.Ordinal);
        Assert.Equal(["action", "unitId"], production[3]?["required"]?.AsArray().Select(node => (string?)node));
        JsonObject plain = SchemaOf(new EnvelopeGates(false, false, false) { IncludeStandingOrderActions = false, IncludeNavalActions = false })["properties"]?["orders"]?["items"]?.AsObject() ?? throw new InvalidOperationException();
        Assert.Equal(["explicit_move", "ranged_attack", "ranged_attack"], plain["anyOf"]?.AsArray().Select(branch => (string?)branch?["properties"]?["action"]?["enum"]?[0]));
    }

    /// <summary>Checks that every parameter a callback event teaches is in the schema.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's case that the schema and the callback text agree.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The events are the taught events, and each parameter name appears in the params object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCallbackRowsMatchTheTaughtEvents()
    {
        JsonObject row = SchemaOf(new EnvelopeGates(false, false, false))["properties"]?["callbacks"]?["items"]?.AsObject() ?? throw new InvalidOperationException();
        Assert.Equal(CallbackVocabularyText.Taught.Select(taught => taught.Event), row["properties"]?["event"]?["enum"]?.AsArray().Select(node => (string?)node));
        JsonObject parameters = row["properties"]?["params"]?["properties"]?.AsObject() ?? throw new InvalidOperationException();
        foreach (string name in new[] { "n", "unitId", "side", "severity", "targetType", "hex" })
        {
            Assert.True(parameters.ContainsKey(name));
        }

        Assert.Equal(["event"], row["required"]?.AsArray().Select(node => (string?)node));
    }
}
