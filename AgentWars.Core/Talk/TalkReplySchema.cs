using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Talk;

/// <summary>Writes the JSON schema of a talk reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTalkReplyResponseFormat</c> of the reference.</para>
/// <para>When to use: When a talk request is built for a model that supports structured output.</para>
/// <para>Expected outcome: A strict json_schema response format whose side codes are the ones the seat may write to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkReplySchema
{
    /// <summary>Builds the response format.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a model that supports it answer in the shape the parser reads.</para>
    /// <para>When to use: Once for each talk request.</para>
    /// <para>Expected outcome: Messages and stances, and agreements when they are offered, each with its required fields.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="sideCodes">The codes of the sides the seat may write to.</param>
    /// <param name="includeAgreements">Whether the agreements field is part of the schema.</param>
    /// <param name="agreementKinds">The kinds that may be recorded.</param>
    public static JsonObject ResponseFormat(IReadOnlyList<string> sideCodes, bool includeAgreements, IReadOnlyList<AgreementKind> agreementKinds)
    {
        ArgumentNullException.ThrowIfNull(sideCodes);
        ArgumentNullException.ThrowIfNull(agreementKinds);
        JsonArray Strings(IEnumerable<string> values) => [.. values.Select(value => (JsonNode?)JsonValue.Create(value))];
        JsonObject Text() => new() { ["type"] = "string" };
        JsonObject OneOf(IEnumerable<string> values) => new() { ["type"] = "string", ["enum"] = Strings(values) };
        JsonArray scores = [.. Enumerable.Range(0, RelationshipScores.Max + 1).Select(score => (JsonNode?)JsonValue.Create(score))];
        JsonObject Score() => new() { ["type"] = "integer", ["enum"] = scores.DeepClone() };
        JsonObject Item(JsonObject properties, params string[] required) => new() { ["type"] = "object", ["additionalProperties"] = false, ["properties"] = properties, ["required"] = Strings(required) };
        JsonObject message = Item(new JsonObject { ["to"] = OneOf(sideCodes), ["text"] = Text() }, "to", "text");
        JsonObject stance = Item(
            new JsonObject
            {
                ["toward"] = OneOf(sideCodes),
                ["stance"] = OneOf(StanceNames.All.Select(StanceNames.Of)),
                ["trust"] = Score(),
                ["threat"] = Score(),
                ["reason"] = Text(),
            },
            "toward", "stance", "trust", "threat", "reason");
        JsonObject agreement = Item(
            new JsonObject
            {
                ["id"] = new JsonObject { ["type"] = "integer" },
                ["with"] = OneOf(sideCodes),
                ["kind"] = OneOf(agreementKinds.Select(AgreementNames.Of)),
                ["terms"] = Text(),
                ["zone"] = new JsonObject { ["type"] = "array", ["items"] = Text() },
                ["against"] = OneOf([.. sideCodes, AgreementLimits.NoThirdSide]),
                ["endTurn"] = new JsonObject { ["type"] = "integer" },
                ["status"] = OneOf(ValuesOf<AgreementStatus>().Select(AgreementNames.Of)),
                ["intent"] = OneOf(ValuesOf<AgreementIntent>().Select(AgreementNames.Of)),
                ["reason"] = Text(),
            },
            "id", "with", "kind", "terms", "zone", "against", "endTurn", "status", "intent", "reason");
        var properties = new JsonObject
        {
            ["messages"] = new JsonObject { ["type"] = "array", ["items"] = message },
            ["stances"] = new JsonObject { ["type"] = "array", ["items"] = stance },
        };
        if (includeAgreements)
        {
            properties["agreements"] = new JsonObject { ["type"] = "array", ["items"] = agreement };
        }

        return new JsonObject
        {
            ["type"] = "json_schema",
            ["json_schema"] = new JsonObject
            {
                ["name"] = "talk_reply",
                ["strict"] = true,
                ["schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["properties"] = properties,
                    ["required"] = Strings(includeAgreements ? ["messages", "stances", "agreements"] : ["messages", "stances"]),
                },
            },
        };
    }

    /// <summary>Lists the values of an enumeration in their order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's lists of statuses and intents are in the order of the enumerations.</para>
    /// <para>When to use: By <see cref="ResponseFormat"/>.</para>
    /// <para>Expected outcome: Every value once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The enumeration.</typeparam>
    private static ImmutableArray<T> ValuesOf<T>() where T : struct, Enum => [.. System.Enum.GetValues<T>()];
}
