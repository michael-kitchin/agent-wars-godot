using AgentWars.Core.Logging;
using AgentWars.Core.Storage.Tables;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Decides where a match file is opened, and makes a copy of one that lies elsewhere.</summary>
/// <remarks>
/// <para>Purpose: A match is written to its file as it goes, so a file from outside the matches folder is never written to. A copy becomes the match's own file, with its own ID.</para>
/// <para>When to use: Before a match is loaded from a path that a player gave.</para>
/// <para>Expected outcome: The path to open. A file with the extension <c>.agentwars</c> is always copied. Any other file that lies directly in the matches folder is opened where it is. A file elsewhere is copied there, with its journal when it has one, checked, given a new match file name and a new match ID. An original is never opened for writing, because SQLite would undo an unfinished write inside it. A file that exists is never overwritten. No message or log line holds the path that was given.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> with a <see cref="MatchStorageException.Problem"/> for a file with a problem, and without one when the folder cannot be made or the disk fails.</para>
/// </remarks>
public static class MatchFileCopy
{
    /// <summary>What SQLite adds to the file's name for its journal.</summary>
    private const string JournalSuffix = "-journal";

    /// <summary>The extension of a saved copy, which the Electron game uses too.</summary>
    /// <remarks>
    /// <para>Purpose: A file with it is a copy that a player made or got, so it is never written to, wherever it lies.</para>
    /// <para>When to use: By <see cref="Prepare"/>.</para>
    /// <para>Expected outcome: A text that starts with a dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SavedCopyExtension = ".agentwars";

    /// <summary>Gives the path of the file to open for a match that a player chose.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one rule for in-place opens and copies.</para>
    /// <para>When to use: Before <see cref="MatchDatabase.OpenAsync"/>.</para>
    /// <para>Expected outcome: The given path for a file directly in the matches folder whose extension is not <c>.agentwars</c>, and the path of a checked copy otherwise.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> as the class describes, and <see cref="OperationCanceledException"/> when cancelled, with no copy left behind.</para>
    /// </remarks>
    /// <param name="path">The path the player chose.</param>
    /// <param name="matchesFolder">The folder that holds the matches this program writes.</param>
    /// <param name="cancellationToken">Cancels the preparation.</param>
    public static Task<string> PrepareAsync(string path, string matchesFolder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(matchesFolder);
        GameLog.Debug("Preparing a match file to load");
        return Task.Run(() => Prepare(path, matchesFolder, cancellationToken), cancellationToken);
    }

    /// <summary>Copies a file together with its journal.</summary>
    /// <remarks>
    /// <para>Purpose: A file left by a program that stopped needs its journal to be read right.</para>
    /// <para>When to use: By the preparation and by the inspector's recovery copy.</para>
    /// <para>Expected outcome: The target holds the bytes of the source, and a journal beside it when the source had one. Both can be written and deleted, also when the source is marked as read-only. A target that exists is not overwritten.</para>
    /// <para>Exceptions: <see cref="IOException"/> and <see cref="UnauthorizedAccessException"/> from the file system.</para>
    /// </remarks>
    /// <param name="source">The file to copy.</param>
    /// <param name="target">The new file.</param>
    internal static void CopyWithJournal(string source, string target)
    {
        CopyWritable(source, target);
        if (File.Exists(source + JournalSuffix))
        {
            CopyWritable(source + JournalSuffix, target + JournalSuffix);
        }
    }

    /// <summary>Copies one file and makes the copy writable.</summary>
    /// <remarks>
    /// <para>Purpose: A copy keeps the read-only mark of its source, such as a file from a backup. SQLite could then not write it, and Windows not delete it.</para>
    /// <para>When to use: By <see cref="CopyWithJournal"/>.</para>
    /// <para>Expected outcome: The copy has no read-only mark. The source keeps its own.</para>
    /// <para>Exceptions: As for <see cref="CopyWithJournal"/>.</para>
    /// </remarks>
    /// <param name="source">The file to copy.</param>
    /// <param name="target">The new file.</param>
    private static void CopyWritable(string source, string target)
    {
        File.Copy(source, target, overwrite: false);
        FileAttributes attributes = File.GetAttributes(target);
        if (attributes.HasFlag(FileAttributes.ReadOnly))
        {
            File.SetAttributes(target, attributes & ~FileAttributes.ReadOnly);
        }
    }

