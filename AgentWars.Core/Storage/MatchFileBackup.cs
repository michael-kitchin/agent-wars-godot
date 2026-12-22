using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Copies an open match file through its own connection and cleans up what a copy leaves.</summary>
/// <remarks>
/// <para>Purpose: Keeps the copy code out of the writer loop's class, and keeps the player's chosen target path out of every log line and exception message, because a folder name can hold a person's name.</para>
/// <para>When to use: By <see cref="MatchDatabase"/> on its writer loop, for a saved copy and for an automatic save.</para>
/// <para>Expected outcome: A copy is made at a partial name and moved over the target, so a reader never sees half a file.</para>
/// <para>Exceptions: None escape. A failure comes back as a <see cref="MatchStorageException"/> whose message holds no target path.</para>
/// </remarks>
internal static class MatchFileBackup
{
    /// <summary>Copies the file from a connection.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the copy at a partial name and moves it over the target.</para>
    /// <para>When to use: On the loop that owns the connection.</para>
    /// <para>Expected outcome: Null on success. A failure deletes only the partial file and leaves an older target as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The connection of the open match file.</param>
    /// <param name="target">The path of the copy. It is never logged and never put in a message.</param>
    public static MatchStorageException? Copy(SqliteConnection source, string target)
    {
        string partial = $"{target}.{Guid.NewGuid():N}.partial";
        try
        {
            using (var destination = new SqliteConnection(MatchFile.ConnectionString(partial, SqliteOpenMode.ReadWriteCreate)))
            {
                destination.Open();
                source.BackupDatabase(destination);
            }

            File.Move(partial, target, overwrite: true);
            GameLog.Info("Saved a copy of the match file");
            return null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The exception's text can quote the target, so only its type is logged and kept.
            var failure = new MatchStorageException($"Could not save a copy of the match file ({exception.GetType().Name}).");
            GameLog.Error(failure, "Could not copy the match file to its target ({0})", exception.GetType().Name);
            DeleteQuietly(partial);
            return failure;
        }
    }

    /// <summary>Deletes a file that this code made, and ignores a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Cleans up a partial copy or an unfinished file.</para>
    /// <para>When to use: Only for a file that this code created.</para>
    /// <para>Expected outcome: The file is gone, or left if it cannot be deleted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path to delete.</param>
    public static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Error(new MatchStorageException("An unfinished file could not be deleted."), "Could not delete an unfinished file ({0})", exception.GetType().Name);
        }
    }
}
