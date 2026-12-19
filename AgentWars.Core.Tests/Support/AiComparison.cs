using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Compares a match state with the tables that the reference exported.</summary>
/// <remarks>
/// <para>Purpose: Turns both sides into the same lines of text, one for each row, so that a difference names its table and its row.</para>
/// <para>When to use: By the tests that build a state from tables, and by the tests that play an exported turn.</para>
/// <para>Expected outcome: A list of differences, empty when the tables agree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AiComparison
{
    /// <summary>The tables that a turn must reproduce exactly.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the turn tests compare. Intel is checked on its own. The turn tests of led seats add the cargo, the standing orders and the operation memory, which the operations after the turn change.</para>
    /// <para>When to use: As the default of <see cref="Differences"/>.</para>
    /// <para>Expected outcome: Table names in the order they are reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> TurnTables { get; } = ["units", "control", "rubble", "fortified", "infrastructure", "queues", "progress", "credits", "hire_orders", "out", "turn", "seat_facts"];

    /// <summary>The tables a turn changes when its seats are led by a model.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the loss notes, loss events and new contacts to the tables of a turn.</para>
    /// <para>When to use: In the tests that replay exported turns with every AI seat led.</para>
    /// <para>Expected outcome: The turn tables followed by the three memory tables.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> LedTurnTables { get; } = [.. TurnTables, "cargo", "standing_orders", "turn_notes", "ai_losses", "contacts", "commander_config"];

    /// <summary>The tables and config values that hold what commanders remember.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the round trip compares for the commander memory. The turn tests add them as the turn leaves its notes behind.</para>
    /// <para>When to use: By the tests of <see cref="AiStates"/>.</para>
    /// <para>Expected outcome: Notes, callbacks, combat, losses, turn notes, broadcasts and the commander config values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> MemoryTables { get; } = ["ai_memory", "ai_callbacks", "ai_combat", "ai_losses", "turn_notes", "propaganda", "commander_config"];

    /// <summary>Every table that a state can be rebuilt from.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the round trip of a state through its tables compares.</para>
    /// <para>When to use: By the tests of <see cref="AiStates"/>.</para>
    /// <para>Expected outcome: The turn tables, with cargo, standing orders and intel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> AllTables { get; } = [.. TurnTables, "cargo", "standing_orders", "hex_intel", "unit_intel", .. MemoryTables];

    /// <summary>Every table of the talk exports, with the messages, stances and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the round trip of a talk state compares. The tables of the earlier exports are left out of <see cref="AllTables"/>, because their consultations change them in ways the replays do not compare.</para>
    /// <para>When to use: By the tests of the talk exports.</para>
    /// <para>Expected outcome: Every table of <see cref="AllTables"/> followed by the six tables of <see cref="AiDiplomacyStates.Tables"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> TalkTables { get; } = [.. AllTables, .. AiDiplomacyStates.Tables];

    /// <summary>Writes the beat of a battle broadcast when the exported table has beats.</summary>
    /// <remarks>
    /// <para>Purpose: The matches with battles export the beat number of each broadcast, and the earlier exports do not, so the beat is part of the compared line only when the table has it.</para>
    /// <para>When to use: By the propaganda comparison, for the port's battle broadcasts.</para>
    /// <para>Expected outcome: <c>#</c> and the beat, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The exported tables.</param>
    /// <param name="beat">The port's beat number.</param>
    private static string BeatOf(AiTables wanted, int beat) =>
        wanted.Of("commander_propaganda").Any(row => row.TryGetProperty("beat_number", out _)) ? "#" + beat : string.Empty;

    /// <summary>Puts the keys of a stored JSON row in one order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes a destroyed battle parent's row with its display name first, and the port writes every lost unit's row with its type first. The content is the same, and nothing reads the order, so the loss notes of a battle are compared as JSON values.</para>
    /// <para>When to use: For the rows of a battle's loss notes only. Every other note is compared as text.</para>
    /// <para>Expected outcome: The text with its object keys sorted, or the text itself when it is not an object.</para>
    /// <para>Exceptions: None. Text that is not JSON is returned as it is, so that a changed row still differs.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static string KeyOrder(string text)
    {
        try
        {
            return text.StartsWith('{') ? Canonical(JsonNode.Parse(text)) : text;
        }
        catch (JsonException)
        {
            return text;
        }
    }

    /// <summary>Writes a JSON value with the keys of every object in ordinal order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the keys of one object in the order its code happened to build them, and the port in its own fixed order, so the comparison looks at the values and not at that order.</para>
    /// <para>When to use: For the commander config values.</para>
    /// <para>Expected outcome: The compact text with sorted keys, and the text of a bare number or string unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The parsed value.</param>
    private static string Canonical(JsonNode? node) => node switch
    {
        JsonObject record => "{" + string.Join(",", record.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"\"{pair.Key}\":{Canonical(pair.Value)}")) + "}",
        JsonArray list => "[" + string.Join(",", list.Select(Canonical)) + "]",
        null => "null",
        _ => node.ToJsonString(),
    };

    /// <summary>Lists the differences between a state and exported tables.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the named tables, and describes each difference with the label, the table and the first rows that only one side has.</para>
    /// <para>When to use: After building a state from tables, or after playing a turn.</para>
    /// <para>Expected outcome: One text for each table that differs.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="label">The match, turn and step, for the text of each difference.</param>
    /// <param name="map">The map, to find the hex of a cell.</param>
    /// <param name="state">The state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="wanted">The exported tables.</param>
    /// <param name="tables">The names of the tables to compare.</param>
    public static List<string> Differences(string label, GameMap map, MatchState state, string[] names, AiTables wanted, IEnumerable<string> tables)
    {
        List<string> differences = [];
        foreach (string table in tables)
        {
            (string[] got, string[] expected, bool ordered) = Rows(label, table, map, state, names, wanted);
            string[] left = ordered ? got : [.. got.Order(StringComparer.Ordinal)];
            string[] right = ordered ? expected : [.. expected.Order(StringComparer.Ordinal)];
            if (!left.SequenceEqual(right, StringComparer.Ordinal))
            {
                differences.Add($"{label}: {table}: the port has {got.Length} rows and the reference {expected.Length}; only the port [{string.Join("; ", got.Except(expected, StringComparer.Ordinal).Take(2).Select(Cut))}], only the reference [{string.Join("; ", expected.Except(got, StringComparer.Ordinal).Take(2).Select(Cut))}]{(left.Length == right.Length && !got.Except(expected, StringComparer.Ordinal).Any() ? " (order differs)" : string.Empty)}");
            }
        }

        return differences;
    }

    /// <summary>Gives the exported names to the seats in a stored loss note.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names its seats opponent, opponent2 and so on, and the port names them seat1 and so on. The loss notes hold those names as text.</para>
    /// <para>When to use: When the notes of the port are compared with the exported ones.</para>
    /// <para>Expected outcome: The note with each quoted seat name replaced by the exported one, or a dash for no note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state whose seats name the owners.</param>
    /// <param name="names">The exported names in the order of the seats.</param>
    /// <param name="json">The stored note, or null.</param>
    private static string Renamed(MatchState state, string[] names, string? json)
    {
        if (json is null)
        {
            return "-";
        }

        string text = json;
        for (int index = 0; index < names.Length; index++)
        {
            text = text.Replace($"\"{StoredText.Of(Owner.Of(state.Seats[index].Id))}\"", $"\"{names[index]}\"", StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>Writes a standing order as one text row.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the standing orders of the port and of the export one text form, so the two tables can be compared row by row.</para>
    /// <para>When to use: By <see cref="Rows"/> for the standing orders table, once for each side.</para>
    /// <para>Expected outcome: The unit, the owner's name, the type, the status, the origin, the created turn, the target, the target unit, the maximum distance, the avoid and engage flags and the waypoints, joined by bars, with a dash for what is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The standing order.</param>
    /// <param name="name">Gives the name of an owner.</param>
    /// <param name="withRoute">Whether the cached route is compared as well.</param>
    private static string OrderRow(StandingOrder order, Func<Owner, string> name, bool withRoute) =>
        $"{order.Unit}|{name(order.Owner)}|{StoredText.Of(order.Type)}|{StoredText.Of(order.Status)}|{order.Origin}|{order.CreatedTurn}|{order.Target?.ToString() ?? "-"}|{order.TargetUnit?.ToString() ?? "-"}|{order.MaxDistance?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{order.AvoidsEnemies}|{order.EngagesEnRoute}|{string.Join(",", order.Waypoints)}{(withRoute ? $"|{order.WaypointIndex}|{string.Join(",", order.TurnEnds)}|{string.Join("/", order.RouteSegments.Select(segment => string.Join(",", segment)))}|{order.TurnsRemaining}|{order.NextMove?.ToString() ?? "-"}" : string.Empty)}";

    /// <summary>The standing orders whose cached route is left out of the comparison, as a label and a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Names each exact case in which the route that an order caches differs from the reference's, so that no other row loses a column. The first three are naval marches of the strategic turn export whose cached route is cut into turns of one hex in the reference and of two in the port, with the moves and positions equal. All four have the cause that <c>combat-rules-v4.md</c> gives under A Reference Bug the Port Does Not Copy: the reference plans the route with a range of 1 where weather slows the unit, because its pathfinding session has no weather tags. The last two are the two armored marches of <c>islands</c> turn 4.</para>
    /// <para>When to use: By <see cref="OrderRow"/>.</para>
    /// <para>Expected outcome: Five entries, each a label, a bar and a unit ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> KnownRouteCaches = ["world turn 3|a2-n1", "world turn 4|a2-n1", "world turn 10|a1-n1", "islands turn 4 opponent2|a2-t5", "islands turn 4 opponent2|a2-t6"];

    /// <summary>Shortens a row to 900 characters for a failure message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps long rows readable when a difference is reported.</para>
    /// <para>When to use: Only when a difference is reported. The comparison itself uses whole rows.</para>
    /// <para>Expected outcome: The row itself when it has at most 900 characters, otherwise its first 900.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static string Cut(string row) => row.Length <= 900 ? row : row[..900];

    /// <summary>Writes the rows of one table from both sides.</summary>
    /// <remarks>
    /// <para>Purpose: One place that defines the text of each table's rows.</para>
    /// <para>When to use: By <see cref="Differences"/>.</para>
    /// <para>Expected outcome: The rows of the state, the rows of the export, and whether their order counts.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for an unknown table.</para>
    /// </remarks>
    /// <param name="label">The label of the comparison, to find a case with a known route difference.</param>
    /// <param name="table">The table name.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="wanted">The exported tables.</param>
    private static (string[] Got, string[] Expected, bool Ordered) Rows(string label, string table, GameMap map, MatchState state, string[] names, AiTables wanted)
    {
        string Name(Owner owner) => MatchSnapshots.NameOf(state, names, owner);
        string Flag(bool value) => value ? "1" : "0";
        string Cell(HexCell? cell) => cell?.ToString() ?? "-";
        string Number(JsonElement row, string column) => AiStates.Number(row, column).ToString(CultureInfo.InvariantCulture);
        string Optional(JsonElement row, string column) => row.GetProperty(column).ValueKind switch
        {
            JsonValueKind.Null => "-",
            JsonValueKind.Number => AiStates.Number(row, column).ToString(CultureInfo.InvariantCulture),
            _ => AiStates.Text(row, column),
        };
        HashSet<HexCell> damaged = [.. wanted.Of("rubble").Where(row => AiStates.Number(row, "is_rubble") == 1).Select(row => AiStates.Cell(row, "parent_h3_index"))];
        return table switch
        {
            "units" => (
                [.. state.Units.Select(unit => $"{unit.Id}|{Name(unit.Owner)}|{StoredText.Of(unit.Type)}|{unit.DisplayOrder}|{unit.Cell}|{Cell(unit.Origin.StrategicCell)}|{Cell(unit.Origin.TacticalCell)}|{StoredText.Of(unit.Origin.Terrain)}|{Flag(unit.Origin.IsUrban)}|{unit.Origin.CountryName ?? "-"}|{unit.Origin.CountryCode ?? "-"}|{unit.Origin.AreaId ?? "-"}|{unit.Origin.AreaName ?? "-"}|{unit.FormedTurn}|{Flag(unit.IsMercenary)}")],
                [.. wanted.Of("units").Select(row => $"{AiStates.Text(row, "id")}|{AiStates.Text(row, "player")}|{AiStates.Text(row, "unit_type")}|{Number(row, "display_order")}|{AiStates.Text(row, "h3_index")}|{Optional(row, "birth_h3_index")}|{Optional(row, "birth_res_t_h3_index")}|{Optional(row, "birth_terrain_kind")}|{Number(row, "birth_is_urban")}|{Optional(row, "birth_country_name")}|{Optional(row, "birth_country_code")}|{Optional(row, "birth_area_id")}|{Optional(row, "birth_area_name")}|{Number(row, "formed_turn")}|{Number(row, "is_mercenary")}")],
                true),
            "cargo" => (
                [.. state.Units.Where(unit => unit.Carrier is not null).Select(unit => $"{unit.Id}|{unit.Carrier}")],
                [.. wanted.Of("unit_transport_assignments").Select(row => $"{AiStates.Text(row, "land_unit_id")}|{AiStates.Text(row, "naval_unit_id")}")],
                false),
            "standing_orders" => (
                [.. state.StandingOrders.Values.Select(order => OrderRow(order, Name, !KnownRouteCaches.Contains($"{label}|{order.Unit}")))],
                [.. AiStates.StandingOrdersOf(map, state, names, wanted.Of("standing_orders")).Values.Select(order => OrderRow(order, Name, !KnownRouteCaches.Contains($"{label}|{order.Unit}")))],
                false),
            "control" => (
                [.. state.Control.Select(pair => $"{pair.Key}|{Name(pair.Value)}")],
                [.. wanted.Of("res_s_control").Select(row => $"{AiStates.Text(row, "h3_index")}|{AiStates.Text(row, "controller_player_id")}")],
                false),
            "rubble" => (
                [.. state.Rubble.Select(pair => $"{pair.Key}|{Flag(pair.Value.IsUrban)}|{Flag(pair.Value.IsAirport)}|{Flag(pair.Value.IsSeaport)}")],
                [.. wanted.Of("rubble").Where(row => AiStates.Number(row, "is_rubble") == 1).Select(row => $"{AiStates.Text(row, "h3_index")}|{Number(row, "is_urban")}|{Number(row, "is_airport")}|{Number(row, "is_seaport")}")],
                false),
            "fortified" => (
                [.. state.FortifiedCells.Values.SelectMany(cells => cells).Select(cell => cell.ToString())],
                [.. wanted.Of("rubble").Where(row => AiStates.Number(row, "is_fortified") == 1).Select(row => AiStates.Text(row, "h3_index"))],
                false),
            "infrastructure" => (
                [.. state.Infrastructure.Where(pair => state.Rubble.Keys.Any(cell => map.Profile.Resolutions.StrategicParentOf(cell) == pair.Key)).Select(pair => $"{pair.Key}|{pair.Value.UrbanCells}|{pair.Value.Airports}|{pair.Value.Seaports}")],
                [.. wanted.Of("infrastructure").Where(row => damaged.Contains(AiStates.Cell(row, "h3_index"))).Select(row => $"{AiStates.Text(row, "h3_index")}|{Number(row, "urban_hex_count")}|{Number(row, "airport_count")}|{Number(row, "seaport_count")}")],
                false),
            "queues" => (
                [.. state.Production.SelectMany(pair => pair.Value.Queue.Select((entry, place) => $"{pair.Key}|{place}|{BuildRules.ItemName(entry.Item)}|{entry.Count}"))],
                [.. wanted.Of("res_s_build_queue").Select(row => $"{AiStates.Text(row, "h3_index")}|{Number(row, "queue_index")}|{AiStates.Text(row, "unit_type")}|{Number(row, "remaining_count")}")],
                false),
            "progress" => (
                [.. state.Production.Where(pair => pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null).Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{Flag(pair.Value.KeepBuilding is not null)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}")],
                [.. wanted.Of("res_s_build_progress").Where(row => AiStates.Number(row, "stored_points") > 0 || AiStates.Number(row, "keep_building") == 1).Select(row => $"{AiStates.Text(row, "h3_index")}|{Number(row, "stored_points")}|{Number(row, "keep_building")}|{(AiStates.Number(row, "keep_building") == 1 ? AiStates.Text(row, "keep_building_unit_type") : "-")}")],
                false),
            "credits" => (
                [.. state.Seats.Select((seat, index) => $"{names[index]}|{seat.Credits}")],
                [.. names.Select(name => $"{name}|{wanted.Of("res_s_treasury").Where(row => AiStates.Text(row, "player_id") == name).Select(row => AiStates.Number(row, "credits")).FirstOrDefault()}")],
                false),
            "hire_orders" => (
                [.. state.Seats.SelectMany((seat, index) => seat.HireOrders.Select(order => $"{names[index]}|{StoredText.Of(order.Kind)}|{order.Cell}|{StoredText.Of(order.Type)}|{order.Count}|{order.NeutralUnit?.ToString() ?? "-"}|{order.ReservedCredits}"))],
                [.. wanted.Of("res_s_hire_orders").Select(row => $"{AiStates.Text(row, "player_id")}|{AiStates.Text(row, "kind")}|{AiStates.Text(row, "h3_index")}|{AiStates.Text(row, "unit_type")}|{Number(row, "unit_count")}|{Optional(row, "neutral_unit_id")}|{Number(row, "reserved_credits")}")],
                false),
            "out" => (
                [.. state.Seats.Select((seat, index) => (seat, index)).Where(pair => pair.seat.Knockout is not null).Select(pair => $"{names[pair.index]}|{pair.seat.Knockout?.Turn}|{(pair.seat.Knockout?.By is { } by ? names[state.Seats.ToList().FindIndex(candidate => candidate.Id == by)] : "-")}|{pair.seat.Place?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{string.Join(",", pair.seat.Knockout?.Reasons.Select(StoredText.Of) ?? [])}")],
                [.. wanted.Of("seats").Where(row => row.GetProperty("out_turn").ValueKind == JsonValueKind.Number).Select(row => $"{AiStates.Text(row, "seat_id")}|{Number(row, "out_turn")}|{Optional(row, "out_by")}|{(row.GetProperty("place").ValueKind == JsonValueKind.Number ? Number(row, "place") : "-")}|{string.Join(",", JsonDocument.Parse(AiStates.Text(row, "out_reasons")).RootElement.EnumerateArray().Select(reason => reason.GetString()))}")],
                false),
            "turn" => ([$"{state.TurnNumber}|{StoredText.Of(state.Phase)}"], [$"{Number(wanted.Of("turn_state")[0], "turn_number")}|{AiStates.Text(wanted.Of("turn_state")[0], "phase")}"], true),
            "seat_facts" => (
                [.. state.Seats.Select((seat, index) => $"{names[index]}|{seat.Nickname ?? "-"}|{(seat.Doctrine is { } doctrine ? StoredText.Of(doctrine.Choice) : "-")}|{(seat.Doctrine is { } chosen ? StoredText.Of(chosen.Doctrine) : "-")}")],
                [.. wanted.Of("seats").Select(row => $"{AiStates.Text(row, "seat_id")}|{Optional(row, "nickname")}|{Optional(row, "doctrine_choice")}|{Optional(row, "doctrine")}")],
                false),
            "hex_intel" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Intel.Hexes.Select(pair => $"{names[index]}|{pair.Key}|{(pair.Value.IsVisible ? "visible" : "stale")}|{pair.Value.LastSeenTurn}"))],
                [.. wanted.Of("player_hex_intel").Select(row => $"{AiStates.Text(row, "player_id")}|{AiStates.Text(row, "h3_index")}|{AiStates.Text(row, "seen_state")}|{Number(row, "last_seen_turn")}")],
                false),
            "unit_intel" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Intel.Units.Values.Select(intel => $"{names[index]}|{intel.Unit}|{intel.Cell}|{(intel.IsCurrent ? "current" : "stale")}|{intel.LastSeenTurn}|{intel.StaleUntilTurn}|{Name(intel.Owner)}"))],
                [.. wanted.Of("player_unit_intel").Select(row => $"{AiStates.Text(row, "player_id")}|{AiStates.Text(row, "enemy_unit_id")}|{AiStates.Text(row, "last_known_h3_index")}|{AiStates.Text(row, "intel_state")}|{Number(row, "last_seen_turn")}|{Number(row, "stale_until_turn")}|{AiStates.Text(row, "enemy_player")}")],
                false),
            "ai_memory" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Memory.Entries.Select(entry => $"{names[index]}|{entry.Key}|{entry.Content}|{MemoryText.Of(entry.Tier)}|{entry.CreatedTurn}|{entry.ExpiresTurn?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{entry.RecurringInterval?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{entry.NextTriggerTurn?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{entry.LastTriggeredTurn?.ToString(CultureInfo.InvariantCulture) ?? "-"}|{StoredJson.Write(entry.Tags)}"))],
                [.. wanted.Of("ai_memory").Select(row => $"{AiStates.Text(row, "player_id")}|{AiStates.Text(row, "key")}|{AiStates.Text(row, "content")}|{AiStates.Text(row, "tier")}|{Number(row, "created_turn")}|{Optional(row, "expires_turn")}|{Optional(row, "recurring_interval")}|{Optional(row, "next_trigger_turn")}|{Optional(row, "last_triggered_turn")}|{AiStates.Text(row, "tags")}")],
                false),
            "ai_callbacks" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Memory.Callbacks.Select(callback => $"{names[index]}|{callback.EventType}|{callback.Parameters}|{callback.SubscribedTurn}"))],
                [.. wanted.Of("ai_callback_subscriptions").Select(row => $"{AiStates.Text(row, "player_id")}|{AiStates.Text(row, "event_type")}|{AiStates.Text(row, "params")}|{Number(row, "subscribed_turn")}")],
                false),
            "ai_combat" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Memory.CombatSinceConsultation.Select(unit => $"{names[index]}|{unit}"))],
                [.. wanted.Of("ai_combat_since_consultation").Select(row => $"{AiStates.Text(row, "player_id")}|{AiStates.Text(row, "unit_id")}")],
                false),
            "ai_losses" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Memory.LossEvents.Select(loss => $"{names[index]}|{loss.TurnNumber}|{loss.Victim}|{Name(loss.VictimOwner)}|{MemoryText.Of(loss.Cause)}|{StoredJson.Write(loss.Killers.Select(unit => unit.ToString()).ToArray())}"))],
                [.. wanted.Of("ai_loss_events_since_consultation").Select(row => $"{AiStates.Text(row, "player_id")}|{Number(row, "turn_number")}|{AiStates.Text(row, "victim_unit_id")}|{AiStates.Text(row, "victim_player")}|{AiStates.Text(row, "cause")}|{AiStates.Text(row, "killer_ids_json")}")],
                false),
            "turn_notes" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Memory.TurnNotes.Select(note => $"{names[index]}|{note.TurnNumber}|{note.StrategyText ?? "-"}|{note.MessageText ?? "-"}|{Renamed(state, names, note.OwnLossJson)}|{Renamed(state, names, note.EnemyLossJson)}")
                    .Concat(seat.Memory.BattleLosses.Select(loss => $"loss|{names[index]}|{loss.Battle.Value}|{loss.TurnNumber}|{KeyOrder(Renamed(state, names, loss.OwnLossJson))}|{KeyOrder(Renamed(state, names, loss.OtherLossJson))}"))
                    .Concat(seat.Memory.BattleBeats.Where(entry => entry.Strategy is not null).Select(entry => $"beat|{names[index]}|{entry.Battle.Value}|{entry.Beat}|{entry.Strategy}").Distinct(StringComparer.Ordinal)))],
                [.. wanted.Of("turn_notes_history").Where(row => AiStates.Text(row, "scope") == "strategic" && string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id"))).Select(row => $"{AiStates.Text(row, "seat_id")}|{Number(row, "turn_number")}|{Optional(row, "strategy_text")}|{Optional(row, "message_text")}|{Optional(row, "own_loss_json")}|{Optional(row, "enemy_loss_json")}")
                    .Concat(wanted.Of("turn_notes_history").Where(row => AiStates.Text(row, "scope") == "strategic" && !string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id"))).Select(row => $"loss|{AiStates.Text(row, "seat_id")}|{AiStates.Text(row, "battle_id")}|{Number(row, "turn_number")}|{KeyOrder(Optional(row, "own_loss_json"))}|{KeyOrder(Optional(row, "enemy_loss_json"))}"))
                    // The beat's own note (the strategy with the beat's losses) lives only in memory while a battle is open and only its strategy is kept after it, so the strategy is what is compared.
                    .Concat(wanted.Of("turn_notes_history").Where(row => AiStates.Text(row, "scope") == "tactical" && !string.IsNullOrEmpty(AiStates.OptionalText(row, "strategy_text"))).Select(row => $"beat|{AiStates.Text(row, "seat_id")}|{AiStates.Text(row, "battle_id")}|{Number(row, "turn_number")}|{AiStates.Text(row, "strategy_text")}").Distinct(StringComparer.Ordinal))],
                false),
            "contacts" => (
                [.. state.Seats.Select((seat, index) => (seat, index)).Where(pair => !pair.seat.Memory.NewContacts.IsDefaultOrEmpty).Select(pair => $"{names[pair.index]}|{StoredJson.Write(pair.seat.Memory.NewContacts.Select(unit => unit.ToString()).ToArray())}")],
                [.. wanted.Of("game_config").Where(row => AiStates.Text(row, "key").StartsWith("fog_new_contacts_", StringComparison.Ordinal) && AiStates.Text(row, "value") != "[]").Select(row => $"{AiStates.Text(row, "key")["fog_new_contacts_".Length..]}|{AiStates.Text(row, "value")}")],
                false),
            "propaganda" => (
                [.. state.Seats.SelectMany((seat, index) => seat.Memory.Broadcasts.Select(broadcast => $"{names[index]}|{broadcast.TurnNumber}||{broadcast.Body}")
                    .Concat(seat.Memory.BattleBeats.Where(beat => beat.Propaganda.Length > 0).Select(beat => $"{names[index]}|{beat.StrategicTurn}|{beat.Battle}{BeatOf(wanted, beat.Beat)}|{beat.Propaganda}"))).Order(StringComparer.Ordinal)],
                [.. wanted.Of("commander_propaganda").Select(row => $"{AiStates.Text(row, "seat_id")}|{Number(row, "turn_number")}|{AiStates.OptionalText(row, "battle_id") ?? string.Empty}{(row.TryGetProperty("beat_number", out JsonElement number) && number.GetInt32() > 0 ? "#" + number.GetInt32() : string.Empty)}|{AiStates.Text(row, "body")}").Order(StringComparer.Ordinal)],
                false),
            // The reference keeps the attack mix in the memory of its process, so its tables never hold the key attack_mixes that the port writes. ConsultEventsTests compares the mix itself.
            "commander_config" => (
                [.. new Core.Storage.Tables.CommanderConfig().Write(map, state).Concat(new Core.Storage.Tables.UnitSequenceConfig().Write(map, state)).Concat(new Core.Storage.Tables.QueuePauseConfig().Write(map, state)).Concat(new Core.Storage.Tables.SightCueConfig().Write(map, state)).Where(pair => pair.Key is not ("sight_cues" or "attack_mixes") && !(pair.Key is "queue_paused_hexes" or "sight_cue_seen_units" && pair.Value == "{}")).OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={Canonical(JsonNode.Parse(pair.Value))}")],
                [.. AiMemoryStates.Config(wanted, names, state).Select(pair => $"{pair.Key}={Canonical(JsonNode.Parse(pair.Value))}")],
                true),
            _ when AiDiplomacyStates.Tables.Contains(table) => AiDiplomacyStates.Rows(table, map, state, names, wanted),
            _ => throw new ArgumentException("Unknown table " + table, nameof(table)),
        };
    }
}
