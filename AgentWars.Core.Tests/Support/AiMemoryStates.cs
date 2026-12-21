using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the commander memory of the exported tables into a match state.</summary>
/// <remarks>
/// <para>Purpose: The export holds each commander's notes, callbacks, losses, turn notes, broadcasts and config values as the reference stored them, with the reference's seat names, and the port keeps them in <see cref="CommanderMemory"/>.</para>
/// <para>When to use: By <see cref="AiStates.Build"/>, and by the comparison of the commander tables.</para>
/// <para>Expected outcome: Each seat's memory filled from the rows, and the config values in the port's seat names.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
/// </remarks>
internal static class AiMemoryStates
{
    /// <summary>The config keys that hold an object with one entry for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes these as one JSON object keyed by seat name.</para>
    /// <para>When to use: By <see cref="Config"/>.</para>
    /// <para>Expected outcome: The seven keys that the port reads into the memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] SeatObjectKeys = ["campaign_objectives", "postures", "operations", "operation_offers", "operation_events", "operation_notes", "hold_automatic_fire_against", "hold_automatic_fire_against_plan_picks", "queue_paused_hexes", "sight_cue_seen_units"];

    /// <summary>The prefixes of config keys that another reader compares.</summary>
    /// <remarks>
    /// <para>Purpose: Names the keys that <see cref="Config"/> does not read because a more specific reader owns them: the notes that cut an agreement short (<c>side_agreement_limit_note_</c>, compared with the agreement tables) and the open battle with its stash and baseline (<c>tactical_</c>, rebuilt from the battle snapshot by the battle tests).</para>
    /// <para>When to use: By <see cref="Config"/>.</para>
    /// <para>Expected outcome: Two prefixes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] ReadElsewhere = ["side_agreement_limit_note_", "tactical_"];

    /// <summary>The match settings that the config table holds and that no turn or consultation writes.</summary>
    /// <remarks>
    /// <para>Purpose: Names the keys that <see cref="Config"/> leaves out on purpose. They are the options of the match, chosen at its start and read when the opening state is built, so a replay of a turn or a consultation cannot change them, and the port keeps them in the match settings and not in the commander config.</para>
    /// <para>When to use: By <see cref="Config"/>, which fails on any other key that it does not compare.</para>
    /// <para>Expected outcome: The option keys of the exports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] SettingKeys =
    [
        "ai_messages", "ai_only_battles", "ai_only_beat_limit", "fog_of_war_enabled", "game_map_id", "game_seed", "game_size", "origin_bonus_enabled", "origin_bonus_level",
        "scenario_id", "side_agreement_options", "sight_cues", "start_month", "tech_bonus_enabled", "tech_bonus_level", "terrain_bonus_enabled", "terrain_bonus_level",
        "turn_limit", "victory_rule", "weather_bonus_enabled", "weather_bonus_level",
    ];

    /// <summary>Gives the memory of each seat from the exported rows.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the memory that the tables and the config values describe.</para>
    /// <para>When to use: Once for each state that is built from tables.</para>
    /// <para>Expected outcome: The state with each seat's memory set.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state whose seats get a memory.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="tables">The exported tables.</param>
    public static MatchState With(GameMap map, MatchState state, string[] names, AiTables tables)
    {
        MatchState filled = state with
        {
            Seats = [.. state.Seats.Select((seat, index) => seat with { Memory = MemoryOf(state, names, tables, names[index]) })],
        };
        SortedDictionary<string, string> values = Config(tables, names, state);
        filled = new Core.Storage.Tables.CommanderConfig().Read(values, map, filled);
        filled = new Core.Storage.Tables.UnitSequenceConfig().Read(values, map, filled);
        filled = new Core.Storage.Tables.QueuePauseConfig().Read(values, map, filled);
        // The option is a setting, so it is not among the commander values, and a missing row would read as off.
        string cues = tables.Of("game_config").Where(row => AiStates.Text(row, "key") == "sight_cues").Select(row => AiStates.Text(row, "value")).FirstOrDefault() ?? "0";
        return new Core.Storage.Tables.SightCueConfig().Read(new SortedDictionary<string, string>(values, StringComparer.Ordinal) { ["sight_cues"] = cues }, map, filled);
    }

