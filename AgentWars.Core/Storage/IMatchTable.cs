using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage;

/// <summary>One table of a match file, with its SQL, its write and its read.</summary>
/// <remarks>
/// <para>Contract: Each table holds one part of <see cref="MatchState"/>. It is registered by one line in <c>MatchTables.All</c>, so later work adds a file and a line.</para>
/// <para>Contract: <see cref="Write"/> adds the table's rows after the old ones were deleted. <see cref="Read"/> takes the state built so far and returns it with the table's part added, so the list order is the read order.</para>
/// <para>Contract: A write must store every member of its part, and a read must rebuild it. The missing-state test fails for a member that is not stored.</para>
/// <para>When to use: Implement it once for each table.</para>
/// <para>Expected outcome: A state that was written and read again is equal.</para>
/// <para>Exceptions: Implementations throw <see cref="Microsoft.Data.Sqlite.SqliteException"/> for a database failure, which the file turns into a <see cref="MatchStorageException"/>, and <see cref="MatchStorageException"/> for a value they cannot read.</para>
/// </remarks>
internal interface IMatchTable
{
    /// <summary>Gets the name of the table.</summary>
    /// <remarks>
    /// <para>Contract: The name in <see cref="CreateSql"/>.</para>
    /// <para>When to use: By <see cref="DeleteSql"/>.</para>
    /// <para>Expected outcome: A frozen name from the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    string Name { get; }

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Contract: The reference's SQL, with the same names, columns, defaults and checks.</para>
    /// <para>When to use: Once, when a file is created.</para>
    /// <para>Expected outcome: One statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    string CreateSql { get; }

    /// <summary>Gets the statement that deletes the rows that a write replaces.</summary>
    /// <remarks>
    /// <para>Contract: Deletes every row unless the table keeps fixed rows.</para>
    /// <para>When to use: Before each write.</para>
    /// <para>Expected outcome: One statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    string DeleteSql => "DELETE FROM " + Name;

    /// <summary>Writes the rows of the state.</summary>
    /// <remarks>
    /// <para>Contract: Runs after the delete, inside the file's transaction.</para>
    /// <para>When to use: Once for each stored turn, in list order.</para>
    /// <para>Expected outcome: The table holds exactly the state's rows.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    void Write(RowWriter writer, GameMap map, MatchState state);

    /// <summary>Adds the table's part to a state.</summary>
    /// <remarks>
    /// <para>Contract: Returns the given state with this table's part set. Never changes another table's part.</para>
    /// <para>When to use: Once for each file that is read, in list order.</para>
    /// <para>Expected outcome: The state, with one more part.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    MatchState Read(RowReader reader, GameMap map, MatchState state);
}
