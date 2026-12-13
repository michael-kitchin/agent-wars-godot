using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays the turns that the reference exported for its commander matches.</summary>
/// <remarks>
/// <para>Purpose: Shows that the port ends each turn in the reference's tables, with the reference's dice, from the commanders' complete orders.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every turn of the four matches ends as the reference ended it, apart from what operations change afterwards.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedAiTurnTests
{
    /// <summary>Plays all 50 exported turns.</summary>
    /// <remarks>
    /// <para>Purpose: Compares units, control, rubble, fortifications, infrastructure, queues, progress, credits, hire orders, knockouts and the turn number, and every draw with its purpose.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No difference. Cargo, standing orders, the positions of units that an operation unloads, intel and the commander's own tables are left out, because operations change them after the turn, and they are compared once operations are ported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        int turns = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            for (int index = 1; index < match.Steps.Length; index++)
            {
                ExportedAiStep step = match.Steps[index];
                if (step.Kind != "turn")
                {
                    continue;
                }

                turns++;
                ExportedAiStep gather = match.Steps[index - 1];
                Assert.Equal("gather", gather.Kind);
                differences.AddRange(Play(map, start, names, step, gather));
            }
        }

        Assert.Equal(50, turns);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(8)));
    }

    /// <summary>Plays one exported turn and lists what differs.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state before the turn, merges the complete orders of each AI seat with the standing orders of Neutral and the human seats, resolves the turn and compares.</para>
    /// <para>When to use: By <see cref="EveryExportedTurnEndsAsInTheReference"/>.</para>
    /// <para>Expected outcome: The differences of tables and draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="step">The turn step.</param>
    /// <param name="gather">The step that holds the orders.</param>
    private static List<string> Play(GameMap map, MatchState start, string[] names, ExportedAiStep step, ExportedAiStep gather)
    {
        string label = $"{step.Match} turn {step.Json.GetProperty("turn").GetInt32()}";
        MatchState state = AiStates.Build(map, start, names, step.Before);
        Dictionary<SeatId, OrderSet> humans = [];
        UnitMove[] humanMoves = [.. gather.Json.GetProperty("humanMoves").EnumerateArray().Select(row => new UnitMove(CombatStates.Id(row[0]), HexCell.Parse(row[1].GetString() ?? string.Empty)))];
        if (humanMoves.Length > 0)
        {
            humans[state.Seats.First(seat => seat.Kind == SeatKind.Human).Id] = new OrderSet { Moves = [.. humanMoves] };
        }

        (MatchState merged, List<(Owner Owner, OrderSet Orders)> sets) = OrderMerge.Merge(map, NeutralTransports.Prepare(map, state), humans);
        foreach (JsonElement row in gather.Json.GetProperty("orders").EnumerateArray())
        {
            Owner owner = CombatStates.OwnerOf(merged, names, row[0].GetString());
            int place = sets.FindIndex(candidate => candidate.Owner == owner);
            sets[place] = (owner, AiOrderSets.SetOf(row[1]));
        }

        List<SeatHireOrder> hires = HiresInOrder(merged, names, step.Before);
        var random = new RememberingRandomSources(new SeededRandomSources());
        MatchState after = StrategicTurn.ResolveMerged(merged, map, sets, new HashSet<HexCell>(), random, hires).State;
        List<string> differences = AiComparison.Differences(label, map, after, names, step.After, AiComparison.TurnTables);
        differences.AddRange(DrawDifferences(label, random, step.Json.GetProperty("draws")));
        return differences;
    }

    /// <summary>Lists the hire orders in the order the reference stored them.</summary>
    /// <remarks>
    /// <para>Purpose: Hires are filled in the order of their stored rows across seats, which the seats' own lists do not show.</para>
    /// <para>When to use: Before resolving a turn.</para>
    /// <para>Expected outcome: One entry for each row of the hire table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with its hire orders.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="tables">The tables before the turn.</param>
    private static List<SeatHireOrder> HiresInOrder(MatchState state, string[] names, AiTables tables)
    {
        int[] taken = new int[names.Length];
        List<SeatHireOrder> placed = [];
        foreach (JsonElement row in tables.Of("res_s_hire_orders"))
        {
            int seat = Array.IndexOf(names, AiStates.Text(row, "player_id"));
            placed.Add(new SeatHireOrder(state.Seats[seat].Id, state.Seats[seat].HireOrders[taken[seat]++]));
        }

        return placed;
    }

    /// <summary>Compares the random streams of a turn with the exported draws.</summary>
    /// <remarks>
    /// <para>Purpose: A turn must open the same streams, in the same order and with the same seeds, and draw the same values. A stream that draws nothing is left out of both sides, because the reference opens a mercenary stream for a hire that never rolls, and the port does not.</para>
    /// <para>When to use: After resolving a turn.</para>
    /// <para>Expected outcome: One text for each difference, none when every draw was used once with its purpose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The match and turn.</param>
    /// <param name="random">The streams that the turn opened.</param>
    /// <param name="draws">The exported draws.</param>
    private static List<string> DrawDifferences(string label, RememberingRandomSources random, JsonElement draws)
    {
        string Purpose(RandomPurpose purpose) => char.ToLowerInvariant(purpose.ToString()[0]) + purpose.ToString()[1..];
        string[] got = [.. random.Streams.Where(row => row.Values.Count > 0).Select(row => $"{Purpose(row.Stream.Purpose)}|{row.Stream.Seed}|{string.Join(',', row.Values.Select(value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}")];
        string[] wanted = [.. draws.EnumerateArray().Where(row => row[2].GetArrayLength() > 0).Select(row => $"{row[0].GetString()}|{row[1].GetRawText()}|{string.Join(',', row[2].EnumerateArray().Select(value => value.GetDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}")];
        return got.SequenceEqual(wanted, StringComparer.Ordinal) ? [] : [$"{label}: draws: the port opened {got.Length} streams and the reference {wanted.Length}; only the port [{string.Join("; ", got.Except(wanted).Take(2).Select(Short))}], only the reference [{string.Join("; ", wanted.Except(got).Take(2).Select(Short))}]"];
    }

    /// <summary>Shortens a long text for a message.</summary>
    /// <remarks>
    /// <para>Purpose: A stream of draws can run to thousands of characters.</para>
    /// <para>When to use: In the text of a difference.</para>
    /// <para>Expected outcome: The first 80 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static string Short(string text) => text.Length <= 80 ? text : text[..80];
}
