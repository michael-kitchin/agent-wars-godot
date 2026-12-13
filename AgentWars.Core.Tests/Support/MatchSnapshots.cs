using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Support;

/// <summary>Writes a match state as the rows that the reference's exports hold.</summary>
/// <remarks>
/// <para>Purpose: Lets a test compare a state with an exported one field by field, and report the first field and row that differ.</para>
/// <para>When to use: In the whole-turn parity tests.</para>
/// <para>Expected outcome: The same text for the same facts on both sides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchSnapshots
{
    /// <summary>The fields in the order they are compared.</summary>
    /// <remarks>
    /// <para>Purpose: The first difference found is the most useful one, because later ones usually follow from it.</para>
    /// <para>When to use: In <see cref="FirstDifference"/>.</para>
    /// <para>Expected outcome: The names of the exported fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Fields = ["units", "control", "queues", "progress", "fortified", "fortifiedCells", "credits", "hexIntel", "unitIntel", "standingOrders"];

    /// <summary>Finds the first field and row where a state differs from an exported one.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a difference as text, or null when the state agrees.</para>
    /// <para>When to use: After each turn of an exported match.</para>
    /// <para>Expected outcome: Null, or the field, the row number and the two rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="names">The exported names of the seats, in seat order.</param>
    /// <param name="expected">The exported snapshot.</param>
    public static string? FirstDifference(MatchState state, string[] names, JsonElement expected)
    {
        foreach (string field in Fields)
        {
            string[] got = Rows(state, names, field);
            string[] wanted = WantedRows(expected, field);
            for (int index = 0; index < Math.Max(got.Length, wanted.Length); index++)
            {
                string left = index < got.Length ? got[index] : "(none)";
                string right = index < wanted.Length ? wanted[index] : "(none)";
                if (!string.Equals(left, right, StringComparison.Ordinal))
                {
                    return $"{field} row {index} of {got.Length} (expected {wanted.Length}): got {left} but the reference has {right}";
                }
            }
        }

        return state.TurnNumber == expected.GetProperty("turn").GetInt32() ? null : $"turn: got {state.TurnNumber}";
    }

    /// <summary>Names an owner as the export does.</summary>
    /// <remarks>
    /// <para>Purpose: Seats are named by the export and Neutral is <c>neutral</c>.</para>
    /// <para>When to use: By the row writers.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="names">The exported seat names.</param>
    /// <param name="owner">The owner.</param>
    public static string NameOf(MatchState state, string[] names, Owner owner) =>
        owner.Seat is { } seat ? names[state.Seats.ToList().FindIndex(candidate => candidate.Id == seat)] : "neutral";

    /// <summary>Writes the rows of one field of a state.</summary>
    /// <remarks>
    /// <para>Purpose: Each row is one text, sorted in ordinal order unless the export keeps queue order.</para>
    /// <para>When to use: By <see cref="FirstDifference"/>.</para>
    /// <para>Expected outcome: The rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="names">The exported seat names.</param>
    /// <param name="field">The field.</param>
    private static string[] Rows(MatchState state, string[] names, string field)
    {
        IEnumerable<string> rows = field switch
        {
            "units" => state.Units.Select(unit => $"{unit.Id}|{NameOf(state, names, unit.Owner)}|{unit.Cell}|{unit.DisplayOrder}|{unit.FormedTurn}|{(unit.IsMercenary ? 1 : 0)}"),
            "control" => state.Control.Select(pair => $"{pair.Key}|{NameOf(state, names, pair.Value)}"),
            "queues" => state.Production.SelectMany(pair => pair.Value.Queue.Select(entry => $"{pair.Key}|{BuildRules.ItemName(entry.Item)}|{entry.Count}")),
            "progress" => state.Production.Where(pair => pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null).Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{(pair.Value.KeepBuilding is null ? 0 : 1)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}"),
            "fortified" => state.FortifiedCells.Select(pair => $"{pair.Key}|{pair.Value.Count}"),
            "fortifiedCells" => state.FortifiedCells.Values.SelectMany(cells => cells).Select(cell => cell.ToString()),
            "credits" => state.Seats.Select((seat, index) => $"{names[index]}|{seat.Credits}").Where(row => !row.EndsWith("|0", StringComparison.Ordinal)),
            "hexIntel" => state.Seats.SelectMany((seat, index) => seat.Intel.Hexes.Select(pair => $"{names[index]}|{pair.Key}|{(pair.Value.IsVisible ? "visible" : "stale")}|{pair.Value.LastSeenTurn}")),
            "unitIntel" => state.Seats.SelectMany((seat, index) => seat.Intel.Units.Select(pair => $"{names[index]}|{pair.Key}|{pair.Value.Cell}|{(pair.Value.IsCurrent ? "current" : "stale")}|{pair.Value.LastSeenTurn}|{pair.Value.StaleUntilTurn}")),
            _ => state.StandingOrders.Values.Select(order => Order(state, names, order)),
        };
        return [.. rows.Order(StringComparer.Ordinal)];
    }

    /// <summary>Writes one standing order.</summary>
    /// <remarks>
    /// <para>Purpose: The row holds what the export reads from its standing order table. Only a march keeps its avoid flag in the comparison.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="names">The exported seat names.</param>
    /// <param name="order">The order.</param>
    private static string Order(MatchState state, string[] names, StandingOrder order) =>
        string.Create(CultureInfo.InvariantCulture, $"{NameOf(state, names, order.Owner)}|{order.Unit}|{Snake(order.Type.ToString())}|{Snake(order.Status.ToString())}|{order.CreatedTurn}|{order.Origin}|{order.Target?.ToString() ?? order.TargetUnit?.ToString() ?? "-"}|{string.Join(',', order.Waypoints)}|{(order.Type == StandingOrderType.March ? (order.AvoidsEnemies ? "true" : "false") : "any")}|{order.WaypointIndex}|{order.TurnsRemaining}|{order.NextMove?.ToString() ?? "-"}");

    /// <summary>Writes the rows of one field of an exported snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the exported rows the same shape as <see cref="Rows"/>.</para>
    /// <para>When to use: By <see cref="FirstDifference"/>.</para>
    /// <para>Expected outcome: The rows, sorted the same way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The exported snapshot.</param>
    /// <param name="field">The field.</param>
    private static string[] WantedRows(JsonElement expected, string field)
    {
        JsonElement table = expected.GetProperty(field);
        IEnumerable<string> rows = field switch
        {
            "units" or "control" or "queues" or "credits" or "hexIntel" or "unitIntel" or "fortified" => table.EnumerateArray().Select(row => string.Join('|', row.EnumerateArray().Select(Text))),
            "progress" => table.EnumerateArray().Select(row => $"{Text(row[0])}|{Text(row[1])}|{Text(row[2])}|{(row[2].GetInt32() == 1 ? Text(row[3]) : "-")}"),
            "fortifiedCells" => table.EnumerateArray().Select(Text),
            _ => table.EnumerateArray().Select(WantedOrder),
        };
        return [.. (field == "credits" ? rows.Where(row => !row.EndsWith("|0", StringComparison.Ordinal)) : rows).Order(StringComparer.Ordinal)];
    }

    /// <summary>Writes one exported standing order.</summary>
    /// <remarks>
    /// <para>Purpose: The same row as <see cref="Order"/>.</para>
    /// <para>When to use: By <see cref="WantedRows"/>.</para>
    /// <para>Expected outcome: The row. A missing count of turns is zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The exported order.</param>
    private static string WantedOrder(JsonElement order) =>
        $"{Text(order.GetProperty("owner"))}|{Text(order.GetProperty("unit"))}|{Text(order.GetProperty("type"))}|{Text(order.GetProperty("status"))}|{Text(order.GetProperty("created"))}|{Text(order.GetProperty("origin"))}|{(order.GetProperty("target").ValueKind == JsonValueKind.Null ? "-" : Text(order.GetProperty("target")))}|{string.Join(',', order.GetProperty("waypoints").EnumerateArray().Select(Text))}|{(order.GetProperty("avoidEnemies").ValueKind == JsonValueKind.Null ? "any" : Text(order.GetProperty("avoidEnemies")))}|{Text(order.GetProperty("waypointIndex"))}|{(order.GetProperty("turnsRemaining").ValueKind == JsonValueKind.Null ? "0" : Text(order.GetProperty("turnsRemaining")))}|{(order.GetProperty("nextMove").ValueKind == JsonValueKind.Null ? "-" : Text(order.GetProperty("nextMove")))}";

    /// <summary>Reads a JSON value as text.</summary>
    /// <remarks>
    /// <para>Purpose: Strings, numbers and booleans all become the text the row writers use.</para>
    /// <para>When to use: By the exported row writers.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    private static string Text(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString() ?? string.Empty,
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null => "-",
        _ => value.GetRawText(),
    };

    /// <summary>Turns a name such as <c>EnRoute</c> into <c>en_route</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The export writes types and states in snake case.</para>
    /// <para>When to use: By <see cref="Order"/>.</para>
    /// <para>Expected outcome: The snake case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    private static string Snake(string name) =>
        string.Concat(name.Select((letter, index) => index > 0 && char.IsUpper(letter) ? "_" + char.ToLowerInvariant(letter) : char.ToLowerInvariant(letter).ToString()));
}