    /// <summary>Lists the commander config values of the tables in the port's seat names.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the same text be read into a state and compared with what the port writes.</para>
    /// <para>When to use: By <see cref="With"/> and by the comparison.</para>
    /// <para>Expected outcome: The values in key order. An empty plan pick list, an empty list of new contacts and a consultation turn of 0 are left out, because the port stores nothing for them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tables">The exported tables.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="state">The state, for its seats.</param>
    public static SortedDictionary<string, string> Config(AiTables tables, string[] names, MatchState state)
    {
        string Port(string name) => StoredText.Of(state.Seats[Array.IndexOf(names, name)].Id);
        var values = new SortedDictionary<string, string>(StringComparer.Ordinal);
        List<string> unknown = [];
        foreach (JsonElement row in tables.Of("game_config"))
        {
            string key = AiStates.Text(row, "key");
            string value = AiStates.Text(row, "value");
            if (SettingKeys.Contains(key, StringComparer.Ordinal))
            {
                continue;
            }

            if (SeatObjectKeys.Contains(key, StringComparer.Ordinal))
            {
                JsonNode? renamed = Rename(JsonNode.Parse(value), names, Port, key);
                if (renamed is JsonObject { Count: > 0 })
                {
                    values[key] = renamed.ToJsonString();
                }

                continue;
            }

            bool known = false;
            foreach (string name in names)
            {
                if (key == $"ai_last_consultation_turn_{name}" || key == $"fog_new_contacts_{name}" || key == $"ai_tool_limit_exceeded_last_turn_{name}")
                {
                    known = true;
                }

                foreach (string prefix in new[] { "unit_id_sequence_", "unit_display_sequence_" })
                {
                    if (key.StartsWith($"{prefix}{name}_", StringComparison.Ordinal))
                    {
                        values[$"{prefix}{Port(name)}_{key[(prefix.Length + name.Length + 1)..]}"] = value;
                        known = true;
                    }
                }

                if (key == $"ai_last_consultation_turn_{name}" && value != "0")
                {
                    values[$"ai_last_consultation_turn_{Port(name)}"] = value;
                }
                else if (key == $"fog_new_contacts_{name}" && value != "[]")
                {
                    values[$"fog_new_contacts_{Port(name)}"] = value;
                }
                else if (key == $"ai_tool_limit_exceeded_last_turn_{name}" && value == "1")
                {
                    values[$"ai_tool_limit_exceeded_last_turn_{Port(name)}"] = value;
                }
            }

            if (!known && !ReadElsewhere.Any(prefix => key.StartsWith(prefix, StringComparison.Ordinal)))
            {
                unknown.Add(key);
            }
        }

        if (unknown.Count > 0)
        {
            throw new InvalidDataException($"These config keys are neither compared, nor read elsewhere, nor listed as match settings: {string.Join(", ", unknown.Distinct())}.");
        }

        return values;
    }

