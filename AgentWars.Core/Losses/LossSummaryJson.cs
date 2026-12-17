using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Writes and reads the loss notes as JSON.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's lossSummaryJson. The text is stored in the turn notes and compared with the reference as it is, so it is written with JSON.stringify's rules.</para>
/// <para>When to use: When a turn's loss note is stored or read back.</para>
/// <para>Expected outcome: Writing gives the six groups in order. Reading never throws: a text that is not a loss note reads as an empty summary, and a row that is not a lost unit is skipped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LossSummaryJson
{
    /// <summary>Writes a summary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's serializePlayerLossSummary.</para>
    /// <para>When to use: When a note is stored.</para>
    /// <para>Expected outcome: The JSON, with the groups in order and the fields of each unit in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    public static string Write(PlayerLossSummary summary) => Write(summary, id => id.ToString());

    /// <summary>Writes a summary with its own spelling of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's losses name sub-units, which the strategic spelling cannot write.</para>
    /// <para>When to use: When a battle loss note is stored, with <see cref="TacticalLossIds.TextOf"/>.</para>
    /// <para>Expected outcome: The same JSON as the other overload, with each unit and killer ID spelled by the function.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    /// <param name="idText">Spells a unit ID.</param>
    public static string Write(PlayerLossSummary summary, Func<UnitId, string> idText)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(idText);
        return ReferenceJson.Write(LossBuckets.All.Select(bucket => KeyValuePair.Create(LossBuckets.Key(bucket), (object?)summary.Of(bucket).Select(unit => Unit(unit, idText)).ToList())).ToList());
    }

    /// <summary>Turns a lost unit into the fields of its JSON object.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reference's field order: type, name, ID, attribution.</para>
    /// <para>When to use: By Write.</para>
    /// <para>Expected outcome: A list of fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The lost unit.</param>
    /// <param name="idText">Spells a unit ID.</param>
    private static List<KeyValuePair<string, object?>> Unit(LostUnit unit, Func<UnitId, string> idText)
    {
        List<KeyValuePair<string, object?>> fields = [KeyValuePair.Create("unitType", (object?)StoredText.Of(unit.Type)), KeyValuePair.Create("displayName", (object?)unit.DisplayName)];
        if (unit.Unit is { } id)
        {
            fields.Add(KeyValuePair.Create("unitId", (object?)idText(id)));
        }

        if (unit.Attribution is { } attribution)
        {
            fields.Add(KeyValuePair.Create("attribution", (object?)Attribution(attribution, idText)));
        }

        return fields;
    }

    /// <summary>Turns an attribution into the fields of its JSON object.</summary>
    /// <remarks>
    /// <para>Purpose: The same order as the reference: owner, hex, owners responsible, killer units.</para>
    /// <para>When to use: By Unit.</para>
    /// <para>Expected outcome: A list of fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attribution">The attribution.</param>
    /// <param name="idText">Spells a unit ID.</param>
    private static List<KeyValuePair<string, object?>> Attribution(LossAttribution attribution, Func<UnitId, string> idText) =>
    [
        KeyValuePair.Create("ownerId", (object?)StoredText.Of(attribution.Owner)),
        KeyValuePair.Create("lossH3Index", (object?)attribution.LossHex?.ToString()),
        KeyValuePair.Create("responsibleOwnerIds", (object?)attribution.Responsible?.Select(StoredText.Of).ToList()),
        KeyValuePair.Create("killerUnits", (object?)attribution.Killers.Select(killer => (List<KeyValuePair<string, object?>>)[KeyValuePair.Create("unitId", (object?)idText(killer.Unit)), KeyValuePair.Create("unitType", (object?)StoredText.Of(killer.Type))]).ToList()),
    ];

    /// <summary>Reads a summary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's parsePlayerLossSummaryJson.</para>
    /// <para>When to use: When a stored note is shown in a briefing.</para>
    /// <para>Expected outcome: The summary, or an empty one for null, empty or malformed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored JSON.</param>
    public static PlayerLossSummary Read(string? text) => Read(text, UnitId.TryParse);

    /// <summary>Reads a summary with its own reading of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: The reverse of the writer that takes an ID spelling.</para>
    /// <para>When to use: When a stored battle loss note is shown, with <see cref="TacticalLossIds.ParseText"/>.</para>
    /// <para>Expected outcome: The summary, or an empty one for null, empty or malformed text. An ID the function cannot read is left out of its row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored JSON.</param>
    /// <param name="parseId">Reads a unit ID from its text.</param>
    public static PlayerLossSummary Read(string? text, Func<string?, UnitId?> parseId)
    {
        ArgumentNullException.ThrowIfNull(parseId);
        if (string.IsNullOrEmpty(text))
        {
            return PlayerLossSummary.Empty;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return PlayerLossSummary.Empty;
            }

            PlayerLossSummary summary = PlayerLossSummary.Empty;
            foreach (LossBucket bucket in LossBuckets.All)
            {
                if (document.RootElement.TryGetProperty(LossBuckets.Key(bucket), out JsonElement rows) && rows.ValueKind == JsonValueKind.Array)
                {
                    summary = summary.With(bucket, [.. rows.EnumerateArray().Select(row => ReadUnit(row, parseId)).OfType<LostUnit>()]);
                }
            }

            return summary;
        }
        catch (JsonException)
        {
            return PlayerLossSummary.Empty;
        }
    }

    /// <summary>Reads one lost unit.</summary>
    /// <remarks>
    /// <para>Purpose: Skips a row that has no name or a type that is not a unit type.</para>
    /// <para>When to use: By Read.</para>
    /// <para>Expected outcome: The unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The JSON row.</param>
    /// <param name="parseId">Reads a unit ID from its text.</param>
    private static LostUnit? ReadUnit(JsonElement row, Func<string?, UnitId?> parseId)
    {
        if (row.ValueKind != JsonValueKind.Object || !Text(row, "displayName", out string name) || !Text(row, "unitType", out string typeText) || !TryType(typeText, out UnitType type))
        {
            return null;
        }

        UnitId? id = Text(row, "unitId", out string idText) ? parseId(idText) : null;
        return new LostUnit(type, name, id, row.TryGetProperty("attribution", out JsonElement attribution) ? ReadAttribution(attribution, parseId) : null);
    }

    /// <summary>Reads an attribution.</summary>
    /// <remarks>
    /// <para>Purpose: Skips one whose owner is missing, and reads unknown owner lists as unknown.</para>
    /// <para>When to use: By ReadUnit.</para>
    /// <para>Expected outcome: The attribution, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The JSON row.</param>
    /// <param name="parseId">Reads a unit ID from its text.</param>
    private static LossAttribution? ReadAttribution(JsonElement row, Func<string?, UnitId?> parseId)
    {
        if (row.ValueKind != JsonValueKind.Object || !Text(row, "ownerId", out string ownerText) || ownerText.Length == 0 || !TryOwner(ownerText, out Owner owner))
        {
            return null;
        }

        HexCell? hex = Text(row, "lossH3Index", out string hexText) ? HexCell.TryParse(hexText) : null;
        ImmutableArray<Owner>? responsible = row.TryGetProperty("responsibleOwnerIds", out JsonElement owners) && owners.ValueKind == JsonValueKind.Array
            ? [.. owners.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString() ?? string.Empty).Where(item => TryOwner(item, out _)).Select(StoredText.ParseOwner)]
            : null;
        ImmutableArray<LossKiller> killers = row.TryGetProperty("killerUnits", out JsonElement list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(item => ReadKiller(item, parseId)).OfType<LossKiller>()]
            : [];
        return new LossAttribution(owner, hex, responsible, killers);
    }

    /// <summary>Reads one killer unit.</summary>
    /// <remarks>
    /// <para>Purpose: Skips a row with no unit ID or no known type.</para>
    /// <para>When to use: By ReadAttribution.</para>
    /// <para>Expected outcome: The killer, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The JSON row.</param>
    /// <param name="parseId">Reads a unit ID from its text.</param>
    private static LossKiller? ReadKiller(JsonElement row, Func<string?, UnitId?> parseId) =>
        row.ValueKind == JsonValueKind.Object && Text(row, "unitId", out string idText) && parseId(idText) is { } id && Text(row, "unitType", out string typeText) && TryType(typeText, out UnitType type)
            ? new LossKiller(id, type)
            : null;

    /// <summary>Reads a text field.</summary>
    /// <remarks>
    /// <para>Purpose: A field that is missing or not text is skipped.</para>
    /// <para>When to use: By the readers.</para>
    /// <para>Expected outcome: True with the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object.</param>
    /// <param name="name">The field name.</param>
    /// <param name="text">The text.</param>
    private static bool Text(JsonElement row, string name, out string text)
    {
        bool found = row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String;
        text = found ? value.GetString() ?? string.Empty : string.Empty;
        return found;
    }

    /// <summary>Reads a unit type without throwing.</summary>
    /// <remarks>
    /// <para>Purpose: Stored text may not name a type.</para>
    /// <para>When to use: By the readers.</para>
    /// <para>Expected outcome: True with the type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="type">The type.</param>
    private static bool TryType(string text, out UnitType type)
    {
        try
        {
            type = StoredText.ParseUnitType(text);
            return true;
        }
        catch (MatchStorageException)
        {
            type = default;
            return false;
        }
    }

    /// <summary>Reads an owner without throwing.</summary>
    /// <remarks>
    /// <para>Purpose: Stored text may not name an owner.</para>
    /// <para>When to use: By the readers.</para>
    /// <para>Expected outcome: True with the owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="owner">The owner.</param>
    private static bool TryOwner(string text, out Owner owner)
    {
        try
        {
            owner = StoredText.ParseOwner(text);
            return true;
        }
        catch (MatchStorageException)
        {
            owner = default;
            return false;
        }
    }
}
