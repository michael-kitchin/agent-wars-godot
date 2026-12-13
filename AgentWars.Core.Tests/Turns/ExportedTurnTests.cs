using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Compares whole turns exported from the running reference with the port.</summary>
/// <remarks>
/// <para>Purpose: Plays each of the 60 exported turns through the public entry with each seat's orders as given, and compares the whole state after the turn: units with their origin, cargo, control, rubble and the infrastructure left in hexes with rubble, fortified cells, queues, progress, credits and knockouts.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: No difference. The turns include 136 mercenaries that desert, 38 of them carriers with cargo.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTurnTests
{
    /// <summary>Plays every exported turn and compares the state after it.</summary>
    /// <remarks>
    /// <para>Purpose: The whole turn from the orders to the next turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference on any of the 60 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        IReadOnlyList<ReplayCase> cases = ReplayCases.Exported();
        Assert.Equal(60, cases.Count);
        foreach (ReplayCase replay in cases)
        {
            Dictionary<SeatId, OrderSet> orders = replay.Orders.Where(row => row.Owner.Seat is not null).ToDictionary(row => row.Owner.Seat ?? default, row => row.Orders);
            MatchState after = StrategicTurn.Resolve(WithUnitCounters(replay), replay.Map, orders, new SeededRandomSources()).State;
            JsonElement wanted = replay.Result.GetProperty("after");
            foreach ((string field, string[] got, string[] expected) in Tables(replay, after, wanted))
            {
                for (int index = 0; index < Math.Max(got.Length, expected.Length); index++)
                {
                    string left = index < got.Length ? got[index] : "(none)";
                    string right = index < expected.Length ? expected[index] : "(none)";
                    if (!string.Equals(left, right, StringComparison.Ordinal))
                    {
                        differences.Add($"{replay.Label}: {field} row {index} of {got.Length} (expected {expected.Length}): got {left} but the reference has {right}. Only the port: {string.Join("; ", got.Except(expected, StringComparer.Ordinal))}. Only the reference: {string.Join("; ", expected.Except(got, StringComparer.Ordinal))}");
                        break;
                    }
                }
            }

            if (after.TurnNumber != wanted.GetProperty("turn").GetInt32())
            {
                differences.Add($"{replay.Label}: turn {after.TurnNumber}");
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }

    /// <summary>Gives the state the unit counters that the export does not hold.</summary>
    /// <remarks>
    /// <para>Purpose: The reference numbers a new unit from a stored counter that never goes down, so a seat whose last unit of a kind died still counts on. The export lists only the living units. For each seat and kind, the counter is set to one below the lowest number among the units formed this turn, when that is higher than the living units give. Every other row stays compared in full, so a wrong number of new units, a wrong place or a wrong order still shows.</para>
    /// <para>When to use: Before each case is played.</para>
    /// <para>Expected outcome: The case's state with the counters raised where the export hid them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    private static MatchState WithUnitCounters(ReplayCase replay)
    {
        int formedTurn = replay.State.TurnNumber + 1;
        string[] names = replay.Names;
        List<(string Name, UnitId Id, int Display)> formed =
        [
            .. replay.Result.GetProperty("after").GetProperty("units").EnumerateArray()
                .Where(row => row[4].GetInt32() == formedTurn)
                .Select(row => (row[1].GetString() ?? string.Empty, UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit"), row[3].GetInt32())),
        ];
        return replay.State with
        {
            Seats =
            [
                .. replay.State.Seats.Select((seat, index) =>
                {
                    MatchSeat raised = seat;
                    foreach (IGrouping<UnitType, (string Name, UnitId Id, int Display)> group in formed.Where(row => row.Name == names[index]).GroupBy(row => row.Id.Type))
                    {
                        UnitSequence last = raised.Sequences.GetValueOrDefault(group.Key);
                        raised = raised with { Sequences = raised.Sequences.SetItem(group.Key, new UnitSequence(Math.Max(last.LastOrdinal, group.Min(row => row.Id.Ordinal) - 1), Math.Max(last.LastDisplayOrder, group.Min(row => row.Display) - 1))) };
                    }

                    return raised;
                }),
            ],
        };
    }

    /// <summary>Lists the rows of each table of the state, as the port has them and as the reference has them.</summary>
    /// <remarks>
    /// <para>Purpose: Both sides are written in the reference's text and sorted in ordinal order.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: One entry for each table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    /// <param name="after">The state the port reached.</param>
    /// <param name="wanted">The reference's state.</param>
    private static IEnumerable<(string Field, string[] Got, string[] Wanted)> Tables(ReplayCase replay, MatchState after, JsonElement wanted)
    {
        string[] names = replay.Names;
        string Name(Owner owner) => MatchSnapshots.NameOf(after, names, owner);
        string Cell(HexCell? cell) => cell?.ToString() ?? "-";
        string[] Rows(string field) => [.. wanted.GetProperty(field).EnumerateArray().Select(row => row.ValueKind == JsonValueKind.Array ? string.Join('|', row.EnumerateArray().Select(Text)) : Text(row)).Order(StringComparer.Ordinal)];
        string[] Sorted(IEnumerable<string> rows) => [.. rows.Order(StringComparer.Ordinal)];
        yield return ("units", Sorted(after.Units.Select(unit => $"{unit.Id}|{Name(unit.Owner)}|{unit.Cell}|{unit.DisplayOrder}|{unit.FormedTurn}|{(unit.IsMercenary ? 1 : 0)}|{Cell(unit.Origin.StrategicCell)}|{Cell(unit.Origin.TacticalCell)}")), Rows("units"));
        yield return ("cargo", Sorted(after.Units.Where(unit => unit.Carrier is not null).Select(unit => $"{unit.Id}|{unit.Carrier}")), Rows("cargo"));
        yield return ("control", Sorted(after.Control.Select(pair => $"{pair.Key}|{Name(pair.Value)}")), Rows("control"));
        yield return ("rubble", Sorted(after.Rubble.Select(pair => $"{pair.Key}|{Flag(pair.Value.IsUrban)}|{Flag(pair.Value.IsAirport)}|{Flag(pair.Value.IsSeaport)}")), Rows("rubble"));
        yield return ("damaged", Sorted(after.Rubble.Keys.Select(cell => replay.Map.Profile.Resolutions.StrategicParentOf(cell)).Distinct().Select(hex => $"{hex}|{after.Infrastructure.GetValueOrDefault(hex).UrbanCells}|{after.Infrastructure.GetValueOrDefault(hex).Airports}|{after.Infrastructure.GetValueOrDefault(hex).Seaports}")), Rows("damaged"));
        yield return ("fortified", Sorted(after.FortifiedCells.Values.SelectMany(cells => cells).Select(cell => cell.ToString())), Rows("fortified"));
        yield return ("queues", Sorted(after.Production.SelectMany(pair => pair.Value.Queue.Select(entry => $"{pair.Key}|{BuildRules.ItemName(entry.Item)}|{entry.Count}"))), Rows("queues"));
        yield return ("progress", Sorted(after.Production.Where(pair => pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null).Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{(pair.Value.KeepBuilding is null ? 0 : 1)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}")), Sorted(wanted.GetProperty("progress").EnumerateArray().Select(row => $"{Text(row[0])}|{Text(row[1])}|{Text(row[2])}|{(row[2].GetInt32() == 1 ? Text(row[3]) : "-")}")));
        yield return ("credits", Sorted(after.Seats.Select((seat, index) => $"{names[index]}|{seat.Credits}").Where(row => !row.EndsWith("|0", StringComparison.Ordinal))), [.. Rows("credits").Where(row => !row.EndsWith("|0", StringComparison.Ordinal))]);
        yield return ("out", Sorted(after.Seats.Select((seat, index) => (seat, index)).Where(pair => pair.seat.Knockout is not null).Select(pair => names[pair.index])), [.. wanted.GetProperty("out").EnumerateArray().Select(row => row.ValueKind == JsonValueKind.Array ? Text(row[0]) : Text(row)).Order(StringComparer.Ordinal)]);
    }

    /// <summary>Gives a flag as the reference writes it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes 1 or 0.</para>
    /// <para>When to use: By <see cref="Tables"/>.</para>
    /// <para>Expected outcome: "1" or "0".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The flag.</param>
    private static string Flag(bool value) => value ? "1" : "0";

    /// <summary>Gives the text of a JSON value as the snapshot rows write it.</summary>
    /// <remarks>
    /// <para>Purpose: Strings without quotes, a missing value as a dash.</para>
    /// <para>When to use: By <see cref="Tables"/>.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    private static string Text(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString() ?? string.Empty,
        JsonValueKind.True => "1",
        JsonValueKind.False => "0",
        JsonValueKind.Null => "-",
        _ => value.GetRawText().ToString(CultureInfo.InvariantCulture),
    };
}
