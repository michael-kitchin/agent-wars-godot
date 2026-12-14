using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the messages, stances, agreements and their config values of the exported tables into a match state, and writes their rows as text for the comparison.</summary>
/// <remarks>
/// <para>Purpose: The export holds the talk of the commanders in <c>side_messages</c>, <c>side_stances</c> and <c>side_agreements</c> and in the config keys <c>ai_messages</c>, <c>side_agreement_options</c> and <c>side_agreement_limit_note_*</c>, with the reference's seat names. The port keeps them in <see cref="MatchDiplomacy"/>.</para>
/// <para>When to use: By <see cref="AiStates.Build"/>, and by <see cref="AiComparison"/> for the six tables of this type.</para>
/// <para>Expected outcome: A state whose diplomacy equals the rows, and rows of text for both sides that agree when the port stored the same facts.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
/// </remarks>
internal static class AiDiplomacyStates
{
    /// <summary>The comparison tables that this type writes rows for.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="AiComparison"/> hand a table name over without knowing the list.</para>
    /// <para>When to use: By tests that compare every table of the talk.</para>
    /// <para>Expected outcome: Messages, drafts, stances, agreements, limit notes and the two option keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> Tables { get; } = ["messages", "drafts", "stances", "agreements", "limit_notes", "diplomacy_config"];

    /// <summary>The config prefix of the limit notes.</summary>
    /// <remarks>
    /// <para>Purpose: One spelling of the frozen key prefix.</para>
    /// <para>When to use: By <see cref="Config"/>.</para>
    /// <para>Expected outcome: The prefix without a seat name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NotePrefix = "side_agreement_limit_note_";

    /// <summary>Gives the state the diplomacy of the exported tables.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the sent messages, drafts, stances and agreements, and the options and limit notes through the same config groups that the match file uses.</para>
    /// <para>When to use: Once for each state built from tables.</para>
    /// <para>Expected outcome: The state with its diplomacy and diplomacy settings set.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state whose diplomacy is filled.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="tables">The exported tables.</param>
    public static MatchState With(GameMap map, MatchState state, string[] names, AiTables tables)
    {
        SeatId Seat(string name) => SeatOf(state, names, name);
        SeatId? Recipient(string name) => string.Equals(name, "public", StringComparison.Ordinal) ? null : Seat(name);
        ImmutableArray<JsonElement> messages = tables.Of("side_messages");
        MatchState filled = state with
        {
            Diplomacy = new MatchDiplomacy
            {
                Messages = [.. messages.Where(row => AiStates.Text(row, "status") == "sent").OrderBy(row => AiStates.Number(row, "message_id")).Select(row => new SideMessage(AiStates.Number(row, "message_id"), Seat(AiStates.Text(row, "from_seat_id")), Recipient(AiStates.Text(row, "to_seat_id")), AiStates.Text(row, "body"), AiStates.Number(row, "turn_number"), AiStates.Number(row, "seen_by_recipient") == 1))],
                Drafts = [.. messages.Where(row => AiStates.Text(row, "status") == "staged").OrderBy(row => AiStates.Number(row, "message_id")).Select(row => new MessageDraft(Seat(AiStates.Text(row, "from_seat_id")), Recipient(AiStates.Text(row, "to_seat_id")), AiStates.Text(row, "body")))],
                Stances = [.. tables.Of("side_stances").Select(row => StanceOf(row, Seat)).OrderBy(stance => stance.Seat.Number).ThenBy(stance => stance.Toward.Number)],
                Agreements = [.. tables.Of("side_agreements").OrderBy(row => AiStates.Number(row, "agreement_id")).Select(row => AgreementOf(row, Seat))],
            },
        };
        IReadOnlyDictionary<string, string> values = Config(tables, names, filled);
        filled = new Core.Storage.Tables.DiplomacyConfig().Read(values, map, filled);
        return new Core.Storage.Tables.AgreementLimitNoteConfig().Read(values, map, filled);
    }

    /// <summary>Lists the diplomacy config values of the tables in the port's seat names.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the same text be read into a state and compared with what the port writes.</para>
    /// <para>When to use: By <see cref="With"/> and by the comparison.</para>
    /// <para>Expected outcome: <c>ai_messages</c> and <c>side_agreement_options</c> when the export has them, and each limit note with its seat names swapped, in key order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tables">The exported tables.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="state">The state, for its seats.</param>
    public static SortedDictionary<string, string> Config(AiTables tables, string[] names, MatchState state)
    {
        var values = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonElement row in tables.Of("game_config"))
        {
            string key = AiStates.Text(row, "key");
            string value = AiStates.Text(row, "value");
            if (key is "ai_messages" or "side_agreement_options")
            {
                values[key] = value;
            }
            else if (key.StartsWith(NotePrefix, StringComparison.Ordinal) && Array.IndexOf(names, key[NotePrefix.Length..]) >= 0)
            {
                JsonNode? note = JsonNode.Parse(value);
                foreach (JsonNode? entry in (note?["entries"] as JsonArray) ?? [])
                {
                    if (entry?["counterpartSeatId"]?.GetValue<string>() is { } other && Array.IndexOf(names, other) >= 0)
                    {
                        entry["counterpartSeatId"] = StoredText.Of(SeatOf(state, names, other));
                    }
                }

                values[NotePrefix + StoredText.Of(SeatOf(state, names, key[NotePrefix.Length..]))] = note?.ToJsonString() ?? "null";
            }
        }

