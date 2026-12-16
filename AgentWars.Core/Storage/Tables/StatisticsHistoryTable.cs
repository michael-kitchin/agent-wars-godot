using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The table of the side statistics, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: Writes the statistics that the host records, so the charts can read them from a match file. Each record is one row, keyed by its kind, turn and the seats it names.</para>
/// <para>When to use: Registered in <see cref="MatchTables"/>.</para>
/// <para>Expected outcome: A write and a read give the same history.</para>
/// <para>Exceptions: A storage exception when a file cannot be written or read.</para>
/// </remarks>
internal sealed class StatisticsHistoryTable : IMatchTable
{
    /// <summary>The kind of a row that holds one side's statistics for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the rows of side statistics apart from the rows of hexes taken in the one table.</para>
    /// <para>When to use: When a side row is written, and when the read groups the rows by kind.</para>
    /// <para>Expected outcome: The text side, which the table's check constraint allows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Side = "side";

    /// <summary>The kind of a row that holds the hexes one seat took from another in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the rows of hexes taken apart from the rows of side statistics in the one table.</para>
    /// <para>When to use: When a capture row is written, and when the read groups the rows by kind.</para>
    /// <para>Expected outcome: The text taken, which the table's check constraint allows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Taken = "taken";

    /// <summary>The name of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table in the file.</para>
    /// <para>When to use: By the writer and the reader.</para>
    /// <para>Expected outcome: statistics_history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "statistics_history";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the table in a new file.</para>
    /// <para>When to use: When a file is created.</para>
    /// <para>Expected outcome: One statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS statistics_history (
          kind TEXT NOT NULL CHECK (kind IN ('side', 'taken')),
          turn_number INTEGER NOT NULL,
          key_a TEXT NOT NULL,
          key_b TEXT NOT NULL,
          record_json TEXT NOT NULL,
          PRIMARY KEY (kind, turn_number, key_a, key_b)
        )
        """;

    /// <summary>Writes the statistics of a state.</summary>
    /// <remarks>
    /// <para>Purpose: Stores each record as a row.</para>
    /// <para>When to use: When a match is written.</para>
    /// <para>Expected outcome: One row for each record.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="writer">The row writer.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO statistics_history (kind, turn_number, key_a, key_b, record_json) VALUES ($1, $2, $3, $4, $5)", 5);
        foreach (SideStatistics entry in state.Statistics.Sides)
        {
            insert.Run(Side, entry.TurnNumber, StoredText.Of(entry.Seat), string.Empty, StoredJson.Write(entry));
        }

        foreach (HexesTaken entry in state.Statistics.Taken)
        {
            insert.Run(Taken, entry.TurnNumber, StoredText.Of(entry.By), StoredText.Of(entry.From), StoredJson.Write(entry));
        }
    }

    /// <summary>Reads the statistics into a state.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the stored records back.</para>
    /// <para>When to use: When a match is read.</para>
    /// <para>Expected outcome: The state with its statistics, sorted.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="reader">The row reader.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state so far.</param>
    /// <returns>The state with the statistics.</returns>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        ILookup<string, string> rows = reader.Query("SELECT kind, record_json FROM statistics_history", row => (Kind: RowReader.Text(row, 0), Json: RowReader.Text(row, 1))).ToLookup(row => row.Kind, row => row.Json, StringComparer.Ordinal);
        return state with
        {
            Statistics = new StatisticsHistory
            {
                Sides = [.. rows[Side].Select(StoredJson.Read<SideStatistics>)],
                Taken = [.. rows[Taken].Select(StoredJson.Read<HexesTaken>)],
            }.Sorted(),
        };
    }
}
