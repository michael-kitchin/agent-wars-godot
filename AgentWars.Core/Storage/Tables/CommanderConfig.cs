using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The game configuration values that hold what commanders remember.</summary>
/// <remarks>
/// <para>Purpose: Stores the campaign, posture, operations, offer, event turn, note, spared sides, plan picks, last consultation turn, new contacts, tool limit mark and attack mix under the keys of the reference. The attack mix key <c>attack_mixes</c> is new: the reference keeps the mix only in memory, so a loaded match could not go on as it would have.</para>
/// <para>When to use: By the list of config groups.</para>
/// <para>Expected outcome: A value only for each seat that has something to store, so a match with no model-led seat adds no key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CommanderConfig : IConfigGroup
{
    /// <summary>Writes every commander value of the state.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the memory of each seat in the reference's format and order.</para>
    /// <para>When to use: When a turn is written.</para>
    /// <para>Expected outcome: The keys that have a value, with seats in ordinal order of their text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to write.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (KeyValuePair<string, string> pair in PerSeat(state, "campaign_objectives", memory => memory.Campaign is { } campaign ? CommanderJson.Write(campaign) : null))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "postures", memory => memory.Posture is { } posture ? CommanderJson.Write(posture) : null))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "operations", memory => memory.Operations.IsDefaultOrEmpty ? null : new JsonArray([.. memory.Operations.OrderBy(operation => operation.Id, StringComparer.Ordinal).Select(operation => (JsonNode?)CommanderJson.Write(operation))])))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "operation_offers", memory => memory.OperationOffer is { AnnouncedTurn: null, ClearOfferTurn: null } ? null : new JsonObject { ["announcedTurn"] = memory.OperationOffer.AnnouncedTurn, ["clearOfferTurn"] = memory.OperationOffer.ClearOfferTurn }))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "operation_events", memory => memory.OperationEventTurn is { } turn ? JsonValue.Create(turn) : null))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "operation_notes", memory => memory.OperationNote is { } note ? new JsonObject { ["turn"] = note.Turn, ["text"] = note.Text } : null))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "hold_automatic_fire_against", memory => Spared(memory)))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "hold_automatic_fire_against_plan_picks", memory => memory.PlannedAttacks.IsDefaultOrEmpty ? null : new JsonArray([.. memory.PlannedAttacks.Select(pick => (JsonNode?)new JsonObject { ["unitId"] = pick.Unit.ToString(), ["targetH3Index"] = pick.Target.ToString() })])))
        {
            yield return pair;
        }

        foreach (KeyValuePair<string, string> pair in PerSeat(state, "attack_mixes", memory => memory.LastAttackMix is { } mix ? new JsonObject { ["turnNumber"] = mix.TurnNumber, ["aiAttackers"] = Texts(mix.Attackers), ["hittableHumans"] = Texts(mix.Targets) } : null))
        {
            yield return pair;
        }

        foreach (MatchSeat seat in state.Seats)
        {
            string text = StoredText.Of(seat.Id);
            if (seat.Memory.LastConsultationTurn > 0)
            {
                yield return new($"ai_last_consultation_turn_{text}", seat.Memory.LastConsultationTurn.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            if (seat.Memory.ToolLimitExceeded)
            {
                yield return new($"ai_tool_limit_exceeded_last_turn_{text}", "1");
            }

            if (!seat.Memory.NewContacts.IsDefaultOrEmpty)
            {
                yield return new($"fog_new_contacts_{text}", StoredJson.Write(seat.Memory.NewContacts.Select(StoredText.Of).ToArray()));
            }
        }
    }

    /// <summary>Reads every commander value into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the memory of each seat, and drops an invalid entry as the reference does.</para>
    /// <para>When to use: When a match file is read, after the seats.</para>
    /// <para>Expected outcome: The state with the seats' memory filled in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The game configuration.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state read so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        state = Each(values, state, "campaign_objectives", (memory, value) => memory with { Campaign = CommanderJson.ReadCampaign(value) });
        state = Each(values, state, "postures", (memory, value) => memory with { Posture = CommanderJson.ReadPosture(value) });
        state = Each(values, state, "operations", (memory, value) => memory with { Operations = value.ValueKind == JsonValueKind.Array ? [.. value.EnumerateArray().Select(CommanderJson.ReadOperation).OfType<Operation>().OrderBy(operation => operation.Id, StringComparer.Ordinal)] : [] });
        state = Each(values, state, "operation_offers", (memory, value) => value.ValueKind == JsonValueKind.Object ? memory with { OperationOffer = new OperationOffer(CommanderJson.Whole(value, "announcedTurn"), CommanderJson.Whole(value, "clearOfferTurn")) } : memory);
        state = Each(values, state, "operation_events", (memory, value) => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int turn) ? memory with { OperationEventTurn = turn } : memory);
        state = Each(values, state, "operation_notes", (memory, value) => CommanderJson.Whole(value, "turn") is { } turn && CommanderJson.Text(value, "text") is { Length: > 0 } text ? memory with { OperationNote = new OperationNote(turn, text) } : memory);
        state = Each(values, state, "hold_automatic_fire_against", (memory, value) => memory with { SparedSides = ReadSpared(value) });
        state = Each(values, state, "hold_automatic_fire_against_plan_picks", (memory, value) => memory with { PlannedAttacks = ReadPicks(value) });
        state = Each(values, state, "attack_mixes", (memory, value) => CommanderJson.Whole(value, "turnNumber") is { } turn ? memory with { LastAttackMix = new AttackMix(turn, ReadTexts(value, "aiAttackers"), ReadTexts(value, "hittableHumans")) } : memory);
        foreach (MatchSeat seat in state.Seats)
        {
            string text = StoredText.Of(seat.Id);
            int last = values.TryGetValue($"ai_last_consultation_turn_{text}", out string? turn) && int.TryParse(turn, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
            ImmutableArray<UnitId> contacts = values.TryGetValue($"fog_new_contacts_{text}", out string? json) ? [.. StoredJson.Read<string[]>(json).Select(StoredText.ParseUnit)] : [];
            bool limit = values.TryGetValue($"ai_tool_limit_exceeded_last_turn_{text}", out string? mark) && mark == "1";
            state = state.WithSeat(seat.Id, own => own with { Memory = own.Memory with { LastConsultationTurn = last, NewContacts = contacts, ToolLimitExceeded = limit } });
        }

        return state;
    }

    /// <summary>Writes one config key that holds a value for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Every per-seat object of the reference is a JSON object keyed by seat, sorted by key.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: No pair when no seat has a value, otherwise one pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="key">The config key.</param>
    /// <param name="value">Reads the node of one seat, or null when the seat has none.</param>
    private static IEnumerable<KeyValuePair<string, string>> PerSeat(MatchState state, string key, Func<CommanderMemory, JsonNode?> value)
    {
        var record = new JsonObject();
        foreach (MatchSeat seat in state.Seats.OrderBy(seat => StoredText.Of(seat.Id), StringComparer.Ordinal))
        {
            if (value(seat.Memory) is { } node)
            {
                record[StoredText.Of(seat.Id)] = node;
            }
        }

        if (record.Count > 0)
        {
            yield return new(key, record.ToJsonString());
        }
    }

    /// <summary>Applies one config key to the seats that it names.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that the key names but the match does not have is skipped, and a value that is not an object is ignored.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The state with the memory of each named seat changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The game configuration.</param>
    /// <param name="state">The state.</param>
    /// <param name="key">The config key.</param>
    /// <param name="change">Changes a seat's memory from its stored value.</param>
    private static MatchState Each(IReadOnlyDictionary<string, string> values, MatchState state, string key, Func<CommanderMemory, JsonElement, CommanderMemory> change)
    {
        if (!values.TryGetValue(key, out string? json))
        {
            return state;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            // The reference logs a value that cannot be parsed and reads it as empty, so one damaged value costs only its own key.
            return state;
        }

        using JsonDocument opened = document;
        if (opened.RootElement.ValueKind != JsonValueKind.Object)
        {
            return state;
        }

        foreach (JsonProperty entry in opened.RootElement.EnumerateObject())
        {
            if (SeatId.TryParse(entry.Name) is { } seat)
            {
                JsonElement value = entry.Value.Clone();
                state = state.WithSeat(seat, own => own with { Memory = change(own.Memory, value) });
            }
        }

        return state;
    }

    /// <summary>Writes the spared sides of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves out a seat with no one listed, and never lists a seat as its own spared side.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: An object of side to turn, or null when the seat spares no one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="memory">The seat's memory.</param>
    private static JsonObject? Spared(CommanderMemory memory)
    {
        if (memory.SparedSides.IsDefaultOrEmpty)
        {
            return null;
        }

        var record = new JsonObject();
        foreach (SparedSide spared in memory.SparedSides.OrderBy(spared => StoredText.Of(spared.Side), StringComparer.Ordinal))
        {
            record[StoredText.Of(spared.Side)] = spared.ListedTurn;
        }

        return record;
    }

    /// <summary>Reads the spared sides of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps only entries whose side is a seat and whose turn is a whole number.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The sides with their turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The stored object.</param>
    private static ImmutableArray<SparedSide> ReadSpared(JsonElement value) =>
        value.ValueKind != JsonValueKind.Object
            ? []
            : [.. value.EnumerateObject().Where(entry => SeatId.TryParse(entry.Name) is not null && entry.Value.ValueKind == JsonValueKind.Number && entry.Value.TryGetInt32(out _))
                .Select(entry => new SparedSide(SeatId.TryParse(entry.Name) ?? new SeatId(1), entry.Value.GetInt32()))];

    /// <summary>Reads the plan picks of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps only picks that name a unit and a hex.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The picks in stored order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The stored array.</param>
    private static ImmutableArray<PlannedAttack> ReadPicks(JsonElement value) =>
        value.ValueKind != JsonValueKind.Array
            ? []
            : [.. value.EnumerateArray().Select(pick => CommanderJson.Text(pick, "unitId") is { } unit && UnitId.TryParse(unit) is { } id && CommanderJson.Text(pick, "targetH3Index") is { } target && HexCell.TryParse(target) is { } cell ? new PlannedAttack(id, cell) : null).OfType<PlannedAttack>()];

    /// <summary>Writes a list of texts as a JSON array.</summary>
    /// <remarks>
    /// <para>Purpose: The attack mix stores its two lists as arrays of texts.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: A JSON array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="texts">The texts.</param>
    private static JsonArray Texts(ImmutableArray<string> texts) => new([.. (texts.IsDefault ? [] : texts).Select(text => (JsonNode?)text)]);

    /// <summary>Reads a list of texts from a property.</summary>
    /// <remarks>
    /// <para>Purpose: The attack mix stores its two lists as arrays of texts.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The texts, or none when the property is missing or not an array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="name">The property name.</param>
    private static ImmutableArray<string> ReadTexts(JsonElement value, string name) =>
        value.TryGetProperty(name, out JsonElement list) && list.ValueKind == JsonValueKind.Array ? [.. list.EnumerateArray().Where(text => text.ValueKind == JsonValueKind.String).Select(text => text.GetString() ?? string.Empty)] : [];
}
