using System.Globalization;
using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage;

/// <summary>Turns a match file of an older format that is still accepted into the current one.</summary>
/// <remarks>
/// <para>Purpose: Keeps the matches that were saved before the options of several humans and the stand-in marks, before step losses, before service records and before damaged sub-units. They add columns and no row.</para>
/// <para>When to use: By <see cref="MatchFile.OpenWrite"/>, after the lock is held and the file's kind, version and map are checked.</para>
/// <para>Expected outcome: A file of version 8 to 11 gets the columns it lacks and the current version in one transaction, so a failure leaves its old version and columns. A file of the current version is not changed. No row changes, and the new columns hold their defaults.</para>
/// <para>Exceptions: <see cref="SqliteException"/>, which the caller turns into a <see cref="MatchStorageException"/>.</para>
/// </remarks>
internal static class MatchFileUpgrade
{
    /// <summary>The statements that take version 8 to version 9, with the same column definitions as the tables of a new file.</summary>
    /// <remarks>
    /// <para>Purpose: An upgraded file and a new one must have the same columns.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: Three <c>ALTER TABLE</c> statements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] FromVersion8 =
    [
        "ALTER TABLE seats ADD COLUMN stand_in INTEGER NOT NULL DEFAULT 0 CHECK (stand_in IN (0, 1))",
        "ALTER TABLE side_messages ADD COLUMN from_stand_in INTEGER NOT NULL DEFAULT 0 CHECK (from_stand_in IN (0, 1))",
        "ALTER TABLE side_messages ADD COLUMN to_stand_in INTEGER NOT NULL DEFAULT 0 CHECK (to_stand_in IN (0, 1))",
    ];

    /// <summary>The statements that take version 9 to version 10.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the steps that each unit has lost, which are 0 for every unit of an older file.</para>
    /// <para>When to use: By <see cref="Apply"/>, after <see cref="FromVersion8"/> for a file of version 8.</para>
    /// <para>Expected outcome: One <c>ALTER TABLE</c> statement, with the column definition of a new file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] FromVersion9 =
    [
        "ALTER TABLE units ADD COLUMN steps_lost INTEGER NOT NULL DEFAULT 0 CHECK (steps_lost >= 0)",
    ];

    /// <summary>The statements that take version 10 to version 11.</summary>
    /// <remarks>
    /// <para>Purpose: Version 11 keeps service records, and a file with no row for them reads as one with no records.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: No statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] FromVersion10 = [];

    /// <summary>The statements that take version 11 to version 12.</summary>
    /// <remarks>
    /// <para>Purpose: Version 12 keeps the steps that battle sub-units have lost. The value is inside the battle's JSON and reads as 0 when it is missing, so an older file needs no change but its version.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: No statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] FromVersion11 = [];

    /// <summary>Upgrades the file of an open connection when it needs it.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the whole upgrade as one transaction.</para>
    /// <para>When to use: Once, when a file is opened for writing.</para>
    /// <para>Expected outcome: The file is at the current version. A failure rolls back, so the file keeps its old version and its old columns.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> when a statement fails.</para>
    /// </remarks>
    /// <param name="connection">The open connection, which holds the exclusive lock.</param>
    public static void Apply(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        long version = Version(connection);
        if (version < MatchFileSettings.OldestUpgradable || version >= MatchFileSettings.FormatVersion)
        {
            return;
        }

        GameLog.Info("Upgrading a match file of format version {0}", version);
        using SqliteTransaction transaction = connection.BeginTransaction();
        string[][] steps = [FromVersion8, FromVersion9, FromVersion10, FromVersion11];
        foreach (string statement in steps.Skip((int)(version - MatchFileSettings.OldestUpgradable)).SelectMany(step => step))
        {
            Run(connection, transaction, statement);
        }

        Run(connection, transaction, string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version={MatchFileSettings.FormatVersion}"));
        transaction.Commit();
    }

    /// <summary>Reads the format version of the file.</summary>
    /// <remarks>
    /// <para>Purpose: Says which statements the file needs.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: <see cref="SqliteException"/>.</para>
    /// </remarks>
    /// <param name="connection">The open connection.</param>
    private static long Version(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Runs one statement inside the upgrade's transaction.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="Apply"/> short.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The statement ran.</para>
    /// <para>Exceptions: <see cref="SqliteException"/>.</para>
    /// </remarks>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The transaction.</param>
    /// <param name="sql">The statement.</param>
    private static void Run(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
