using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays the three exported matches turn by turn.</summary>
/// <remarks>
/// <para>Purpose: Applies each recorded edit, compares each refusal text, resolves the turn and compares the whole state with the one the reference left: units, control, queues, progress, fortified cells, credits, hex intel, unit intel and standing orders. The matches reach no combat, so a turn can be played from its start.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The same state after every turn. A failure names the match, the turn and the first field that differs, because later differences usually follow from it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnParityTests
{
    /// <summary>Plays one exported match.</summary>
    /// <remarks>
    /// <para>Purpose: One test case for each exported match.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The position of the match in the export.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AnExportedMatchPlaysTheSameTurns(int index)
    {
        GoldenCase recorded = StrategicRulesGolden.Matches()[index];
        JsonElement spec = recorded.Args[0];
        GameMap map = RecordedStates.MapOf(spec.GetProperty("mapId").GetString() ?? string.Empty);
        string[] names = [.. recorded.Answer.GetProperty("seats").EnumerateArray().Select(name => name.GetString() ?? string.Empty)];
        string label = $"{spec.GetProperty("mapId").GetString()} fog {spec.GetProperty("fog").GetBoolean()}";
        MatchState state = Start(map, spec, (uint)recorded.Number(1));
        Assert.Null(MatchSnapshots.FirstDifference(state, names, recorded.Answer.GetProperty("opening")));

        int turn = 0;
        foreach (JsonElement recordedTurn in recorded.Answer.GetProperty("turns").EnumerateArray())
        {
            turn++;
            foreach (JsonElement edit in recordedTurn.GetProperty("edits").EnumerateArray())
            {
                SeatId seat = state.Seats[Array.IndexOf(names, edit.GetProperty("seat").GetString())].Id;
                (MatchState edited, string? refusal) = GoldenEdits.Apply(map, state, seat, edit);
                string? wanted = edit.TryGetProperty("refused", out JsonElement reason) ? reason.GetString() : null;
                Assert.True(string.Equals(wanted, refusal, StringComparison.Ordinal), $"{label} turn {turn}: {edit.GetRawText()} was refused with '{refusal}' but the reference says '{wanted}'");
                state = edited;
            }

            var moves = new Dictionary<SeatId, ImmutableArray<UnitMove>>();
            foreach (JsonElement row in recordedTurn.GetProperty("moves").EnumerateArray())
            {
                SeatId seat = state.Seats[Array.IndexOf(names, row[0].GetString())].Id;
                var move = new UnitMove(UnitId.TryParse(row[1].GetString())!.Value, HexCell.Parse(row[2].GetString() ?? string.Empty));
                // The reference made every scripted move, so a refusal here is a difference to explain and not a move to skip.
                Assert.True(MoveRules.Check(map, state, seat, move) is null, $"{label} turn {turn}: {row.GetRawText()} was refused with '{MoveRules.Check(map, state, seat, move)}'");
                moves[seat] = moves.GetValueOrDefault(seat, []).Add(move);
            }

            state = StrategicTurn.Resolve(state, map, MoveOrders.Wrap(moves), new SeededRandomSources()).State;
            string? difference = MatchSnapshots.FirstDifference(state, names, recordedTurn.GetProperty("after"));
            Assert.True(difference is null, $"{label} turn {turn}: {difference}.");
        }
    }

    /// <summary>Starts the match as the exporter did.</summary>
    /// <remarks>
    /// <para>Purpose: The same seats, homes, size, fog and seed as the export.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="spec">The exported setup.</param>
    /// <param name="seed">The seed.</param>
    private static MatchState Start(GameMap map, JsonElement spec, uint seed)
    {
        string[] homes = [.. spec.GetProperty("homes").EnumerateArray().Select(home => home.GetString() ?? string.Empty)];
        SeatKind[] kinds = [.. spec.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetString() == "human" ? SeatKind.Human : SeatKind.Ai)];
        var settings = new MatchSettings(Enum.Parse<GameSize>(spec.GetProperty("size").GetString() ?? string.Empty, true), new VictorySettings(VictoryRule.LastSideStanding, null), spec.GetProperty("fog").GetBoolean());
        SeatRequest[] requests = [.. kinds.Select((kind, index) => new SeatRequest(kind, map.Homes.First(home => home.Id == homes[index] || home.DisplayName == homes[index]).Id, kind == SeatKind.Ai ? DoctrineChoice.Random : DoctrineChoice.Balanced))];
        return MatchSetup.Create(map, new NewMatchRequest(settings, [.. requests], seed), new SeededRandomSources());
    }
}
