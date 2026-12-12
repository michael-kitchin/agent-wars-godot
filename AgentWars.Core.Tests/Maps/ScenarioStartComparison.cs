using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Compares a new match with a starting position that the reference recorded.</summary>
/// <remarks>
/// <para>Purpose: Starts the recorded request with the port's setup and lists every difference in seats, units and control.</para>
/// <para>When to use: By the scenario parity test, with the map that it already loaded.</para>
/// <para>Expected outcome: A list of differences, empty when the start is the same.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ScenarioStartComparison
{
    /// <summary>Starts one recorded match and compares it.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the request from the recorded arguments, uses random doctrines for AI seats, small size and the deathmatch rule.</para>
    /// <para>When to use: By the scenario parity test.</para>
    /// <para>Expected outcome: The differences found.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map that the recorded start is on.</param>
    /// <param name="recorded">The recorded call, whose arguments are the map, the homes, the kinds and the seed.</param>
    public static List<string> Differences(GameMap map, GoldenCase recorded)
    {
        string[] homes = [.. recorded.Args[1].EnumerateArray().Select(home => home.GetString() ?? string.Empty)];
        SeatKind[] kinds = [.. recorded.Args[2].EnumerateArray().Take(homes.Length).Select(kind => kind.GetString() == "human" ? SeatKind.Human : SeatKind.Ai)];
        ImmutableArray<SeatRequest> seats =
        [
            .. kinds.Select((kind, index) => new SeatRequest(
                kind,
                map.Homes.First(home => home.Id == homes[index] || home.DisplayName == homes[index]).Id,
                kind == SeatKind.Ai ? DoctrineChoice.Random : DoctrineChoice.Balanced)),
        ];
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), seats, (uint)recorded.Number(3));

        MatchState state = MatchSetup.Create(map, request, new SeededRandomSources());

        JsonElement golden = recorded.Answer;
        Dictionary<string, int> seatNumbers = golden.GetProperty("seats").EnumerateArray()
            .ToDictionary(seat => seat.GetProperty("seat_id").GetString() ?? string.Empty, seat => seat.GetProperty("seat_order").GetInt32());
        return [.. SeatDifferences(state, golden), .. UnitDifferences(state, golden, seatNumbers), .. ControlDifferences(state, golden, seatNumbers)];
    }

    /// <summary>Compares the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the count, the kind, the home and the doctrine of each.</para>
    /// <para>When to use: By <see cref="Differences"/>.</para>
    /// <para>Expected outcome: The differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new match.</param>
    /// <param name="golden">The recorded answer.</param>
    private static List<string> SeatDifferences(MatchState state, JsonElement golden)
    {
        JsonElement[] seats = [.. golden.GetProperty("seats").EnumerateArray()];
        if (seats.Length != state.Seats.Length)
        {
            return [$"{state.Seats.Length} seats, not {seats.Length}"];
        }

        List<string> differences = [];
        for (int index = 0; index < seats.Length; index++)
        {
            MatchSeat seat = state.Seats[index];
            string? doctrine = seats[index].GetProperty("doctrine").GetString();
            string actualDoctrine = seat.Doctrine?.Doctrine.ToString().ToLowerInvariant() ?? "none";
            string home = seats[index].GetProperty("home_region").GetString() ?? string.Empty;
            if (seats[index].GetProperty("kind").GetString() != (seat.Kind == SeatKind.Human ? "human" : "ai") || home != seat.Home.DisplayName || (doctrine ?? "none") != actualDoctrine)
            {
                differences.Add($"seat {index + 1} is {seat.Kind}/{seat.Home.DisplayName}/{actualDoctrine}, not {seats[index]}");
            }
        }

        return differences;
    }

    /// <summary>Compares the units.</summary>
    /// <remarks>
    /// <para>Purpose: Writes one line for each unit with every field and compares them in order.</para>
    /// <para>When to use: By <see cref="Differences"/>.</para>
    /// <para>Expected outcome: The differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new match.</param>
    /// <param name="golden">The recorded answer.</param>
    /// <param name="seatNumbers">The seat number of each recorded seat name.</param>
    private static List<string> UnitDifferences(MatchState state, JsonElement golden, Dictionary<string, int> seatNumbers)
    {
        string[] expected = [.. golden.GetProperty("units").EnumerateArray().Select(unit => ExpectedLine(unit, seatNumbers))];
        string[] actual = [.. state.Units.Select(ActualLine)];
        List<string> differences = [];
        if (expected.Length != actual.Length)
        {
            differences.Add($"{actual.Length} units, not {expected.Length}");
        }

        for (int index = 0; index < Math.Min(expected.Length, actual.Length); index++)
        {
            if (expected[index] != actual[index])
            {
                differences.Add($"unit {index}: {actual[index]} not {expected[index]}");
            }
        }

        return differences;
    }

    /// <summary>Writes the line of a recorded unit.</summary>
    /// <remarks>
    /// <para>Purpose: Joins every compared field with a bar.</para>
    /// <para>When to use: By <see cref="UnitDifferences"/>.</para>
    /// <para>Expected outcome: The line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The recorded unit.</param>
    /// <param name="seatNumbers">The seat number of each recorded seat name.</param>
    private static string ExpectedLine(JsonElement unit, Dictionary<string, int> seatNumbers)
    {
        string Text(string name) => unit.GetProperty(name) is { ValueKind: not JsonValueKind.Null } value ? (value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText()) : string.Empty;
        return string.Join('|', Text("id"), seatNumbers[Text("player")], Text("unit_type"), Text("h3_index"), Text("display_order"), Text("birth_h3_index"), Text("birth_res_t_h3_index"),
            Text("birth_terrain_kind"), Text("birth_is_urban"), Text("birth_country_name"), Text("birth_country_code"), Text("birth_area_id"), Text("birth_area_name"), Text("formed_turn"), Text("is_mercenary"));
    }

    /// <summary>Writes the line of a new unit.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the same fields in the same order.</para>
    /// <para>When to use: By <see cref="UnitDifferences"/>.</para>
    /// <para>Expected outcome: The line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The new unit.</param>
    private static string ActualLine(MatchUnit unit) => string.Join(
        '|', unit.Id, unit.Owner.Seat?.Number.ToString(CultureInfo.InvariantCulture), unit.Type.ToString().ToLowerInvariant(), unit.Cell, unit.DisplayOrder.ToString(CultureInfo.InvariantCulture),
        unit.Origin.StrategicCell, unit.Origin.TacticalCell?.ToString() ?? string.Empty, TerrainKindNames.Of(unit.Origin.Terrain), unit.Origin.IsUrban ? "1" : "0",
        unit.Origin.CountryName ?? string.Empty, unit.Origin.CountryCode ?? string.Empty, unit.Origin.AreaId ?? string.Empty, unit.Origin.AreaName ?? string.Empty,
        unit.FormedTurn.ToString(CultureInfo.InvariantCulture), unit.IsMercenary ? "1" : "0");

    /// <summary>Compares the control.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the sorted hex and seat pairs.</para>
    /// <para>When to use: By <see cref="Differences"/>.</para>
    /// <para>Expected outcome: The differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new match.</param>
    /// <param name="golden">The recorded answer.</param>
    /// <param name="seatNumbers">The seat number of each recorded seat name.</param>
    private static List<string> ControlDifferences(MatchState state, JsonElement golden, Dictionary<string, int> seatNumbers)
    {
        HashSet<string> expected = [.. golden.GetProperty("control").EnumerateArray().Select(row => $"{row[0].GetString()}={seatNumbers[row[1].GetString() ?? string.Empty]}")];
        HashSet<string> actual = [.. state.Control.Select(pair => $"{pair.Key}={pair.Value.Seat?.Number}")];
        string[] missing = [.. expected.Except(actual).Order(StringComparer.Ordinal)];
        string[] extra = [.. actual.Except(expected).Order(StringComparer.Ordinal)];
        return missing.Length + extra.Length == 0 ? [] : [$"control lacks {missing.Length} ({string.Join(", ", missing.Take(3))}) and has {extra.Length} extra ({string.Join(", ", extra.Take(3))})"];
    }
}
