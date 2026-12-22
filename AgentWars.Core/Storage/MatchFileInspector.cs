using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Reads the header of a match file without a map and without changing the file.</summary>
/// <remarks>
/// <para>Purpose: Tells a player what a file holds, and which problem it has, before a match is loaded from it.</para>
/// <para>When to use: Before a load, to choose the map and to show the seats.</para>
/// <para>Expected outcome: The header, or a <see cref="MatchStorageException"/> whose <see cref="MatchStorageException.Problem"/> is the first check that failed: missing, in use, not a match file, other version, no match, unknown map. A file whose contents cannot be read is damaged. A failure of the disk has no problem. No message, log line or exception holds the path that was given. The original is never opened for writing, so an unfinished write in its journal stays as it was.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/>.</para>
/// </remarks>
public static class MatchFileInspector
{
    /// <summary>Reads the header of a file.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the shared checks and reads the facts of the header.</para>
    /// <para>When to use: Before <see cref="MatchFileCopy.PrepareAsync"/> and a load.</para>
    /// <para>Expected outcome: The header.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> as the class describes.</para>
    /// </remarks>
    /// <param name="path">The path of the match file.</param>
    public static MatchFileHeader Inspect(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        GameLog.Debug("Inspecting a match file");
        if (!File.Exists(path))
        {
            throw MatchFileChecks.Failure(MatchFileProblem.Missing);
        }

        MatchFileChecks.CheckFirstBytes(path);

        try
        {
            using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
            connection.Open();
            return Read(connection);
        }
        catch (Exception exception) when (exception is SqliteException or MatchStorageException && MatchFileChecks.NeedsRecovery(exception))
        {
            // The file of a program that stopped has a journal that only a writer can undo, so the header is read from a copy of both files.
            return InspectRecovered(path);
        }
        catch (SqliteException exception)
        {
            throw MatchFileChecks.FromSqlite(exception);
        }
    }

    /// <summary>Reads the header of a file that has an unfinished write.</summary>
    /// <remarks>
    /// <para>Purpose: Only a writer can undo the journal, and the original must not be changed.</para>
    /// <para>When to use: When a read-only connection was refused.</para>
    /// <para>Expected outcome: The header as of the last finished write. The temporary copy is deleted.</para>
    /// <para>Exceptions: A storage exception.</para>
    /// </remarks>
    private static MatchFileHeader InspectRecovered(string path)
    {
        string folder = Path.Combine(Path.GetTempPath(), "agent-wars-inspect", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            string copy = Path.Combine(folder, "inspected.sqlite");
            MatchFileCopy.CopyWithJournal(path, copy);
            using MatchFile file = MatchFile.OpenWrite(copy);
            return Read(file.Connection);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The exception is not chained or logged whole, because its text names the path that was given.
            var failure = new MatchStorageException("The match file could not be copied to be inspected.");
            GameLog.Error(failure, "Could not copy a match file to inspect it ({0})", exception.GetType().Name);
            throw failure;
        }
        finally
        {
            DeleteFolderQuietly(folder);
        }
    }

    /// <summary>Reads the header from an open file.</summary>
    /// <remarks>
    /// <para>Purpose: Serves the file itself and a recovered copy.</para>
    /// <para>When to use: By both ways to inspect.</para>
    /// <para>Expected outcome: The map, the turn, the end and the seats.</para>
    /// <para>Exceptions: A storage exception with the problem of the file.</para>
    /// </remarks>
    private static MatchFileHeader Read(SqliteConnection connection)
    {
        string mapId = MatchFileChecks.Check(connection, null, MatchFileSettings.OldestUpgradable);
        try
        {
            var reader = new RowReader(connection);
            List<int> turns = reader.Query("SELECT turn_number FROM turn_state", row => row.GetInt32(0));
            bool finished = reader.Query("SELECT 1 FROM game_config WHERE key = 'game_over'", row => row.GetInt32(0)).Count > 0;
            List<MatchFileSeat> seats = reader.Query(
                "SELECT seat_id, kind, side_code, nickname, model_id, out_turn, was_human FROM seats ORDER BY seat_order",
                row => new MatchFileSeat(
                    StoredText.ParseSeat(RowReader.Text(row, 0)),
                    StoredText.ParseSeatKind(RowReader.Text(row, 1)),
                    SideCode.TryParse(RowReader.Text(row, 2), out SideCode code) ? code : throw new MatchStorageException("A side code is wrong."),
                    RowReader.OptionalText(row, 3),
                    RowReader.OptionalText(row, 4),
                    row.IsDBNull(5),
                    row.GetInt32(6) != 0));
            return turns.Count == 1 && seats.Count > 0
                ? new MatchFileHeader(mapId, turns[0], finished, [.. seats])
                : throw MatchFileChecks.Failure(MatchFileProblem.Damaged, "It holds no turn or no seat.");
        }
        catch (SqliteException exception)
        {
            throw MatchFileChecks.FromSqlite(exception);
        }
        catch (MatchStorageException exception) when (exception.Problem is null)
        {
            throw MatchFileChecks.Failure(MatchFileProblem.Damaged, null, exception);
        }
        catch (Exception exception) when (exception is InvalidCastException or FormatException or OverflowException)
        {
            throw MatchFileChecks.Failure(MatchFileProblem.Damaged, null, exception);
        }
    }

    /// <summary>Deletes the temporary folder of an inspection.</summary>
    /// <remarks>
    /// <para>Purpose: The cleanup must not hide the result.</para>
    /// <para>When to use: At the end of <see cref="InspectRecovered"/>.</para>
    /// <para>Expected outcome: The folder is gone, or it stays and the log says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void DeleteFolderQuietly(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Debug("Could not delete a temporary folder of an inspection ({0})", exception.GetType().Name);
        }
    }
}