    /// <summary>Renames the seats in one per-seat config object.</summary>
    /// <remarks>
    /// <para>Purpose: The export names seats <c>opponent</c>, <c>opponent2</c> and so on, and the port names them <c>seat1</c> and so on, also inside the spared-side lists.</para>
    /// <para>When to use: By <see cref="Config"/>.</para>
    /// <para>Expected outcome: The object with its keys renamed and sorted, and the entries that the port does not store left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The parsed value.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="port">Maps a seat name of the export to the port's text.</param>
    /// <param name="key">The config key.</param>
    private static JsonObject Rename(JsonNode? node, string[] names, Func<string, string> port, string key)
    {
        var result = new JsonObject();
        if (node is not JsonObject source)
        {
            return result;
        }

        foreach ((string name, JsonNode? value) in source.OrderBy(entry => port(entry.Key), StringComparer.Ordinal))
        {
            if (Array.IndexOf(names, name) < 0 || value is null)
            {
                continue;
            }

            if (key == "hold_automatic_fire_against" && value is JsonObject spared)
            {
                var inner = new JsonObject();
                foreach ((string other, JsonNode? turn) in spared.OrderBy(entry => port(entry.Key), StringComparer.Ordinal))
                {
                    if (Array.IndexOf(names, other) >= 0 && other != name && turn is not null)
                    {
                        inner[port(other)] = turn.DeepClone();
                    }
                }

                if (inner.Count > 0)
                {
                    result[port(name)] = inner;
                }

                continue;
            }

            if (key == "hold_automatic_fire_against_plan_picks" && value is JsonArray { Count: 0 })
            {
                continue;
            }

            result[port(name)] = value.DeepClone();
        }

        return result;
    }

