using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds a match state from the tables that the reference exported for its commander matches.</summary>
/// <remarks>
/// <para>Purpose: Lets the tests play and compare the exported turns before any commander code exists, from the rows exactly as the reference stored them.</para>
/// <para>When to use: By the tests of the exported commander turns, for the tables before or after any step.</para>
/// <para>Expected outcome: A planning state with the rows' units, cargo, control, rubble, fortifications, infrastructure, queues, progress, credits, hire orders, intel, paused queues, standing orders, knockouts and turn.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
/// </remarks>
internal static class AiStates
{
    /// <summary>Names the seats of an exported match.</summary>
    /// <remarks>
    /// <para>Purpose: The export calls the seats human, opponent, opponent2 and so on, and only a match with a human seat starts with human.</para>
    /// <para>When to use: To read a player column.</para>
    /// <para>Expected outcome: One name for each seat in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    public static string[] NamesOf(ExportedAiMatch match) => [.. match.Steps[0].Before.Of("seats").OrderBy(row => Number(row, "seat_order")).Select(row => Text(row, "seat_id"))];

    /// <summary>Creates the match of an export, without the rows of any step.</summary>
    /// <remarks>
    /// <para>Purpose: The same seats, homes, size, fog, seed and bonuses as the export.</para>
    /// <para>When to use: Once for each match, before <see cref="Build"/>.</para>
    /// <para>Expected outcome: The map and the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    public static (GameMap Map, MatchState Start) Start(ExportedAiMatch match)
    {
        JsonElement setup = match.Setup;
        GameSize size = Enum.Parse<GameSize>(setup.GetProperty("size").GetString() ?? string.Empty, true);
        (GameMap map, MatchState start) = CombatStates.Start(setup, setup.GetProperty("seed").GetUInt32(), size, setup.GetProperty("fog").GetBoolean());
        if (setup.TryGetProperty("turnLimit", out JsonElement limit) && limit.ValueKind == JsonValueKind.Number)
        {
            start = start with { Settings = start.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, limit.GetInt32()) } };
        }

        return (map, start);
    }

    /// <summary>Builds the state that a set of exported tables describes.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces everything of the opening state that the tables hold, and keeps the rest.</para>
    /// <para>When to use: For the tables before or after a step.</para>
    /// <para>Expected outcome: The state at the start of the table's turn.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state from <see cref="Start"/>.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="tables">The exported tables.</param>
    public static MatchState Build(GameMap map, MatchState start, string[] names, AiTables tables)
    {
        Dictionary<UnitId, UnitId> carriers = tables.Of("unit_transport_assignments").ToDictionary(row => Unit(row, "land_unit_id"), row => Unit(row, "naval_unit_id"));
        ImmutableArray<MatchUnit> units = [.. tables.Of("units").Select(row => UnitOf(map, start, names, row, carriers))];
        IReadOnlyDictionary<string, string> config = tables.Of("game_config").ToDictionary(row => Text(row, "key"), row => Text(row, "value"), StringComparer.Ordinal);
        MatchState state = start with
        {
            TurnNumber = tables.Of("turn_state")[0].GetProperty("turn_number").GetInt32(),
            Units = units,
            Seats = [.. start.Seats.Select((seat, index) => SeatOf(start, names, tables, config, seat, index))],
            Control = tables.Of("res_s_control").ToImmutableSortedDictionary(row => Cell(row, "h3_index"), row => CombatStates.OwnerOf(start, names, Text(row, "controller_player_id"))),
        };
        state = WithFeatures(map, state, tables);
        state = WithProduction(state, tables);
        state = state with { StandingOrders = StandingOrdersOf(map, state, names, tables.Of("standing_orders")) };
        return AiDiplomacyStates.With(map, AiMemoryStates.With(map, OwnerIntel(state, names, tables), names, tables), names, tables);
    }

    /// <summary>Reads a text column.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are JSON objects, and a missing or null text is an error in the export.</para>
    /// <para>When to use: For every text column.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the column is not text.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    public static string Text(JsonElement row, string column) =>
        row.GetProperty(column).GetString() ?? throw new InvalidDataException($"Column {column} has no text.");

    /// <summary>Reads a text column that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Several columns, such as a neutral unit of a hire, are null for most rows.</para>
    /// <para>When to use: For every column that may be null.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    public static string? OptionalText(JsonElement row, string column) =>
        row.TryGetProperty(column, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Reads a number column.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the integer columns.</para>
    /// <para>When to use: For every integer column.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the column is not a number.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    public static int Number(JsonElement row, string column) => row.GetProperty(column).GetInt32();

    /// <summary>Reads a cell column.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the H3 columns.</para>
    /// <para>When to use: For every column that holds an H3 cell.</para>
    /// <para>Expected outcome: The cell.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the text is not a cell.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    public static HexCell Cell(JsonElement row, string column) =>
        HexCell.TryParse(Text(row, column)) ?? throw new InvalidDataException($"Column {column} holds no cell: {Text(row, column)}.");

    /// <summary>Reads a unit column.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the unit ID columns.</para>
    /// <para>When to use: For every column that holds a unit ID.</para>
    /// <para>Expected outcome: The unit ID.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the text is not a unit ID.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    public static UnitId Unit(JsonElement row, string column) =>
        UnitId.TryParse(Text(row, column)) ?? throw new InvalidDataException($"Column {column} holds no unit: {Text(row, column)}.");

    /// <summary>Builds one unit from its row.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the unit its origin as a birth does, with country and area from the map.</para>
    /// <para>When to use: For every row of the units table.</para>
    /// <para>Expected outcome: The unit, aboard its carrier when the transport table says so.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state, for its seats.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="row">The row.</param>
    /// <param name="carriers">The carrier of each unit that is aboard.</param>
    private static MatchUnit UnitOf(GameMap map, MatchState start, string[] names, JsonElement row, Dictionary<UnitId, UnitId> carriers)
    {
        UnitId id = Unit(row, "id");
        HexCell? tactical = OptionalText(row, "birth_res_t_h3_index") is { } text ? HexCell.TryParse(text) : null;
        return new MatchUnit(id, CombatStates.OwnerOf(start, names, Text(row, "player")), Cell(row, "h3_index"), CombatStates.OriginOf(map, Cell(row, "birth_h3_index"), tactical), Number(row, "display_order"))
        {
            FormedTurn = Number(row, "formed_turn"),
            IsMercenary = Number(row, "is_mercenary") == 1,
            Carrier = carriers.TryGetValue(id, out UnitId carrier) ? carrier : null,
        };
    }

    /// <summary>Builds one seat with the rows that belong to it, apart from intel.</summary>
    /// <remarks>
    /// <para>Purpose: Credits, hire orders, unit counters, paused queues, knockout and doctrine are all stored for each seat.</para>
    /// <para>When to use: Once for each seat of the state.</para>
    /// <para>Expected outcome: The seat as the tables describe it.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="tables">The exported tables.</param>
    /// <param name="config">The game configuration.</param>
    /// <param name="seat">The seat of the opening state.</param>
    /// <param name="index">The seat's place.</param>
    private static MatchSeat SeatOf(MatchState start, string[] names, AiTables tables, IReadOnlyDictionary<string, string> config, MatchSeat seat, int index)
    {
        string name = names[index];
        JsonElement row = tables.Of("seats").First(candidate => Text(candidate, "seat_id") == name);
        ImmutableArray<HireOrder> hires = [.. tables.Of("res_s_hire_orders").Where(order => Text(order, "player_id") == name).Select(order => HireOf(order, Number(order, "id")))];
        SeatKnockout? knockout = row.GetProperty("out_turn").ValueKind == JsonValueKind.Number
            ? new SeatKnockout(
                Number(row, "out_turn"),
                OptionalText(row, "out_by") is { } by ? start.Seats[Array.IndexOf(names, by)].Id : null,
                [.. JsonDocument.Parse(Text(row, "out_reasons")).RootElement.EnumerateArray().Select(reason => StoredText.ParseOutReason(reason.GetString() ?? string.Empty))])
            : null;
        return seat with
        {
            Credits = tables.Of("res_s_treasury").Where(credit => Text(credit, "player_id") == name).Select(credit => Number(credit, "credits")).FirstOrDefault(),
            HireOrders = hires,
            NextHireNumber = hires.Select(order => order.Number).DefaultIfEmpty(0).Max() + 1,
            Knockout = knockout,
            Place = row.GetProperty("place").ValueKind == JsonValueKind.Number ? Number(row, "place") : null,
            Doctrine = OptionalText(row, "doctrine") is { } doctrine ? new SeatDoctrine(StoredText.ParseDoctrineChoice(Text(row, "doctrine_choice")), StoredText.ParseDoctrine(doctrine)) : null,
            Sequences = SequencesOf(seat, name, config),
            PausedQueues = PausedOf(config, name),
        };
    }

    /// <summary>Reads the unit counters of a seat from the game configuration.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps the last ID and last display order of each unit type as configuration keys.</para>
    /// <para>When to use: For every seat.</para>
    /// <para>Expected outcome: A counter for each type that has both keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="name">The seat's name in the export.</param>
    /// <param name="config">The game configuration.</param>
    private static ImmutableSortedDictionary<UnitType, UnitSequence> SequencesOf(MatchSeat seat, string name, IReadOnlyDictionary<string, string> config)
    {
        ImmutableSortedDictionary<UnitType, UnitSequence> sequences = seat.Sequences.Clear();
        foreach (UnitType type in Enum.GetValues<UnitType>())
        {
            string typeName = StoredText.Of(type);
            if (config.TryGetValue($"unit_id_sequence_{name}_{typeName}", out string? last) && config.TryGetValue($"unit_display_sequence_{name}_{typeName}", out string? display))
            {
                sequences = sequences.SetItem(type, new UnitSequence(int.Parse(last, CultureInfo.InvariantCulture), int.Parse(display, CultureInfo.InvariantCulture)));
            }
        }

        return sequences;
    }

    /// <summary>Reads the queues that a seat has paused.</summary>
    /// <remarks>
    /// <para>Purpose: The reference stores the paused hexes of all seats in one JSON object.</para>
    /// <para>When to use: For every seat.</para>
    /// <para>Expected outcome: The seat's paused hexes, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="config">The game configuration.</param>
    /// <param name="name">The seat's name in the export.</param>
    private static ImmutableSortedSet<HexCell> PausedOf(IReadOnlyDictionary<string, string> config, string name)
    {
        if (!config.TryGetValue("queue_paused_hexes", out string? json))
        {
            return [];
        }

        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty(name, out JsonElement cells)
            ? [.. cells.EnumerateArray().Select(cell => HexCell.TryParse(cell.GetString() ?? string.Empty) ?? throw new InvalidDataException("Bad paused hex."))]
            : [];
    }

    /// <summary>Builds one hire order.</summary>
    /// <remarks>
    /// <para>Purpose: Hire orders keep the numbers the reference's database gave them, so that a reply which cancels an order by its number meets the same answer.</para>
    /// <para>When to use: For every row of the hire table.</para>
    /// <para>Expected outcome: The order.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="number">The order's number.</param>
    private static HireOrder HireOf(JsonElement row, int number) => new(
        number,
        StoredText.ParseHireKind(Text(row, "kind")),
        Cell(row, "h3_index"),
        StoredText.ParseUnitType(Text(row, "unit_type")),
        Number(row, "unit_count"),
        Number(row, "reserved_credits"),
        OptionalText(row, "neutral_unit_id") is { } neutral ? UnitId.TryParse(neutral) : null);

    /// <summary>Applies the rubble, fortification and infrastructure rows.</summary>
    /// <remarks>
    /// <para>Purpose: One table holds both rubble and fortified cells, and the damaged hexes come from the infrastructure table.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The state with its tactical features replaced. The opening counts of every hex stay, and the hexes that hold rubble take their counts from the rows, because the port keeps no row for a hex that is merely fortified.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="tables">The exported tables.</param>
    private static MatchState WithFeatures(GameMap map, MatchState state, AiTables tables)
    {
        ImmutableArray<JsonElement> cells = tables.Of("rubble");
        HashSet<HexCell> damaged = [.. cells.Where(row => Number(row, "is_rubble") == 1).Select(row => Cell(row, "parent_h3_index"))];
        return state with
        {
            Rubble = cells.Where(row => Number(row, "is_rubble") == 1)
                .ToImmutableSortedDictionary(row => Cell(row, "h3_index"), row => new TacticalFeatures(Number(row, "is_urban") == 1, Number(row, "is_airport") == 1, Number(row, "is_seaport") == 1)),
            FortifiedCells = cells.Where(row => Number(row, "is_fortified") == 1).GroupBy(row => Cell(row, "parent_h3_index"))
                .ToImmutableSortedDictionary(group => group.Key, group => group.Select(row => Cell(row, "h3_index")).ToImmutableSortedSet()),
            Infrastructure = tables.Of("infrastructure").Where(row => damaged.Contains(Cell(row, "h3_index")))
                .Aggregate(state.Infrastructure, (known, row) => known.SetItem(Cell(row, "h3_index"), new HexInfrastructure(Number(row, "urban_hex_count"), Number(row, "airport_count"), Number(row, "seaport_count")))),
        };
    }

    /// <summary>Applies the build queues and the stored points.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the production of every hex from its queue rows and progress row.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The state with its production replaced.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an item that is not known.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="tables">The exported tables.</param>
    private static MatchState WithProduction(MatchState state, AiTables tables)
    {
        Dictionary<HexCell, List<QueueEntry>> queues = [];
        foreach (JsonElement row in tables.Of("res_s_build_queue").OrderBy(candidate => Number(candidate, "queue_index")))
        {
            HexCell cell = Cell(row, "h3_index");
            queues.TryAdd(cell, []);
            queues[cell].Add(new QueueEntry(StoredText.ParseQueueItem(Text(row, "unit_type")), Number(row, "remaining_count")));
        }

        MatchState result = state with { Production = ImmutableSortedDictionary<HexCell, HexProduction>.Empty };
        foreach (JsonElement row in tables.Of("res_s_build_progress"))
        {
            HexCell cell = Cell(row, "h3_index");
            QueueItem? keep = Number(row, "keep_building") == 1 ? StoredText.ParseQueueItem(Text(row, "keep_building_unit_type")) : null;
            result = result.WithProduction(cell, new HexProduction([.. queues.GetValueOrDefault(cell) ?? []], Number(row, "stored_points"), keep));
            queues.Remove(cell);
        }

        foreach ((HexCell cell, List<QueueEntry> entries) in queues)
        {
            result = result.WithProduction(cell, new HexProduction([.. entries], 0, null));
        }

        return result;
    }

    /// <summary>Applies the intel rows.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat the hexes and enemy units it knew when the tables were written.</para>
    /// <para>When to use: By <see cref="Build"/>, last, because unit intel names the owner of each unit.</para>
    /// <para>Expected outcome: The state with each seat's intel replaced.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="tables">The exported tables.</param>
    private static MatchState OwnerIntel(MatchState state, string[] names, AiTables tables) => state with
    {
        Seats =
        [
            .. state.Seats.Select((seat, index) => seat with
            {
                Intel = new SeatIntel(
                    tables.Of("player_hex_intel").Where(row => Text(row, "player_id") == names[index])
                        .ToImmutableSortedDictionary(row => Cell(row, "h3_index"), row => new HexIntel(Text(row, "seen_state") == "visible", Number(row, "last_seen_turn"))),
                    tables.Of("player_unit_intel").Where(row => Text(row, "player_id") == names[index])
                        .ToImmutableSortedDictionary(
                            row => Unit(row, "enemy_unit_id"),
                            row => new UnitIntel(Unit(row, "enemy_unit_id"), CombatStates.OwnerOf(state, names, Text(row, "enemy_player")), Cell(row, "last_known_h3_index"), Text(row, "intel_state") == "current", Number(row, "last_seen_turn"), Number(row, "stale_until_turn")))),
            }),
        ],
    };

    /// <summary>Builds the standing orders from their rows.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes positions as latitude and longitude, and its parameters and route as JSON.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: One order for each row, with each point turned into its strategic hex.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="rows">The rows.</param>
    internal static ImmutableSortedDictionary<UnitId, StandingOrder> StandingOrdersOf(GameMap map, MatchState state, string[] names, ImmutableArray<JsonElement> rows)
    {
        HexCell At(JsonElement point) => map.Profile.Resolutions.StrategicCellAt(new LatLng(point[0].GetDouble(), point[1].GetDouble()));
        return rows.Select(row =>
        {
            using JsonDocument parameters = JsonDocument.Parse(Text(row, "params"));
            JsonElement root = parameters.RootElement;
            using JsonDocument route = JsonDocument.Parse(OptionalText(row, "computed_route") ?? "{}");
            JsonElement path = route.RootElement;
            HexCell? target = root.TryGetProperty("defendHex", out JsonElement defend) ? At(defend) : root.TryGetProperty("destination", out JsonElement destination) ? At(destination) : null;
            return new StandingOrder
            {
                Unit = Unit(row, "unit_id"),
                Owner = CombatStates.OwnerOf(state, names, Text(row, "player_id")),
                Type = StoredText.ParseOrderType(Text(row, "order_type")),
                Status = StoredText.ParseOrderStatus(Text(row, "status")),
                Origin = At(JsonDocument.Parse(Text(row, "origin_hex")).RootElement),
                CreatedTurn = Number(row, "created_turn"),
                Target = target,
                TargetUnit = root.TryGetProperty("targetUnitId", out JsonElement unit) ? UnitId.TryParse(unit.GetString()) : null,
                MaxDistance = root.TryGetProperty("maxDistance", out JsonElement distance) ? distance.GetInt32() : null,
                AvoidsEnemies = root.TryGetProperty("avoidEnemies", out JsonElement avoid) && avoid.GetBoolean(),
                EngagesEnRoute = root.TryGetProperty("engageEnRoute", out JsonElement engage) && engage.GetBoolean(),
                Waypoints = root.TryGetProperty("waypoints", out JsonElement waypoints) ? [.. waypoints.EnumerateArray().Select(At)] : [],
                WaypointIndex = path.TryGetProperty("waypointIndex", out JsonElement index) ? index.GetInt32() : 0,
                TurnEnds = path.TryGetProperty("cachedRouteSegments", out JsonElement segments) ? [.. segments.EnumerateArray().Select(segment => At(segment.GetProperty("hexes").EnumerateArray().Last()))] : [],
                RouteSegments = path.TryGetProperty("cachedRouteSegments", out JsonElement cached) ? [.. cached.EnumerateArray().Select(segment => ImmutableArray.CreateRange(segment.GetProperty("hexes").EnumerateArray().Select(At)))] : [],
                TurnsRemaining = path.TryGetProperty("turnsRemaining", out JsonElement remaining) ? remaining.GetInt32() : 0,
                NextMove = path.TryGetProperty("nextMoveHex", out JsonElement next) && next.ValueKind == JsonValueKind.Array ? At(next) : null,
            };
        }).ToImmutableSortedDictionary(order => order.Unit, order => order);
    }
}
