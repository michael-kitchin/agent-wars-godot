using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the battle snapshot that the reference keeps in its database.</summary>
/// <remarks>
/// <para>Purpose: The recorded battle consultations hold the reference's own snapshot text, whose maps are objects. <see cref="ExportedBattleSnapshots"/> reads the exported form, whose maps are lists of pairs, so this turns one into the other.</para>
/// <para>When to use: By tests that replay a recorded consultation.</para>
/// <para>Expected outcome: A document in the exported form, with the same facts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReferenceBattleSnapshots
{
    /// <summary>The keys that are copied as they stand.</summary>
    /// <remarks>
    /// <para>Purpose: Names the scalar facts both forms share.</para>
    /// <para>When to use: By <see cref="ToExported"/>.</para>
    /// <para>Expected outcome: Thirteen keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Scalars =
    [
        "battleId", "opposingPartyId", "leadPartyId", "quietBeatStreak", "enclosingStrategicH3Index", "strategicTurnNumber",
        "tacticalTurnNumber", "weather", "weatherBonusLevel", "techBonusLevel", "terrainBonusEnabled", "weatherBonusEnabled", "lastBeatActivity",
    ];

    /// <summary>Turns the reference's snapshot into the exported form.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the recorded snapshot go through <see cref="ExportedBattleSnapshots.Read(JsonElement, AgentWars.Core.State.MatchState, string[])"/>.</para>
    /// <para>When to use: Once for each recorded consultation.</para>
    /// <para>Expected outcome: The document. A map the snapshot leaves out becomes an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The snapshot's JSON text</param>
    public static JsonDocument ToExported(string text)
    {
        JsonObject raw = JsonNode.Parse(text)?.AsObject() ?? throw new InvalidDataException("The snapshot is empty.");
        JsonObject exported = [];
        foreach (string key in Scalars.Where(raw.ContainsKey))
        {
            exported[key] = raw[key]?.DeepClone();
        }

        // The reference leaves a bonus flag out of the snapshot when the bonus is off, and a missing flag reads as false there.
        foreach (string flag in new[] { "terrainBonusEnabled", "weatherBonusEnabled" })
        {
            exported[flag] ??= false;
        }

        exported["tacticalFortificationOwnerByH3"] = Pairs(raw["tacticalFortificationOwnerByH3"]);
        exported["tacticalTerrainKindByH3"] = Pairs(raw["tacticalTerrainKindByH3"]);
        exported["initialPlacedSubUnitCountByParentId"] = Pairs(raw["initialPlacedSubUnitCountByParentId"]);
        foreach (string key in new[] { "tacticalIsSeaportByH3", "tacticalIsAirportByH3", "tacticalIsUrbanByH3", "tacticalIsRubbleByH3" })
        {
            exported[key] = new JsonArray([.. (raw[key] as JsonObject ?? []).Where(pair => pair.Value?.GetValue<bool>() == true).Select(pair => (JsonNode?)JsonValue.Create(pair.Key))]);
        }

        exported["subUnits"] = new JsonArray([.. (raw["subUnits"] as JsonArray ?? []).Select(row => (JsonNode?)Row(row?.AsObject() ?? []))]);
        return JsonDocument.Parse(exported.ToJsonString());
    }

    /// <summary>Turns a map into a list of key and value pairs.</summary>
    /// <remarks>
    /// <para>Purpose: The exported form keeps its maps as lists.</para>
    /// <para>When to use: For each map of the snapshot.</para>
    /// <para>Expected outcome: A list in the map's own order, empty for a missing map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, or null</param>
    private static JsonArray Pairs(JsonNode? map) =>
        new([.. (map as JsonObject ?? []).Select(pair => (JsonNode?)new JsonArray(JsonValue.Create(pair.Key), pair.Value?.DeepClone()))]);

    /// <summary>Turns one sub-unit into its exported row.</summary>
    /// <remarks>
    /// <para>Purpose: The exported row is a list: id, parent, player, type, cell, carrier, mercenary flag and the birth cells.</para>
    /// <para>When to use: For each sub-unit.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit as the reference wrote it</param>
    private static JsonArray Row(JsonObject unit)
    {
        JsonObject origin = unit["origin"] as JsonObject ?? [];
        return new JsonArray(
            unit["id"]?.DeepClone(),
            unit["parentUnitId"]?.DeepClone(),
            unit["player"]?.DeepClone(),
            unit["unitType"]?.DeepClone(),
            unit["h3Index"]?.DeepClone(),
            unit["embarkedOnSubUnitId"]?.DeepClone(),
            unit["isMercenary"]?.DeepClone() ?? JsonValue.Create(false),
            new JsonArray(origin["birthH3Index"]?.DeepClone(), origin["birthTacticalH3Index"]?.DeepClone()));
    }
}
