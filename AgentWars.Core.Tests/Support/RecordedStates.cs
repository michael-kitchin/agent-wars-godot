using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds match states from what a recorded turn holds.</summary>
/// <remarks>
/// <para>Purpose: Lets the tests of fog, orders and production start from the units and intel the reference had at the start of a turn, with the seats of the recorded match.</para>
/// <para>When to use: In the tests that replay the two recorded matches.</para>
/// <para>Expected outcome: A match state whose seats are those of the recording, in the same order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordedStates
{
    private static readonly Dictionary<string, GameMap> Maps = [];

    /// <summary>Loads a map once for all the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Loading the global map is slow, and tests only read it.</para>
    /// <para>When to use: Whenever a test needs the map of a recording.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    public static GameMap MapOf(string mapId)
    {
        lock (Maps)
        {
            if (!Maps.TryGetValue(mapId, out GameMap? map))
            {
                map = GameMapLoader.Load(PackFolder.Root(), mapId);
                Maps[mapId] = map;
            }

            return map;
        }
    }

    /// <summary>Starts the match that a recording describes.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the same seats, homes and settings as the reference's match, so seat 1 of the recording is seat 1 here.</para>
    /// <para>When to use: First, by every test that replays a recorded turn.</para>
    /// <para>Expected outcome: The opening state of the match, with the intel of its first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">Any turn of the recording.</param>
    public static MatchState Start(RecordedTurn turn)
    {
        JsonElement match = turn.Match;
        GameMap map = MapOf(match.GetProperty("mapId").GetString() ?? string.Empty);
        ImmutableArray<SeatRequest> seats =
        [
            .. match.GetProperty("seats").EnumerateArray().Select(seat =>
            {
                string home = seat[2].GetString() ?? string.Empty;
                return new SeatRequest(seat[1].GetString() == "human" ? SeatKind.Human : SeatKind.Ai, map.Homes.First(candidate => candidate.Id == home || candidate.DisplayName == home).Id, DoctrineChoice.Random);
            }),
        ];
        GameSize size = Enum.Parse<GameSize>(match.GetProperty("size").GetString() ?? string.Empty, true);
        var settings = new MatchSettings(size, new VictorySettings(VictoryRule.LastSideStanding, null), match.GetProperty("fog").GetBoolean());
        return MatchSetup.Create(map, new NewMatchRequest(settings, seats, match.GetProperty("seed").GetUInt32()), new SeededRandomSources());
    }

    /// <summary>Finds the seat of a recorded seat name.</summary>
    /// <remarks>
    /// <para>Purpose: Recorded rows name seats such as opponent2, and the state names them seat2.</para>
    /// <para>When to use: When reading recorded rows.</para>
    /// <para>Expected outcome: The seat that has the same place in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    /// <param name="state">The state, started from the same recording.</param>
    /// <param name="name">The recorded seat name.</param>
    public static MatchSeat SeatOf(RecordedTurn turn, MatchState state, string name)
    {
        int index = turn.Match.GetProperty("seats").EnumerateArray().Select((seat, position) => (Name: seat[0].GetString(), position)).First(seat => seat.Name == name).position;
        return state.Seats[index];
    }

    /// <summary>Builds a unit of the recording.</summary>
    /// <remarks>
    /// <para>Purpose: Recorded rows give a unit's ID, owner and hex, which is all that fog and orders read. The owner <c>neutral</c> is Neutral, whose units keep the IDs of the seat they came from.</para>
    /// <para>When to use: When replacing the units of a start with the recorded ones.</para>
    /// <para>Expected outcome: A unit with a plain origin on its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    /// <param name="state">The state, started from the same recording.</param>
    /// <param name="row">A row of id, owner and cell.</param>
    public static MatchUnit UnitOf(RecordedTurn turn, MatchState state, JsonElement row)
    {
        UnitId id = UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit " + row[0]);
        HexCell cell = HexCell.Parse(row[2].GetString() ?? string.Empty);
        Owner owner = row[1].GetString() == "neutral" ? Owner.Neutral : Owner.Of(SeatOf(turn, state, row[1].GetString() ?? string.Empty).Id);
        return new MatchUnit(id, owner, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), 1);
    }

    /// <summary>Builds the state at the start of a recorded turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the units of <c>plannedUnits</c>, the infrastructure of the hexes in <c>damaged</c> and the intel the seats held before the turn.</para>
    /// <para>When to use: By tests that check what the seats know while they plan.</para>
    /// <para>Expected outcome: A state on the recorded turn number with the recorded units and intel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    public static MatchState Planning(RecordedTurn turn)
    {
        MatchState start = Start(turn);
        MatchState state = start with { TurnNumber = turn.Turn, Units = [.. turn.Result.GetProperty("plannedUnits").EnumerateArray().Select(row => UnitOf(turn, start, row))] };
        foreach (JsonElement row in turn.Result.GetProperty("damaged").EnumerateArray())
        {
            state = state with { Infrastructure = state.Infrastructure.SetItem(HexCell.Parse(row[0].GetString() ?? string.Empty), new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32())) };
        }

        return WithIntel(turn, state, turn.HexIntelBefore, UnitIntelBefore(turn));
    }

    /// <summary>Reads the unit intel that the seats held before a recorded turn.</summary>
    /// <remarks>
    /// <para>Purpose: The first turn records it, and each later turn holds what the turn before left.</para>
    /// <para>When to use: By <see cref="Planning"/>.</para>
    /// <para>Expected outcome: The rows of seat, unit, cell, state, last seen turn and stale turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    public static List<JsonElement> UnitIntelBefore(RecordedTurn turn) =>
        !turn.HasFog
            ? []
            : [.. (turn.Result.TryGetProperty("unitIntelBefore", out JsonElement first) ? first : turn.Previous?.Result.GetProperty("unitIntelAfter") ?? default).EnumerateArrayOrEmpty()];

    /// <summary>Gives the seats of a state the intel in recorded rows.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the intel of every seat with the recorded rows.</para>
    /// <para>When to use: By <see cref="Planning"/> and by tests that replay the end of a turn.</para>
    /// <para>Expected outcome: Each seat holds its own rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    /// <param name="state">The state to change.</param>
    /// <param name="hexRows">Rows of seat, cell, state and last seen turn.</param>
    /// <param name="unitRows">Rows of seat, unit, cell, state, last seen turn and stale turn.</param>
    public static MatchState WithIntel(RecordedTurn turn, MatchState state, IEnumerable<JsonElement> hexRows, IEnumerable<JsonElement> unitRows)
    {
        Dictionary<UnitId, Owner> owners = state.Units.ToDictionary(unit => unit.Id, unit => unit.Owner);
        return state with
        {
            Seats =
            [
                .. state.Seats.Select(seat =>
                {
                    JsonElement[] hexes = [.. hexRows.Where(row => SeatOf(turn, state, row[0].GetString() ?? string.Empty).Id == seat.Id)];
                    JsonElement[] units = [.. unitRows.Where(row => SeatOf(turn, state, row[0].GetString() ?? string.Empty).Id == seat.Id)];
                    return seat with
                    {
                        Intel = new SeatIntel(
                            hexes.ToImmutableSortedDictionary(row => HexCell.Parse(row[1].GetString() ?? string.Empty), row => new HexIntel(row[2].GetString() == "visible", row[3].GetInt32())),
                            units.ToImmutableSortedDictionary(
                                row => UnitId.TryParse(row[1].GetString())!.Value,
                                row =>
                                {
                                    UnitId id = UnitId.TryParse(row[1].GetString())!.Value;
                                    return new UnitIntel(id, owners.GetValueOrDefault(id), HexCell.Parse(row[2].GetString() ?? string.Empty), row[3].GetString() == "current", row[4].GetInt32(), row[5].GetInt32());
                                })),
                    };
                }),
            ],
        };
    }
}

/// <summary>Reads a JSON array that may be missing.</summary>
/// <remarks>
/// <para>Purpose: A turn without recorded intel gives a default element.</para>
/// <para>When to use: By <see cref="RecordedStates"/>.</para>
/// <para>Expected outcome: The items, or none for a default element.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class JsonArrayExtensions
{
    /// <summary>Lists the items of an array, or nothing for a default element.</summary>
    /// <remarks>
    /// <para>Purpose: Avoids an exception on a default element.</para>
    /// <para>When to use: When reading recorded rows.</para>
    /// <para>Expected outcome: The array's items.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="element">The element.</param>
    public static IEnumerable<JsonElement> EnumerateArrayOrEmpty(this JsonElement element) =>
        element.ValueKind == JsonValueKind.Array ? element.EnumerateArray() : [];
}
