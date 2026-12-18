using AgentWars.Core.Maps;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Tables;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Support;

/// <summary>Makes a match file of format version 8 from the committed sample script.</summary>
/// <remarks>
/// <para>Purpose: The sample holds what the build before format 9 wrote, as readable SQL with invented values, so the upgrade is tested against a file that today's code did not make.</para>
/// <para>When to use: By the storage tests of the upgrade and of the old frames.</para>
/// <para>Expected outcome: A closed file with the stored match ID of all ones, on the Caribbean map, at turn 1, with two seats and the rows of the hexes filled from the map.</para>
/// <para>Exceptions: <see cref="FileNotFoundException"/> when the sample is not copied to the test output.</para>
/// </remarks>
public static class FormatEightSample
{
    /// <summary>The match ID that the sample stores.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test tell the sample's file from a copy that got a new ID.</para>
    /// <para>When to use: By tests that compare IDs.</para>
    /// <para>Expected outcome: Thirty-two ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchId = "11111111111111111111111111111111";

    /// <summary>Reads the text of the committed sample script.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look inside the script.</para>
    /// <para>When to use: By <see cref="Create"/> and by the test of the stored payloads.</para>
    /// <para>Expected outcome: The whole script.</para>
    /// <para>Exceptions: <see cref="FileNotFoundException"/>.</para>
    /// </remarks>
    public static string Script() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Storage", "Samples", "format-8.sql"));

    /// <summary>Writes the sample as a match file.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the script and fills the hexes, the one table that the script leaves out.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A closed file with no journal.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> when the script does not run.</para>
    /// </remarks>
    /// <param name="folder">The folder, which exists.</param>
    /// <param name="name">The file name.</param>
    public static string Create(string folder, string name = "format-8.sqlite")
    {
        string path = Path.Combine(folder, name);
        GameMap map = StoredStates.Map("caribbean");
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWriteCreate));
        connection.Open();
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA foreign_keys=OFF";
            command.ExecuteNonQuery();
            command.CommandText = Script();
            command.ExecuteNonQuery();
        }

        using SqliteTransaction transaction = connection.BeginTransaction();
        HexesTable.Write(new RowWriter(connection, transaction), map);
        transaction.Commit();
        return path;
    }
}