        return values;
    }

    /// <summary>Writes the rows of one diplomacy table from both sides.</summary>
    /// <remarks>
    /// <para>Purpose: One place that defines the text of each row, so a difference names the first rows that only one side has.</para>
    /// <para>When to use: By <see cref="AiComparison"/>, for a table in <see cref="Tables"/>.</para>
    /// <para>Expected outcome: The rows of the state, the rows of the export, and whether their order counts. Messages and drafts are compared in order, and not by number.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for a name that is not in <see cref="Tables"/>.</para>
    /// </remarks>
    /// <param name="table">The table name.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="wanted">The exported tables.</param>
    public static (string[] Got, string[] Expected, bool Ordered) Rows(string table, GameMap map, MatchState state, string[] names, AiTables wanted)
    {
        string Name(SeatId seat) => names[state.Seats.ToList().FindIndex(candidate => candidate.Id == seat)];
        string To(SeatId? seat) => seat is { } found ? Name(found) : "public";
        string Flag(bool value) => value ? "1" : "0";
        string Optional(JsonElement row, string column) => row.GetProperty(column).ValueKind switch
        {
            JsonValueKind.Null => "-",
            JsonValueKind.Number => AiStates.Number(row, column).ToString(CultureInfo.InvariantCulture),
            _ => AiStates.Text(row, column),
        };
        string Number(JsonElement row, string column) => AiStates.Number(row, column).ToString(CultureInfo.InvariantCulture);
        MatchDiplomacy diplomacy = state.Diplomacy;
        IEnumerable<JsonElement> StoredMessages(string status) => wanted.Of("side_messages").Where(row => AiStates.Text(row, "status") == status).OrderBy(row => AiStates.Number(row, "message_id"));
        return table switch
        {
            "messages" => (
                [.. diplomacy.Messages.Select(message => $"{Name(message.From)}|{To(message.To)}|{message.Text}|{message.TurnNumber}|{Flag(message.IsSeen)}")],
                [.. StoredMessages("sent").Select(row => $"{AiStates.Text(row, "from_seat_id")}|{AiStates.Text(row, "to_seat_id")}|{AiStates.Text(row, "body")}|{Number(row, "turn_number")}|{Number(row, "seen_by_recipient")}")],
                true),
            "drafts" => (
                [.. diplomacy.Drafts.Select(draft => $"{Name(draft.From)}|{To(draft.To)}|{draft.Text}")],
                [.. StoredMessages("staged").Select(row => $"{AiStates.Text(row, "from_seat_id")}|{AiStates.Text(row, "to_seat_id")}|{AiStates.Text(row, "body")}")],
                true),
            "stances" => (
                [.. diplomacy.Stances.Select(stance => $"{Name(stance.Seat)}|{Name(stance.Toward)}|{StanceNames.Of(stance.Stance)}|{stance.Reason}|{stance.TurnNumber}|{stance.Trust?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{stance.Threat?.ToString(CultureInfo.InvariantCulture) ?? "-"}")],
                [.. wanted.Of("side_stances").Select(row => $"{AiStates.Text(row, "seat_id")}|{AiStates.Text(row, "toward_seat_id")}|{AiStates.Text(row, "stance")}|{AiStates.Text(row, "reason")}|{Number(row, "updated_turn")}|{Optional(row, "trust")}|{Optional(row, "threat")}")],
                false),
            "agreements" => (
                [.. diplomacy.Agreements.Select(row => $"{row.Id}|{Name(row.Seat)}|{Name(row.Counterpart)}|{AgreementNames.Of(row.Kind)}|{row.Terms}|{JsonSerializer.Serialize(row.Zone.IsDefault ? [] : row.Zone.Select(cell => cell.ToString()))}|{(row.Against is { } against ? Name(against) : "-")}|{row.StartTurn}|{row.EndTurn}|{AgreementNames.Of(row.Status)}|{AgreementNames.Of(row.Intent)}|{row.Reason}|{row.UpdatedTurn}|{(row.Decision is { } decision ? AgreementNames.Of(decision) : "-")}|{row.DecisionReason ?? "-"}|{row.DecisionTurn?.ToString(CultureInfo.InvariantCulture) ?? "-"}")],
                [.. wanted.Of("side_agreements").Select(row => $"{Number(row, "agreement_id")}|{AiStates.Text(row, "seat_id")}|{AiStates.Text(row, "counterpart_seat_id")}|{AiStates.Text(row, "kind")}|{AiStates.Text(row, "terms")}|{AiStates.Text(row, "zone_h3_json")}|{Optional(row, "against_seat_id")}|{Number(row, "start_turn")}|{Number(row, "end_turn")}|{AiStates.Text(row, "status")}|{AiStates.Text(row, "intent")}|{AiStates.Text(row, "reason")}|{Number(row, "updated_turn")}|{Optional(row, "decision")}|{Optional(row, "decision_reason")}|{Optional(row, "decision_turn")}")],
                false),
            "limit_notes" => (
                [.. new Core.Storage.Tables.AgreementLimitNoteConfig().Write(map, state).OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}")],
                [.. Config(wanted, names, state).Where(pair => pair.Key.StartsWith(NotePrefix, StringComparison.Ordinal)).Select(pair => $"{pair.Key}={pair.Value}")],
                true),
            "diplomacy_config" => (
                [.. new Core.Storage.Tables.DiplomacyConfig().Write(map, state).Where(pair => pair.Key is "ai_messages" or "side_agreement_options").OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}")],
                [.. Config(wanted, names, state).Where(pair => !pair.Key.StartsWith(NotePrefix, StringComparison.Ordinal)).Select(pair => $"{pair.Key}={pair.Value}")],
                true),
            _ => throw new ArgumentException("Unknown table " + table, nameof(table)),
        };
    }

    /// <summary>Finds the port's seat for an exported seat name.</summary>
    /// <remarks>
    /// <para>Purpose: The export names seats human, opponent, opponent2 and so on, and the port names them by number.</para>
    /// <para>When to use: For every seat column of the three tables.</para>
    /// <para>Expected outcome: The seat in the place of the name.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a name that is not a seat.</para>
    /// </remarks>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="name">The exported name.</param>
    private static SeatId SeatOf(MatchState state, string[] names, string name)
    {
        int index = Array.IndexOf(names, name);
        return index >= 0 ? state.Seats[index].Id : throw new InvalidDataException($"No seat is called {name}.");
    }

    /// <summary>Builds one stance from its row.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the columns of <c>side_stances</c>.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: The stance.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a stance word that is not known.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="seat">Finds the seat of an exported name.</param>
    private static SideStance StanceOf(JsonElement row, Func<string, SeatId> seat) => new(
        seat(AiStates.Text(row, "seat_id")),
        seat(AiStates.Text(row, "toward_seat_id")),
        StanceNames.TryParse(AiStates.Text(row, "stance")) ?? throw new InvalidDataException("Unknown stance."),
        AiStates.Text(row, "reason"),
        AiStates.Number(row, "updated_turn"))
    {
        Trust = Count(row, "trust"),
        Threat = Count(row, "threat"),
    };

    /// <summary>Builds one agreement from its row.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the columns of <c>side_agreements</c>.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: The agreement, with its number as the reference stored it.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a word that is not known.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="seat">Finds the seat of an exported name.</param>
    private static SideAgreement AgreementOf(JsonElement row, Func<string, SeatId> seat) => new(
        AiStates.Number(row, "agreement_id"),
        seat(AiStates.Text(row, "seat_id")),
        seat(AiStates.Text(row, "counterpart_seat_id")),
        AgreementNames.TryParseKind(AiStates.Text(row, "kind")) ?? throw new InvalidDataException("Unknown kind."),
        AiStates.Number(row, "start_turn"),
        AiStates.Number(row, "end_turn"))
    {
        Terms = AiStates.Text(row, "terms"),
        Zone = [.. JsonDocument.Parse(AiStates.Text(row, "zone_h3_json")).RootElement.EnumerateArray().Select(cell => HexCell.TryParse(cell.GetString() ?? string.Empty) ?? throw new InvalidDataException("Bad zone cell."))],
        Against = AiStates.OptionalText(row, "against_seat_id") is { } against ? seat(against) : null,
        Status = AgreementNames.TryParseStatus(AiStates.Text(row, "status")) ?? throw new InvalidDataException("Unknown status."),
        Intent = AgreementNames.TryParseIntent(AiStates.Text(row, "intent")) ?? throw new InvalidDataException("Unknown intent."),
        Reason = AiStates.Text(row, "reason"),
        UpdatedTurn = AiStates.Number(row, "updated_turn"),
        Decision = AiStates.OptionalText(row, "decision") is { } decision ? AgreementNames.TryParseDecision(decision) ?? throw new InvalidDataException("Unknown decision.") : null,
        DecisionReason = AiStates.OptionalText(row, "decision_reason"),
        DecisionTurn = Count(row, "decision_turn"),
    };

    /// <summary>Reads a number column that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Trust, threat and the decision turn are null for most rows.</para>
    /// <para>When to use: By <see cref="StanceOf"/> and <see cref="AgreementOf"/>.</para>
    /// <para>Expected outcome: The number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    private static int? Count(JsonElement row, string column) => row.GetProperty(column).ValueKind == JsonValueKind.Number ? row.GetProperty(column).GetInt32() : null;
}
