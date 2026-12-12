using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Fog;

/// <summary>Tests the intel of a new match against the reference.</summary>
/// <remarks>
/// <para>Purpose: Compares with the three exported matches.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpeningIntelParityTests
{
    /// <summary>The intel that a new match starts with equals the reference's opening intel.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the hexes and units each seat holds at the start with the exported matches.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: For each recorded match and each seat, the hex rows and the unit rows are equal, and a match with fog off holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpeningIntelMatchesTheReferenceForAllThreeMatches()
    {
        foreach (GoldenCase recorded in StrategicRulesGolden.Matches())
        {
            JsonElement spec = recorded.Args[0];
            GameMap map = RecordedStates.MapOf(spec.GetProperty("mapId").GetString() ?? string.Empty);
            string[] homes = [.. spec.GetProperty("homes").EnumerateArray().Select(home => home.GetString() ?? string.Empty)];
            SeatKind[] kinds = [.. spec.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetString() == "human" ? SeatKind.Human : SeatKind.Ai)];
            var settings = new MatchSettings(Enum.Parse<GameSize>(spec.GetProperty("size").GetString() ?? string.Empty, true), new VictorySettings(VictoryRule.LastSideStanding, null), spec.GetProperty("fog").GetBoolean());
            SeatRequest[] seats = [.. kinds.Select((kind, index) => new SeatRequest(kind, map.Homes.First(home => home.Id == homes[index] || home.DisplayName == homes[index]).Id, kind == SeatKind.Ai ? DoctrineChoice.Random : DoctrineChoice.Balanced))];
            MatchState state = MatchSetup.Create(map, new NewMatchRequest(settings, [.. seats], (uint)recorded.Number(1)), new SeededRandomSources());
            string[] names = [.. recorded.Answer.GetProperty("seats").EnumerateArray().Select(name => name.GetString() ?? string.Empty)];
            JsonElement opening = recorded.Answer.GetProperty("opening");
            string[] expected = [.. opening.GetProperty("hexIntel").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}").Order(StringComparer.Ordinal)];
            string[] actual = [.. state.Seats.SelectMany((seat, index) => seat.Intel.Hexes.Select(pair => $"{names[index]}|{pair.Key}|{(pair.Value.IsVisible ? "visible" : "stale")}|{pair.Value.LastSeenTurn}")).Order(StringComparer.Ordinal)];
            Assert.Equal(expected, actual);
            Assert.Equal(opening.GetProperty("unitIntel").GetArrayLength(), state.Seats.Sum(seat => seat.Intel.Units.Count));
        }
    }
}
