using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Starts the battles of the two recorded matches and compares the placement.</summary>
/// <remarks>
/// <para>Purpose: Proves the placement equals the reference on real battles: the sub-units in order, the counts placed and every draw.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every recorded battle is placed as recorded.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedStartTests
{
    /// <summary>The names of the four AI sides of the recorded matches, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The recordings name their owners as the reference does.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: Four names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly string[] Names = ["opponent", "opponent2", "opponent3", "opponent4"];

    /// <summary>Starts every recorded battle and compares the placement.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the recorded state with its previous hexes, places the battle under the recorded id and compares the sub-units, the counts and the draws.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedBattleIsPlacedAsRecorded()
    {
        int compared = 0;
        List<string> differences = [];
        foreach (RecordedBattle recorded in RecordedBattles.FogOff().Concat(RecordedBattles.FogOn()))
        {
            JsonElement start = recorded.Result.GetProperty("start");
            (GameMap map, MatchState state) = StateOf(recorded, start);
            var random = new RememberingRandomSources(new SeededRandomSources());

            BattlePlacement placed = BattleStart.Place(map, state, HexCell.Parse(start.GetProperty("snapshot").GetProperty("enclosingStrategicH3Index").GetString() ?? string.Empty), new BattleId(recorded.BattleId), random);

            string? difference = Difference(start, placed, random);
            compared++;
            if (difference is not null)
            {
                differences.Add($"{recorded.BattleId}: {difference}");
            }
        }

        Assert.True(compared >= 20, "Too few battles were compared: " + compared);
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} battles differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    /// <summary>Builds the recorded state of a battle's turn.</summary>
    /// <remarks>
    /// <para>Purpose: Four AI seats on the recorded map, with the recorded units, control, rubble, fortified cells and previous hexes.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: The map and the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorded">The recorded battle.</param>
    /// <param name="start">Its start record.</param>
    internal static (GameMap Map, MatchState State) StateOf(RecordedBattle recorded, JsonElement start)
    {
        JsonElement match = recorded.Match;
        GameMap map = RecordedStates.MapOf(match.GetProperty("mapId").GetString() ?? string.Empty);
        BonusLevel Level(string name) => Enum.Parse<BonusLevel>(match.GetProperty(name).GetString() ?? string.Empty, true);
        var bonuses = new MatchBonuses(Level("origin"), Level("terrain"), Level("weather"), Level("tech"), match.GetProperty("startMonth").GetInt32());
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false) { Bonuses = bonuses };
        ImmutableArray<SeatRequest> seats = [.. map.Homes.Take(Names.Length).Select(home => new SeatRequest(SeatKind.Ai, home.Id, DoctrineChoice.Random))];
        MatchState opening = MatchSetup.Create(map, new NewMatchRequest(settings, seats, match.GetProperty("seed").GetUInt32()), new SeededRandomSources());
        JsonObject withQueues = JsonNode.Parse(start.GetProperty("state").GetRawText())?.AsObject() ?? [];
        withQueues["queues"] = new JsonArray();
        withQueues["progress"] = new JsonArray();
        JsonElement rows = JsonSerializer.SerializeToElement(withQueues);
        MatchState state = CombatStates.With(map, opening, rows, Names, rows.GetProperty("control"), rows.GetProperty("turn").GetInt32());
        return (map, state with
        {
            PreviousHexes = start.GetProperty("previousHexes").EnumerateArray().ToImmutableSortedDictionary(row => CombatStates.Id(row[0]), row => HexCell.Parse(row[1].GetString() ?? string.Empty)),
        });
    }

    /// <summary>Tells how a placement differs from the recorded one.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the draws, the sub-units in order and the counts placed.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The recorded start.</param>
    /// <param name="placed">The port's placement.</param>
    /// <param name="random">The draws the port made.</param>
    private static string? Difference(JsonElement start, BattlePlacement placed, RememberingRandomSources random)
    {
        JsonElement draws = start.GetProperty("draws");
        if (draws.GetArrayLength() != random.Streams.Count)
        {
            return $"{random.Streams.Count} streams but recorded {draws.GetArrayLength()}";
        }

        for (int index = 0; index < random.Streams.Count; index++)
        {
            JsonElement stream = draws[index];
            if (random.Streams[index].Stream.Seed != stream.GetProperty("seed").GetUInt32() || !random.Streams[index].Values.SequenceEqual(stream.GetProperty("values").EnumerateArray().Select(value => value.GetDouble())))
            {
                return $"stream {index} differs";
            }
        }

        if (placed.Battle is not { } battle)
        {
            return "no battle: " + placed.Failure;
        }

        string[] expected = [.. start.GetProperty("snapshot").GetProperty("subUnits").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetString()}")];
        string[] got = [.. battle.SubUnits.Select(unit => $"{TextOf(unit.Id)}|{(unit.Owner.Seat is { } seat ? Names[seat.Number - 1] : "neutral")}|{unit.Type.ToString().ToLowerInvariant()}|{unit.Cell}")];
        return expected.SequenceEqual(got) ? null : "sub-units";
    }

    /// <summary>Writes a sub-unit's id the way the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's id is the parent's id, <c>-s</c> and the slot.</para>
    /// <para>When to use: By <see cref="Difference"/> only.</para>
    /// <para>Expected outcome: The text of the id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The sub-unit's id.</param>
    private static string TextOf(SubUnitId id) => id.ToString();
}
