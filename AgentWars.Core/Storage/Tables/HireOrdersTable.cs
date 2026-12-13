using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_s_hire_orders</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores each seat's pending hires. The orders are inserted by seat, then in list order, and <c>created_turn</c> is the state's turn. The number of an order comes from <c>hire_order_numbers</c>, because the table's own ID is not the seat's number.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after <see cref="GameConfigTable"/>.</para>
/// <para>Expected outcome: One row for each order. A raise has no neutral unit, and a rehire has one and a count of one.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> when the numbers do not match the rows.</para>
/// </remarks>
internal sealed class HireOrdersTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_s_hire_orders</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_s_hire_orders";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_s_hire_orders (
          id INTEGER PRIMARY KEY AUTOINCREMENT,
          player_id TEXT NOT NULL,
          kind TEXT NOT NULL CHECK (kind IN ('raise', 'rehire')),
          h3_index TEXT NOT NULL,
          unit_type TEXT NOT NULL CHECK (unit_type IN ('infantry', 'armor', 'naval', 'air')),
          unit_count INTEGER NOT NULL CHECK (unit_count BETWEEN 1 AND 99),
          neutral_unit_id TEXT,
          created_turn INTEGER NOT NULL,
          reserved_credits INTEGER NOT NULL DEFAULT 0 CHECK (reserved_credits >= 0),
          CHECK (
            (kind = 'raise' AND neutral_unit_id IS NULL)
            OR (kind = 'rehire' AND neutral_unit_id IS NOT NULL AND unit_count = 1)
          )
        )
        """;

    /// <summary>Writes a row for each hire order.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the hires.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each order.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">An order breaks a check.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert(
            "INSERT INTO res_s_hire_orders (player_id, kind, h3_index, unit_type, unit_count, neutral_unit_id, created_turn, reserved_credits) VALUES ($1, $2, $3, $4, $5, $6, $7, $8)", 8);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (HireOrder order in seat.HireOrders.IsDefault ? [] : seat.HireOrders)
            {
                insert.Run(
                    StoredText.Of(seat.Id), StoredText.Of(order.Kind), StoredText.Of(order.Cell), StoredText.Of(order.Type), order.Count,
                    order.NeutralUnit is { } neutral ? StoredText.Of(neutral) : null, state.TurnNumber, order.ReservedCredits);
            }
        }
    }

    /// <summary>Reads the hire orders into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="MatchSeat.HireOrders"/> in list order.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its hire orders.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        Dictionary<SeatId, ImmutableArray<int>> numbers = HireNumberConfig.ReadOrderNumbers(reader);
        List<(SeatId Seat, HireKind Kind, string Cell, UnitType Type, int Count, string? Neutral, int Reserved)> rows = reader.Query(
            "SELECT player_id, kind, h3_index, unit_type, unit_count, neutral_unit_id, reserved_credits FROM res_s_hire_orders ORDER BY id",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), StoredText.ParseHireKind(RowReader.Text(row, 1)), RowReader.Text(row, 2),
                StoredText.ParseUnitType(RowReader.Text(row, 3)), row.GetInt32(4), RowReader.OptionalText(row, 5), row.GetInt32(6)));
        foreach (IGrouping<SeatId, (SeatId Seat, HireKind Kind, string Cell, UnitType Type, int Count, string? Neutral, int Reserved)> group in rows.GroupBy(row => row.Seat))
        {
            ImmutableArray<int> own = numbers.GetValueOrDefault(group.Key);
            if (own.IsDefault || own.Length != group.Count())
            {
                throw new MatchStorageException($"The match file has {group.Count()} hire orders for {StoredText.Of(group.Key)}, which does not match their numbers.");
            }

            ImmutableArray<HireOrder> orders = [.. group.Select((row, index) => new HireOrder(
                own[index], row.Kind, StoredText.ParseCell(row.Cell), row.Type, row.Count, row.Reserved, row.Neutral is { } neutral ? StoredText.ParseUnit(neutral) : null))];
            state = state.WithSeat(group.Key, seat => seat with { HireOrders = orders });
        }

        return state;
    }
}
