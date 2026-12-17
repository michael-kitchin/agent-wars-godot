using AgentWars.Core.Logging;
using AgentWars.Core.Storage.Tables;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Decides where a match file is opened, and makes a copy of one that lies elsewhere.</summary>
/// <remarks>
/// <para>Purpose: A match is written to its file as it goes, so a file from outside the matches folder is never written to. A copy becomes the match's own file, with its own ID.</para>
/// <para>When to use: Before a match is loaded from a path that a player gave.</para>
/// <para>Expected outcome: The path to open. A file that lies directly in the matches folder is opened where it is. Any other file is copied there, with its journal when it has one, checked, given a new match file name and a new match ID. An original is never opened for writing, because SQLite would undo an unfinished write inside it. A file that exists is never overwritten. No message or log line holds the path that was given.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> with a <see cref="MatchStorageException.Problem"/> for a file with a problem, and without one when the folder cannot be made or the disk fails.</para>
/// </remarks>
public static class MatchFileCopy
{
    private const string JournalSuffix = "-journal";

    /// <summary>Gives the path of the file to open for a match that a player chose.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one rule for in-place opens and copies.</para>
    /// <para>When to use: Before <see cref="MatchDatabase.OpenAsync"/>.</para>
    /// <para>Expected outcome: The given path for a file directly in the matches folder, and the path of a checked copy otherwise.</para>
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
    /// <para>Expected outcome: The target holds the bytes of the source, and a journal beside it when the source had one. A target that exists is not overwritten.</para>
    /// <para>Exceptions: <see cref="IOException"/> and <see cref="UnauthorizedAccessException"/> from the file system.</para>
    /// </remarks>
    /// <param name="source">The file to copy.</param>
    /// <param name="target">The new file.</param>
    internal static void CopyWithJournal(string source, string target)
    {
        File.Copy(source, target, overwrite: false);
        if (File.Exists(source + JournalSuffix))
        {
            File.Copy(source + JournalSuffix, target + JournalSuffix, overwrite: false);
        }
    }

    private static string Prepare(string path, string matchesFolder, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw MatchFileChecks.Failure(MatchFileProblem.Missing);
        }

        if (LiesDirectlyIn(path, matchesFolder))
        {
            return path;
        }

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

    private static bool LiesDirectlyIn(string path, string folder)
    {
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string? parent = Path.GetDirectoryName(Path.GetFullPath(path));
        return parent is not null && string.Equals(
            Path.TrimEndingDirectorySeparator(parent),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)),
            comparison);
    }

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