    /// <summary>Does the work of <see cref="PrepareAsync"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Copies to an unfinished name first, so that a load that stops leaves no half copy under a real name.</para>
    /// <para>When to use: On a worker thread.</para>
    /// <para>Expected outcome: The path to open.</para>
    /// <para>Exceptions: As for <see cref="PrepareAsync"/>.</para>
    /// </remarks>
    private static string Prepare(string path, string matchesFolder, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw MatchFileChecks.Failure(MatchFileProblem.Missing);
        }

        if (LiesDirectlyIn(path, matchesFolder) && !path.EndsWith(SavedCopyExtension, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        MatchFileChecks.CheckFirstBytes(path);
        Probe(path);
        cancellationToken.ThrowIfCancellationRequested();
        string partial = Path.Combine(matchesFolder, $"{Guid.NewGuid():N}.partial");
        try
        {
            Directory.CreateDirectory(matchesFolder);
            CopyWithJournal(path, partial);
            Guid matchId = Guid.NewGuid();
            using (MatchFile copy = MatchFile.OpenWrite(partial))
            {
                cancellationToken.ThrowIfCancellationRequested();
                copy.InTransaction(transaction => GameConfigTable.SetMatchId(new RowWriter(copy.Connection, transaction), matchId));
            }

            string target = Path.Combine(matchesFolder, MatchFileSettings.FileName(TimeProvider.System.GetUtcNow(), matchId));
            File.Move(partial, target, overwrite: false);
            GameLog.Info("Copied a match file into the matches folder");
            return target;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // The exception is not chained or logged whole, because its text names a path.
            var failure = new MatchStorageException("The match file could not be copied into the matches folder.");
            GameLog.Error(failure, "Could not copy a match file into the matches folder ({0})", exception.GetType().Name);
            throw failure;
        }
        finally
        {
            DeleteQuietly(partial);
            DeleteQuietly(partial + JournalSuffix);
        }
    }

    /// <summary>Says whether a file lies directly in a folder.</summary>
    /// <remarks>
    /// <para>Purpose: Such a file is one of this program's own matches and goes on in place. A file in a subfolder is not.</para>
    /// <para>When to use: Before anything is copied.</para>
    /// <para>Expected outcome: Compares full paths, and the case of letters only where the system tells them apart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool LiesDirectlyIn(string path, string folder)
    {
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string? parent = Path.GetDirectoryName(Path.GetFullPath(path));
        return parent is not null && string.Equals(
            Path.TrimEndingDirectorySeparator(parent),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)),
            comparison);
    }

    /// <summary>Opens a file for reading once, before it is copied.</summary>
    /// <remarks>
    /// <para>Purpose: A file that another program is writing to must not be copied in the middle of a write.</para>
    /// <para>When to use: After the check of the first bytes.</para>
    /// <para>Expected outcome: Returns when the file can be read, or when a journal only needs to be undone.</para>
    /// <para>Exceptions: A storage exception with the problem of the file.</para>
    /// </remarks>
    private static void Probe(string path)
    {
        try
        {
            using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master LIMIT 1";
            command.ExecuteScalar();
        }
        catch (SqliteException exception) when (MatchFileChecks.NeedsRecovery(exception))
        {
            // A journal beside the file is the leftover of a program that stopped, and copying both files is right.
            GameLog.Debug("A match file to load needs recovery, so it is copied with its journal");
        }
        catch (SqliteException exception)
        {
            throw MatchFileChecks.FromSqlite(exception);
        }
    }

    /// <summary>Deletes an unfinished copy.</summary>
    /// <remarks>
    /// <para>Purpose: The cleanup must not hide why the copy failed.</para>
    /// <para>When to use: At the end of every copy.</para>
    /// <para>Expected outcome: The file is gone, or it stays and the log says so without its path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Debug("Could not delete an unfinished copy of a match file ({0})", exception.GetType().Name);
        }
    }
}
