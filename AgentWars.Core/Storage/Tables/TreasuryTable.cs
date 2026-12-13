using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_s_treasury</c> table, which holds each seat's credits.</summary>
/// <remarks>
/// <para>Purpose: Stores the credits of every seat.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> after the seats.</para>
/// <para>Expected outcome: One row for each seat.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a row of an unknown seat.</para>
/// </remarks>
internal sealed class TreasuryTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_s_treasury</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_s_treasury";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_s_treasury (
          player_id TEXT PRIMARY KEY,
          credits INTEGER NOT NULL DEFAULT 0 CHECK (credits >= 0)
        )
        """;

    /// <summary>Writes a row for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the credits.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each seat.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The credits are negative.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO res_s_treasury (player_id, credits) VALUES ($1, $2)", 2);
        foreach (MatchSeat seat in state.Seats)
        {
            insert.Run(StoredText.Of(seat.Id), seat.Credits);
        }
    }

    /// <summary>Reads the credits into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each seat's credits.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with credits.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        foreach ((Seats.SeatId seat, int credits) in reader.Query("SELECT player_id, credits FROM res_s_treasury", row => (StoredText.ParseSeat(RowReader.Text(row, 0)), row.GetInt32(1))))
        {
            state = state.WithSeat(seat, own => own with { Credits = credits });
        }

        return state;
    }
}
