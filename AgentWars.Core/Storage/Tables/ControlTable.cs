using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>res_s_control</c> table, which holds who controls each hex.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="MatchState.Control"/>. A hex that is not in it has no row, and <see cref="Owner.Neutral"/> is a row with <c>neutral</c>. The two stay apart.</para>
/// <para>When to use: In <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: One row for each entry.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
/// </remarks>
internal sealed class ControlTable : IMatchTable
{
    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>res_s_control</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "res_s_control";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS res_s_control (
          h3_index TEXT PRIMARY KEY,
          controller_player_id TEXT
        )
        """;

    /// <summary>Writes a row for each controlled hex.</summary>
    /// <remarks>
    /// <para>Purpose: Stores who holds what.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each entry.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO res_s_control (h3_index, controller_player_id) VALUES ($1, $2)", 2);
        foreach (KeyValuePair<HexCell, Owner> pair in state.Control)
        {
            insert.Run(StoredText.Of(pair.Key), StoredText.Of(pair.Value));
        }
    }

    /// <summary>Reads the control into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="MatchState.Control"/>.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with control.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ImmutableSortedDictionary<HexCell, Owner> control = reader
            .Query("SELECT h3_index, controller_player_id FROM res_s_control", row => KeyValuePair.Create(StoredText.ParseCell(RowReader.Text(row, 0)), StoredText.ParseOwner(RowReader.Text(row, 1))))
            .ToImmutableSortedDictionary();
        return state with { Control = control };
    }
}