    /// <summary>Builds the memory of one seat from the table rows.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the notes, callbacks, combat, losses, turn notes and broadcasts of the seat in their stored order.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: A memory with those lists, and nothing else, because the config values are read afterwards.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="tables">The exported tables.</param>
    /// <param name="name">The seat's name in the export.</param>
    private static CommanderMemory MemoryOf(MatchState state, string[] names, AiTables tables, string name) => new()
    {
        Entries = [.. tables.Of("ai_memory").Where(row => AiStates.Text(row, "player_id") == name).Select(EntryOf)],
        Callbacks = [.. tables.Of("ai_callback_subscriptions").Where(row => AiStates.Text(row, "player_id") == name).Select(row => new CallbackSubscription(AiStates.Text(row, "event_type"), AiStates.Text(row, "params"), AiStates.Number(row, "subscribed_turn")))],
        CombatSinceConsultation = [.. tables.Of("ai_combat_since_consultation").Where(row => AiStates.Text(row, "player_id") == name).Select(row => AiStates.Unit(row, "unit_id"))],
        LossEvents = [.. tables.Of("ai_loss_events_since_consultation").Where(row => AiStates.Text(row, "player_id") == name).Select(row => LossOf(state, names, row))],
        TurnNotes = [.. tables.Of("turn_notes_history").Where(row => AiStates.Text(row, "seat_id") == name && AiStates.Text(row, "scope") == "strategic" && string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id"))).Select(row => NoteOf(state, names, row))],
        BattleLosses = [.. tables.Of("turn_notes_history").Where(row => AiStates.Text(row, "seat_id") == name && AiStates.Text(row, "scope") == "strategic" && !string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id"))).Select(row => new BattleLossEntry(new BattleId(AiStates.Text(row, "battle_id")), AiStates.Number(row, "turn_number"), PortNames(state, names, AiStates.OptionalText(row, "own_loss_json")), PortNames(state, names, AiStates.OptionalText(row, "enemy_loss_json"))))],
        Broadcasts = [.. tables.Of("commander_propaganda").Where(row => AiStates.Text(row, "seat_id") == name && string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id"))).Select(row => new Broadcast(AiStates.Number(row, "turn_number"), AiStates.Text(row, "body")))],
        BattleBeats = [.. tables.Of("commander_propaganda").Where(row => AiStates.Text(row, "seat_id") == name && !string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id"))).GroupBy(row => AiStates.Text(row, "battle_id")).SelectMany(group => group.Select((row, index) => new BattleBeatEntry(new BattleId(group.Key), row.TryGetProperty("beat_number", out JsonElement beat) ? beat.GetInt32() : index + 1, null, AiStates.Text(row, "body")) { StrategicTurn = AiStates.Number(row, "turn_number") })).Concat(tables.Of("turn_notes_history").Where(row => AiStates.Text(row, "seat_id") == name && AiStates.Text(row, "scope") == "tactical" && !string.IsNullOrEmpty(AiStates.OptionalText(row, "strategy_text"))).Select(row => new BattleBeatEntry(new BattleId(AiStates.Text(row, "battle_id")), AiStates.Number(row, "turn_number"), AiStates.Text(row, "strategy_text"), string.Empty)))],
    };

    /// <summary>Builds one note from its row.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the columns of <c>ai_memory</c>.</para>
    /// <para>When to use: By <see cref="MemoryOf"/>.</para>
    /// <para>Expected outcome: The note.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static MemoryEntry EntryOf(JsonElement row) => new(AiStates.Text(row, "key"), AiStates.Text(row, "content"), MemoryText.ParseTier(AiStates.Text(row, "tier")), AiStates.Number(row, "created_turn"))
    {
        ExpiresTurn = Optional(row, "expires_turn"),
        RecurringInterval = Optional(row, "recurring_interval"),
        NextTriggerTurn = Optional(row, "next_trigger_turn"),
        LastTriggeredTurn = Optional(row, "last_triggered_turn"),
        Tags = [.. JsonDocument.Parse(AiStates.Text(row, "tags")).RootElement.EnumerateArray().Select(tag => tag.GetString() ?? string.Empty)],
    };

    /// <summary>Builds one loss event from its row.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the columns of <c>ai_loss_events_since_consultation</c>.</para>
    /// <para>When to use: By <see cref="MemoryOf"/>.</para>
    /// <para>Expected outcome: The event.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="row">The row.</param>
    private static LossEvent LossOf(MatchState state, string[] names, JsonElement row) => new(
        AiStates.Number(row, "turn_number"),
        AiStates.Unit(row, "victim_unit_id"),
        CombatStates.OwnerOf(state, names, AiStates.Text(row, "victim_player")),
        MemoryText.ParseCause(AiStates.Text(row, "cause")),
        [.. JsonDocument.Parse(AiStates.Text(row, "killer_ids_json")).RootElement.EnumerateArray().Select(unit => UnitId.TryParse(unit.GetString()) ?? throw new InvalidDataException("Bad killer"))]);

    /// <summary>Builds one turn note from its row.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the columns of <c>turn_notes_history</c>. The loss texts name sides by the export's seat names, and the port reads them by its own, so each quoted name is swapped for the port's.</para>
    /// <para>When to use: By <see cref="MemoryOf"/>.</para>
    /// <para>Expected outcome: The note, with its loss texts in the port's seat names.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="row">The row.</param>
    private static TurnNote NoteOf(MatchState state, string[] names, JsonElement row) => new(AiStates.Number(row, "turn_number"), AiStates.OptionalText(row, "strategy_text"))
    {
        MessageText = AiStates.OptionalText(row, "message_text"),
        OwnLossJson = PortNames(state, names, AiStates.OptionalText(row, "own_loss_json")),
        EnemyLossJson = PortNames(state, names, AiStates.OptionalText(row, "enemy_loss_json")),
    };

    /// <summary>Swaps the exported seat names in a stored text for the port's.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces each quoted seat name in one pass, so a port name that equals another exported name is not replaced twice.</para>
    /// <para>When to use: By <see cref="NoteOf"/>.</para>
    /// <para>Expected outcome: The text with the port's names, or null for null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="json">The stored text, or null.</param>
    private static string? PortNames(MatchState state, string[] names, string? json) =>
        json is null
            ? null
            : System.Text.RegularExpressions.Regex.Replace(json, "\"(" + string.Join('|', names.Select(System.Text.RegularExpressions.Regex.Escape)) + ")\"", match => $"\"{StoredText.Of(Owner.Of(state.Seats[Array.IndexOf(names, match.Groups[1].Value)].Id))}\"");

    /// <summary>Reads a number column that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Several columns of <c>ai_memory</c> are null for most rows.</para>
    /// <para>When to use: By <see cref="EntryOf"/>.</para>
    /// <para>Expected outcome: The number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    private static int? Optional(JsonElement row, string column) => row.GetProperty(column).ValueKind == JsonValueKind.Number ? row.GetProperty(column).GetInt32() : null;
}
