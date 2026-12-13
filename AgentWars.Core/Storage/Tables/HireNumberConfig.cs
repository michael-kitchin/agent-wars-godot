using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config keys of the hire numbers.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>hire_next_numbers</c>, the next hire number of each seat, and <c>hire_order_numbers</c>, the number of each hire order in list order. The table's own ID is not the seat's number.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>. <see cref="HireOrdersTable"/> reads the second key itself, because this group would run before the orders exist.</para>
/// <para>Expected outcome: Each seat's <see cref="MatchSeat.NextHireNumber"/> and each order's number come back.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON.</para>
/// </remarks>
internal sealed class HireNumberConfig : IConfigGroup
{
    private const string NextKey = "hire_next_numbers";

    private const string OrderKey = "hire_order_numbers";

    /// <summary>Lists the keys of the hire numbers.</summary>
    /// <remarks><para>Purpose: Writes the numbers by seat, with sorted keys.</para><para>When to use: By <see cref="GameConfigTable"/>.</para><para>Expected outcome: Two keys.</para><para>Exceptions: None.</para></remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var next = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var orders = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        foreach (MatchSeat seat in state.Seats)
        {
            next[StoredText.Of(seat.Id)] = seat.NextHireNumber;
            orders[StoredText.Of(seat.Id)] = [.. (seat.HireOrders.IsDefault ? [] : seat.HireOrders).Select(order => order.Number)];
        }

        yield return new(NextKey, StoredJson.Write(next));
        yield return new(OrderKey, StoredJson.Write(orders));
    }

    /// <summary>Reads the next numbers into the seats.</summary>
    /// <remarks><para>Purpose: Rebuilds <see cref="MatchSeat.NextHireNumber"/>.</para><para>When to use: By <see cref="GameConfigTable"/>.</para><para>Expected outcome: The state with its next numbers.</para><para>Exceptions: <see cref="MatchStorageException"/>.</para></remarks>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        foreach ((string seat, int number) in StoredJson.Read<Dictionary<string, int>>(ConfigValues.Require(values, NextKey)))
        {
            state = state.WithSeat(StoredText.ParseSeat(seat), own => own with { NextHireNumber = number });
        }

        return state;
    }

    /// <summary>Reads the number of each hire order, by seat.</summary>
    /// <remarks><para>Purpose: Lets the hire orders table number its orders.</para><para>When to use: By <see cref="HireOrdersTable"/>.</para><para>Expected outcome: A list of numbers for each seat.</para><para>Exceptions: <see cref="MatchStorageException"/> for a missing key or unreadable JSON.</para></remarks>
    /// <param name="reader">The reader on the file.</param>
    internal static Dictionary<SeatId, ImmutableArray<int>> ReadOrderNumbers(RowReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<string> rows = reader.Query($"SELECT value FROM game_config WHERE key = '{OrderKey}'", row => RowReader.Text(row, 0));
        if (rows.Count == 0)
        {
            throw new MatchStorageException($"The match file has no '{OrderKey}' setting.");
        }

        return StoredJson.Read<Dictionary<string, ImmutableArray<int>>>(rows[0]).ToDictionary(pair => StoredText.ParseSeat(pair.Key), pair => pair.Value);
    }
}
