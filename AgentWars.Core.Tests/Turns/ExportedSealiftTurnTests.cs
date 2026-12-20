using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays the exported turns with boardings, moves of units aboard and Neutral transports, and compares their end with the reference.</summary>
/// <remarks>
/// <para>Purpose: Proves boarding, the rules for going ashore of each kind of seat, the drop of an AI move to the unit's own hex and Neutral's transports together, as one whole turn.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The kept moves, the cargo after the AI plans, every table at the end of the turn and every standing order equal the reference's.</para>
/// <para>Exceptions: None. These turns hold one human seat, with fog and bonuses off, and are single turns.</para>
/// </remarks>
public sealed class ExportedSealiftTurnTests
{
    /// <summary>Reads the moves of a row list.</summary>
    /// <remarks>
    /// <para>Purpose: The export lists a move as the unit and the destination hex.</para>
    /// <para>When to use: By the comparison.</para>
    /// <para>Expected outcome: One move for each row, in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    private static IEnumerable<UnitMove> MovesOf(JsonElement rows) => rows.EnumerateArray().Select(row => new UnitMove(CombatStates.Id(row[0]), HexCell.Parse(row[1].GetString() ?? string.Empty)));

    /// <summary>Describes moves as text in the order of their units' text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sorts unit IDs as text, so the two lists are compared in that order.</para>
    /// <para>When to use: By the comparison.</para>
    /// <para>Expected outcome: One text for each move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moves">The moves.</param>
    private static string[] Texts(IEnumerable<UnitMove> moves) => [.. moves.Select(move => $"{move.Unit} {move.To}").Order(StringComparer.Ordinal)];

    /// <summary>All 30 exported turns end as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Plays what the host does with each plan: the human's plan as given, and for each AI seat the unloading of units that have a move, the check of its rows and the drop of the bad ones.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference in the kept moves, the cargo before the turn, any table after it or Neutral's orders.</para>
    /// <para>Exceptions: An assertion failure that lists the first differences.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedSealiftTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        int keptAboard = 0;
        IReadOnlyList<GoldenCase> cases = ExportedSealift.Turns();
        Assert.Equal(30, cases.Count);
        for (int number = 0; number < cases.Count; number++)
        {
            GoldenCase entry = cases[number];
            (GameMap map, MatchState start) = CombatStates.Start(entry.Args[0], entry.Args[1].GetUInt32());
            string[] names = CombatStates.NamesOf(start.Seats.Length);
            MatchState state = CombatStates.With(map, start, entry.Answer.GetProperty("before"));
            Dictionary<SeatId, OrderSet> kept = [];
            Dictionary<string, JsonElement> wantedKept = entry.Answer.GetProperty("keptMoves").EnumerateArray().ToDictionary(row => row[0].GetString() ?? string.Empty, row => row[1]);
            foreach (JsonElement row in entry.Answer.GetProperty("orders").EnumerateArray())
            {
                string name = row[0].GetString() ?? string.Empty;
                SeatId seat = state.Seats[Array.IndexOf(names, name)].Id;
                var sent = new OrderSet
                {
                    Moves = [.. MovesOf(row[1].GetProperty("moves"))],
                    Boardings = [.. row[1].GetProperty("boardings").EnumerateArray().Select(pair => new BoardingOrder(CombatStates.Id(pair[0]), CombatStates.Id(pair[1])))],
                };
                OrderSet used = sent;
                if (state.Seats.First(candidate => candidate.Id == seat).Kind == SeatKind.Human)
                {
                    if (OrderRules.FindProblem(map, state, seat, sent) is { } problem)
                    {
                        differences.Add($"turn {number}: the human's plan was refused: {problem}");
                    }
                }
                else
                {
                    // The reference takes a unit with a move to a hex of the map off its carrier before the move is checked. The port keeps it aboard when the move is refused, so the test does what the reference did and counts the units that the port would have kept aboard.
                    (MatchState corrected, _) = AshoreRules.UnloadForMoves(map, state, seat, sent);
                    state = ElectronUnloading(map, state, seat, sent);
                    keptAboard += state.Units.Count(unit => unit.Carrier is null && corrected.Units.First(other => other.Id == unit.Id).Carrier is not null);
                    (state, OrderSet unloaded) = AshoreRules.UnloadForMoves(map, state, seat, sent);
                    used = OrderRules.KeepLegal(map, state, seat, unloaded).Orders;
                }

                kept[seat] = used;
                if (!Texts(used.Moves).SequenceEqual(Texts(MovesOf(wantedKept[name]))))
                {
                    differences.Add($"turn {number}: {name} keeps {string.Join(';', Texts(used.Moves).Except(Texts(MovesOf(wantedKept[name]))))} where the reference keeps {string.Join(';', Texts(MovesOf(wantedKept[name])).Except(Texts(used.Moves)))}");
                }
            }

            string cargo = string.Join(',', state.Units.Where(unit => unit.Carrier is not null).Select(unit => $"{unit.Id}>{unit.Carrier}").Order(StringComparer.Ordinal));
            string wantedCargo = string.Join(',', entry.Answer.GetProperty("cargoAfterReplies").EnumerateArray().Select(pair => $"{pair[0].GetString()}>{pair[1].GetString()}").Order(StringComparer.Ordinal));
            if (cargo != wantedCargo)
            {
                differences.Add($"turn {number}: the cargo after the plans differs");
            }

            JsonElement wanted = entry.Answer.GetProperty("after");
            var replay = new ReplayCase($"sealift {number}", map, state, [], entry.Answer, names, null);
            MatchState after = StrategicTurn.Resolve(ExportedTurnTables.WithUnitCounters(replay), ElectronOriginMaps.For(map), kept, new SeededRandomSources()).State;
            foreach ((string field, string[] got, string[] expected) in ExportedTurnTables.Tables(replay, after, wanted))
            {
                if (!got.SequenceEqual(expected, StringComparer.Ordinal))
                {
                    differences.Add($"turn {number}: {field}: only the port {string.Join("; ", got.Except(expected, StringComparer.Ordinal).Take(3))}, only the reference {string.Join("; ", expected.Except(got, StringComparer.Ordinal).Take(3))}");
                }
            }

            string[] standing = [.. after.StandingOrders.Values.Select(order => $"{order.Unit} {order.Type.ToString().ToLowerInvariant()} {order.Target?.ToString() ?? "-"} {(order.AvoidsEnemies ? 1 : 0)} {(order.EngagesEnRoute ? 1 : 0)}").Order(StringComparer.Ordinal)];
            string[] wantedStanding = [.. wanted.GetProperty("standing").EnumerateArray()
                .Select(row => $"{row[0].GetString()} {row[1].GetString()} {row[2].GetString() ?? "-"} {row[3].GetInt32()} {row[4].GetInt32()}").Order(StringComparer.Ordinal)];
            if (!standing.SequenceEqual(wantedStanding, StringComparer.Ordinal))
            {
                differences.Add($"turn {number}: standing orders: only the port {string.Join("; ", standing.Except(wantedStanding).Take(2))}, only the reference {string.Join("; ", wantedStanding.Except(standing).Take(2))}");
            }
        }

