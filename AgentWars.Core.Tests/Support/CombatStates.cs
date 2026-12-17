using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds the states of the exported combat turns.</summary>
/// <remarks>
/// <para>Purpose: Creates a match with <see cref="MatchSetup"/> from the case's homes and kinds, as the turn parity tests do, with the case's bonuses, and then replaces its units, cargo, control, rubble, damage, fortifications, queues, points and credits with the rows of a state.</para>
/// <para>When to use: By the tests of the exported combat turns.</para>
/// <para>Expected outcome: The state before or after a turn, with each unit's origin built as a birth does.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
/// </remarks>
internal static class CombatStates
{
    /// <summary>Names the seats of an exported match.</summary>
    /// <remarks>
    /// <para>Purpose: The export calls the seats human, opponent, opponent2 and so on.</para>
    /// <para>When to use: To read an owner column.</para>
    /// <para>Expected outcome: One name for each seat in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of seats.</param>
    public static string[] NamesOf(int count) => [.. Enumerable.Range(0, count).Select(index => index == 0 ? "human" : index == 1 ? "opponent" : $"opponent{index}")];

    /// <summary>Creates the match of a case, without the rows of any state.</summary>
    /// <remarks>
    /// <para>Purpose: The same seats, homes, size, fog and seed as the export, with its bonus levels and start month.</para>
    /// <para>When to use: First, by every test of an exported turn.</para>
    /// <para>Expected outcome: The map and the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The case's <c>match</c> argument.</param>
    /// <param name="seed">The game seed.</param>
    public static (GameMap Map, MatchState Start) Start(JsonElement match, uint seed) => Start(match, seed, GameSize.Small, false);

    /// <summary>Creates the match of a case, with its own size and fog.</summary>
    /// <remarks>
    /// <para>Purpose: The exported commander matches differ in size and fog, which the combat cases never did.</para>
    /// <para>When to use: By the tests that build a state from a commander match.</para>
    /// <para>Expected outcome: The map and the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The case's <c>match</c> argument.</param>
    /// <param name="seed">The game seed.</param>
    /// <param name="size">The size of the match.</param>
    /// <param name="fog">Whether fog of war is on.</param>
    public static (GameMap Map, MatchState Start) Start(JsonElement match, uint seed, GameSize size, bool fog)
    {
        string key = string.Create(CultureInfo.InvariantCulture, $"{seed}|{size}|{fog}|{match.GetRawText()}");
        return Starts.GetOrAdd(key, _ => new Lazy<(GameMap, MatchState)>(() => Create(match.Clone(), seed, size, fog))).Value;
    }

    /// <summary>The openings made so far, by seed, size, fog and match argument.</summary>
    /// <remarks>
    /// <para>Purpose: Many cases share a match and seed, and making its opening again gives the same immutable state, so each is made once.</para>
    /// <para>When to use: By <see cref="Start(JsonElement, uint, GameSize, bool)"/> only.</para>
    /// <para>Expected outcome: One opening for each distinct key, made once even when tests ask at the same time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ConcurrentDictionary<string, Lazy<(GameMap, MatchState)>> Starts = new(StringComparer.Ordinal);

