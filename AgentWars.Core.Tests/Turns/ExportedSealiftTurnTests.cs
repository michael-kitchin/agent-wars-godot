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
/// <para>Expected outcome: The kept moves, the cargo after the AI plans, every table at the end of the turn and Neutral's standing orders equal the reference's.</para>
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
            MatchState after = StrategicTurn.Resolve(ExportedTurnTables.WithUnitCounters(replay), map, kept, new SeededRandomSources()).State;
            foreach ((string field, string[] got, string[] expected) in ExportedTurnTables.Tables(replay, after, wanted))
            {
                if (!got.SequenceEqual(expected, StringComparer.Ordinal))
                {
                    differences.Add($"turn {number}: {field}: only the port {string.Join("; ", got.Except(expected, StringComparer.Ordinal).Take(3))}, only the reference {string.Join("; ", expected.Except(got, StringComparer.Ordinal).Take(3))}");
                }
            }

            HashSet<string> neutral = [.. entry.Answer.GetProperty("before").GetProperty("units").EnumerateArray().Where(row => row[1].GetString() == "neutral").Select(row => row[0].GetString() ?? string.Empty)];
            string[] standing = [.. after.StandingOrders.Values.Where(order => order.Owner == Owner.Neutral).Select(order => $"{order.Unit} {order.Type.ToString().ToLowerInvariant()} {order.Target?.ToString() ?? "-"} {(order.AvoidsEnemies ? 1 : 0)} {(order.EngagesEnRoute ? 1 : 0)}").Order(StringComparer.Ordinal)];
            string[] wantedStanding = [.. wanted.GetProperty("standing").EnumerateArray().Where(row => neutral.Contains(row[0].GetString() ?? string.Empty))
                .Select(row => $"{row[0].GetString()} {row[1].GetString()} {row[2].GetString() ?? "-"} {row[3].GetInt32()} {row[4].GetInt32()}").Order(StringComparer.Ordinal)];
            if (!standing.SequenceEqual(wantedStanding, StringComparer.Ordinal))
            {
                differences.Add($"turn {number}: Neutral's orders: only the port {string.Join("; ", standing.Except(wantedStanding).Take(2))}, only the reference {string.Join("; ", wantedStanding.Except(standing).Take(2))}");
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }
}