        // On turn 9 the ship finds a nearer landing that the reference cannot measure, so its march, its units and the control of both hexes differ.
        NamedDifferences.Check(
            differences,
            new NamedDifference("a Neutral ship measures the distance to every landing, also near a pentagon", "turn 9: units: only the port a1-i19|neutral|8112bffffffffff|19|2|0|811cfffffffffff|-; a1-n11|neutral|8112bffffffffff|11|2|0|811cfffffffffff|-, only the reference a1-i19|neutral|81283ffffffffff|19|2|0|811cfffffffffff|-; a1-n11|neutral|81283ffffffffff|11|2|0|811cfffffffffff|-"),
            new NamedDifference("a Neutral ship measures the distance to every landing, also near a pentagon", "turn 9: control: only the port 8112bffffffffff|neutral; 81283ffffffffff|human, only the reference 8112bffffffffff|human; 81283ffffffffff|neutral"),
            new NamedDifference("a Neutral ship measures the distance to every landing, also near a pentagon", "turn 9: standing orders: only the port a1-n11 march 8112bffffffffff 1 1, only the reference a1-n11 march 81283ffffffffff 1 1"));
        Assert.Equal(106, keptAboard);
    }

    /// <summary>Takes the units of an AI plan that have a move to a hex of the map off their carriers, as the reference did.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the corrected code the input of the reference, so that the whole rest of the turn stays compared.</para>
    /// <para>When to use: Before <see cref="AshoreRules.UnloadForMoves"/>, for an AI seat.</para>
    /// <para>Expected outcome: The state with every such unit ashore, whether or not its move is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that sent the plan.</param>
    /// <param name="sent">The plan.</param>
    private static MatchState ElectronUnloading(GameMap map, MatchState state, SeatId seat, OrderSet sent)
    {
        HashSet<UnitId> leaving = [.. sent.Moves.Where(move => map.Hexes.ContainsKey(move.To) && state.Units.Any(unit => unit.Id == move.Unit && unit.Owner == Owner.Of(seat))).Select(move => move.Unit)];
        return state with { Units = [.. state.Units.Select(unit => leaving.Contains(unit.Id) ? unit with { Carrier = null } : unit)] };
    }
}
