using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>turn_state</c> table, which holds the turn number and phase.</summary>
/// <remarks>
/// <para>Purpose: Stores where the match is. An ended match is stored as <c>planning</c> with <c>game_over</c> in <c>game_config</c>, and the result group reads it back as ended.</para>
/// <para>When to use: In <see cref="MatchTables.All"/> before <see cref="GameConfigTable"/>, so the result group has the last word on the phase.</para>
/// <para>Expected outcome: One row.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a file with no row.</para>
/// </remarks>
internal sealed class TurnStateTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>turn_state</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "turn_state";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns and checks.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS turn_state (
          id INTEGER PRIMARY KEY CHECK (id = 1),
          phase TEXT NOT NULL CHECK (phase IN ('planning', 'resolution')),
          turn_number INTEGER NOT NULL
        )
        """;

    /// <summary>Writes the one row.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the turn and phase.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO turn_state (id, phase, turn_number) VALUES (1, $1, $2)", 2);
        insert.Run(StoredText.Of(state.Phase == MatchPhase.Ended ? MatchPhase.Planning : state.Phase), state.TurnNumber);
    }

    /// <summary>Reads the turn and phase.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the turn and phase.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with its turn and phase.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">There is no row.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<(MatchPhase Phase, int Turn)> rows = reader.Query("SELECT phase, turn_number FROM turn_state", row => (StoredText.ParsePhase(RowReader.Text(row, 0)), row.GetInt32(1)));
        return rows.Count == 1 ? state with { Phase = rows[0].Phase, TurnNumber = rows[0].Turn } : throw new MatchStorageException("The match file has no turn state.");
    }
}