    /// <summary>Makes the opening of a case.</summary>
    /// <remarks>
    /// <para>Purpose: The work behind <see cref="Start(JsonElement, uint, GameSize, bool)"/>.</para>
    /// <para>When to use: Once for each key.</para>
    /// <para>Expected outcome: The map and the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The case's <c>match</c> argument.</param>
    /// <param name="seed">The game seed.</param>
    /// <param name="size">The size of the match.</param>
    /// <param name="fog">Whether fog of war is on.</param>
    private static (GameMap Map, MatchState Start) Create(JsonElement match, uint seed, GameSize size, bool fog)
    {
        GameMap map = RecordedStates.MapOf(match.GetProperty("mapId").GetString() ?? string.Empty);
        string[] homes = [.. match.GetProperty("homes").EnumerateArray().Select(home => home.GetString() ?? string.Empty)];
        SeatKind[] kinds = [.. match.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetString() == "human" ? SeatKind.Human : SeatKind.Ai)];
        BonusLevel[] levels = [.. match.GetProperty("levels").EnumerateArray().Select(level => Enum.Parse<BonusLevel>(level.GetString() ?? string.Empty, true))];
        var bonuses = new MatchBonuses(levels[0], levels[1], levels[2], levels[3], match.GetProperty("startMonth").GetInt32());
        var settings = new MatchSettings(size, new VictorySettings(VictoryRule.LastSideStanding, null), fog) { Bonuses = bonuses };
        SeatRequest[] requests = [.. kinds.Select((kind, index) => new SeatRequest(kind, map.Homes.First(home => home.Id == homes[index] || home.DisplayName == homes[index]).Id, kind == SeatKind.Ai ? DoctrineChoice.Random : DoctrineChoice.Balanced))];
        return (map, MatchSetup.Create(map, new NewMatchRequest(settings, [.. requests], seed), new SeededRandomSources()));
    }

    /// <summary>Puts the rows of a state onto the opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of the <c>units</c> rows, which is creation order, and builds each unit's origin from its two birth cells.</para>
    /// <para>When to use: After <see cref="Start"/>, with the <c>before</c> or <c>after</c> state of the case.</para>
    /// <para>Expected outcome: The state of the case.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad unit or item.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="rows">The state's rows.</param>
    public static MatchState With(GameMap map, MatchState start, JsonElement rows) =>
        With(map, start, rows, NamesOf(start.Seats.Length), rows.GetProperty("control"), rows.GetProperty("turn").GetInt32());

    /// <summary>Puts the rows of a recorded turn onto the opening state.</summary>
    /// <remarks>
    /// <para>Purpose: A recorded turn keeps its control and turn number elsewhere and has no credits and no damaged hexes, so the caller passes them and the infrastructure is recounted from the rubble.</para>
    /// <para>When to use: By the tests of the recorded turns.</para>
    /// <para>Expected outcome: The state of the turn before its combat.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad unit or item.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="rows">The state's rows.</param>
    /// <param name="names">The seat names in seat order.</param>
    /// <param name="control">The control rows, <c>[cell, owner]</c>.</param>
    /// <param name="turn">The turn number.</param>
    public static MatchState With(GameMap map, MatchState start, JsonElement rows, string[] names, JsonElement control, int turn)
    {
        Dictionary<UnitId, UnitId> carriers = rows.GetProperty("cargo").EnumerateArray()
            .ToDictionary(row => Id(row[0]), row => Id(row[1]));
        ImmutableArray<MatchUnit> units =
        [
            .. rows.GetProperty("units").EnumerateArray().Select(row =>
            {
                UnitId id = Id(row[0]);
                HexCell birth = HexCell.Parse(row[6].GetString() ?? string.Empty);
                HexCell? tactical = row[7].ValueKind == JsonValueKind.Null ? null : HexCell.Parse(row[7].GetString() ?? string.Empty);
                return new MatchUnit(id, OwnerOf(start, names, row[1].GetString()), HexCell.Parse(row[2].GetString() ?? string.Empty), OriginOf(map, birth, tactical), row[3].GetInt32())
                {
                    FormedTurn = row[4].GetInt32(),
                    IsMercenary = row[5].GetInt32() == 1,
                    Carrier = carriers.TryGetValue(id, out UnitId carrier) ? carrier : null,
                };
            }),
        ];
        MatchState state = start with
        {
            TurnNumber = turn,
            Units = units,
            Seats =
            [
                .. start.Seats.Select((seat, index) => seat with
                {
                    Credits = rows.TryGetProperty("credits", out JsonElement credits) ? credits.EnumerateArray().Where(row => row[0].GetString() == names[index]).Select(row => row[1].GetInt32()).FirstOrDefault() : 0,
                    Sequences = units.Where(unit => unit.Id.Side == seat.Code).GroupBy(unit => unit.Type)
                        .ToImmutableSortedDictionary(group => group.Key, group => new UnitSequence(group.Max(unit => unit.Id.Ordinal), group.Max(unit => unit.Id.Ordinal))),
                }),
            ],
            Control = control.EnumerateArray().ToImmutableSortedDictionary(row => HexCell.Parse(row[0].GetString() ?? string.Empty), row => OwnerOf(start, names, row[1].GetString())),
            Rubble = rows.GetProperty("rubble").EnumerateArray().ToImmutableSortedDictionary(row => HexCell.Parse(row[0].GetString() ?? string.Empty), row => new TacticalFeatures(Flag(row[1]), Flag(row[2]), Flag(row[3]))),
            FortifiedCells = FortifiedOf(map, rows.GetProperty("fortified")),
            Production = ImmutableSortedDictionary<HexCell, HexProduction>.Empty,
        };
        if (rows.TryGetProperty("damaged", out JsonElement damaged))
        {
            foreach (JsonElement row in damaged.EnumerateArray())
            {
                state = state with { Infrastructure = state.Infrastructure.SetItem(HexCell.Parse(row[0].GetString() ?? string.Empty), new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32())) };
            }
        }
        else
        {
            foreach (HexCell hex in state.Rubble.Keys.Select(cell => map.Profile.Resolutions.StrategicParentCell(cell)).Distinct())
            {
                state = state with { Infrastructure = state.Infrastructure.SetItem(hex, CellFeatures.Count(map, state, hex)) };
            }
        }

        return WithProduction(state, rows);
    }

    /// <summary>Builds the origin of a unit as a birth does.</summary>
    /// <remarks>
    /// <para>Purpose: Without the country and area of the tactical birth cell, the origin bonus would be off in every replayed turn.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: An origin with country and area, or without when the tactical cell is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="birth">The strategic birth hex.</param>
    /// <param name="tactical">The tactical birth cell, or null.</param>
    internal static UnitOrigin OriginOf(GameMap map, HexCell birth, HexCell? tactical)
    {
        AgentWars.Core.Terrain.TerrainKind hexTerrain = map.Hexes.TryGetValue(birth, out StrategicHex? hex) ? hex.Terrain : AgentWars.Core.Terrain.TerrainKind.Water;
        if (tactical is not { } cell)
        {
            return new UnitOrigin(birth, null, hexTerrain, false);
        }

        bool found = map.TacticalCells.TryGetValue(cell, out TacticalCell tacticalCell);
        return new UnitOrigin(birth, cell, found ? tacticalCell.Terrain : hexTerrain, found && tacticalCell.IsUrban)
        {
            Country = map.BirthCountries.GetValueOrDefault(cell),
            Area = map.OriginAreas.GetValueOrDefault(cell),
        };
    }

    /// <summary>Groups the fortified tactical cells by their strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: The state keeps fortified cells under the hex that holds them.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: One sorted set for each hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cells">The tactical cells.</param>
    private static ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>> FortifiedOf(GameMap map, JsonElement cells) =>
        cells.EnumerateArray().Select(cell => HexCell.Parse(cell.GetString() ?? string.Empty))
            .GroupBy(cell => map.Profile.Resolutions.StrategicParentOf(cell))
            .ToImmutableSortedDictionary(group => group.Key, group => group.ToImmutableSortedSet());

    /// <summary>Puts the queues and the stored points onto a state.</summary>
    /// <remarks>
    /// <para>Purpose: A queue with no progress row has no stored points.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: The state with its production.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown item.</para>
    /// </remarks>
    /// <param name="state">The state so far.</param>
    /// <param name="rows">The state's rows.</param>
    private static MatchState WithProduction(MatchState state, JsonElement rows)
    {
        Dictionary<HexCell, List<QueueEntry>> queues = [];
        foreach (JsonElement row in rows.GetProperty("queues").EnumerateArray())
        {
            HexCell cell = HexCell.Parse(row[0].GetString() ?? string.Empty);
            queues.TryAdd(cell, []);
            queues[cell].Add(new QueueEntry(ItemOf(row[1].GetString()), row[2].GetInt32()));
        }

        foreach (JsonElement row in rows.GetProperty("progress").EnumerateArray())
        {
            HexCell cell = HexCell.Parse(row[0].GetString() ?? string.Empty);
            state = state.WithProduction(cell, new HexProduction([.. queues.GetValueOrDefault(cell) ?? []], row[1].GetInt32(), row[2].GetInt32() == 1 ? ItemOf(row[3].GetString()) : null));
            queues.Remove(cell);
        }

        foreach ((HexCell cell, List<QueueEntry> entries) in queues)
        {
            state = state.WithProduction(cell, new HexProduction([.. entries], 0, null));
        }

        return state;
    }

    /// <summary>Reads a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the row readers.</para>
    /// <para>When to use: By <see cref="With"/>.</para>
    /// <para>Expected outcome: The ID.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for text that is not an ID.</para>
    /// </remarks>
    /// <param name="value">The JSON string.</param>
    public static UnitId Id(JsonElement value) => UnitId.TryParse(value.GetString()) ?? throw new InvalidDataException("Bad unit " + value);

    /// <summary>Reads an owner column.</summary>
    /// <remarks>
    /// <para>Purpose: Names to owners.</para>
    /// <para>When to use: By the row readers.</para>
    /// <para>Expected outcome: Neutral for <c>neutral</c>, otherwise the seat of that name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with the seats.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="name">The owner name.</param>
    public static Owner OwnerOf(MatchState state, string[] names, string? name) =>
        name == "neutral" ? Owner.Neutral : Owner.Of(state.Seats[Array.IndexOf(names, name)].Id);

    /// <summary>Reads a queue item name.</summary>
    /// <remarks>
    /// <para>Purpose: Names to items.</para>
    /// <para>When to use: By <see cref="WithProduction"/>.</para>
    /// <para>Expected outcome: The item.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The item name.</param>
    private static QueueItem ItemOf(string? name)
    {
        foreach (QueueItem item in Enum.GetValues<QueueItem>())
        {
            if (string.Equals(BuildRules.ItemName(item), name, StringComparison.Ordinal))
            {
                return item;
            }
        }

        throw new InvalidDataException("Bad item " + name);
    }

    /// <summary>Reads a flag that the export writes as a boolean or as 0 and 1.</summary>
    /// <remarks>
    /// <para>Purpose: Tolerates both forms.</para>
    /// <para>When to use: By the row readers.</para>
    /// <para>Expected outcome: True for true or a non-zero number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value.</param>
    public static bool Flag(JsonElement value) => value.ValueKind == JsonValueKind.True || (value.ValueKind == JsonValueKind.Number && value.GetInt32() != 0);
}
