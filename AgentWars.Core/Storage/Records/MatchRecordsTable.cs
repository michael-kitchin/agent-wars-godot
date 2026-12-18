using System.Globalization;
using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage.Records;

/// <summary>The append-only table of the recorder.</summary>
/// <remarks>
/// <para>Purpose: Holds the events and frames of every step of a match, which <see cref="MatchTables.Replace"/> never clears.</para>
/// <para>When to use: <see cref="MatchTables.Initialize"/> creates it, and the writer appends the records of each step to it inside the step's transaction.</para>
/// <para>Expected outcome: A step's events, then its frame, are appended in order, or nothing is.</para>
/// <para>Exceptions: <see cref="SqliteException"/> for a failed write, which the caller turns into a <see cref="MatchStorageException"/>.</para>
/// </remarks>
internal static class MatchRecordsTable
{
    /// <summary>The statements that create the table and its index.</summary>
    /// <remarks>
    /// <para>Purpose: The layout of the file's records.</para>
    /// <para>When to use: When the tables of a new file are made.</para>
    /// <para>Expected outcome: The table, then the index on the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> CreateSql { get; } =
    [
        """
        CREATE TABLE IF NOT EXISTS match_records (
          sequence INTEGER PRIMARY KEY AUTOINCREMENT,
          step_key TEXT NOT NULL,
          kind TEXT NOT NULL CHECK (kind IN ('frame', 'event')),
          record_type TEXT NOT NULL,
          record_version INTEGER NOT NULL,
          scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
          turn_number INTEGER NOT NULL,
          battle_id TEXT NOT NULL DEFAULT '',
          beat_number INTEGER NOT NULL DEFAULT 0,
          seat_id TEXT,
          payload BLOB NOT NULL
        )
        """,
        "CREATE INDEX IF NOT EXISTS match_records_step ON match_records (turn_number, battle_id, beat_number)",
    ];

    /// <summary>The type of a frame record.</summary>
    /// <remarks>
    /// <para>Purpose: Names the record that holds a state.</para>
    /// <para>When to use: When frames are written or found.</para>
    /// <para>Expected outcome: <c>frame</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FrameType = "frame";

    /// <summary>The type that stands in for an event whose payload cannot be written.</summary>
    /// <remarks>
    /// <para>Purpose: A payload with no JSON form must not block the file.</para>
    /// <para>When to use: By the writer when it catches a failed payload.</para>
    /// <para>Expected outcome: <c>record_failed</c>, with the lost type as its payload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FailedType = "record_failed";

    /// <summary>Appends a step's events and frame.</summary>
    /// <remarks>
    /// <para>Purpose: The recorder's part of a step's transaction.</para>
    /// <para>When to use: After the state tables were replaced in the same transaction.</para>
    /// <para>Expected outcome: The events in order, then the frame when the step asks for one.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> for a failed write.</para>
    /// </remarks>
    /// <param name="connection">The file's connection.</param>
    /// <param name="transaction">The step's transaction.</param>
    /// <param name="step">The step.</param>
    public static void Append(SqliteConnection connection, SqliteTransaction transaction, MatchStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        foreach (MatchRecord record in step.Records)
        {
            (string type, byte[] payload) = Pack(record);
            Insert(connection, transaction, record.Step, "event", type, record.Seat?.ToString(), payload);
        }

        if (step.WithFrame)
        {
            Insert(connection, transaction, StepKey.Of(step.State), "frame", FrameType, null, RecordPayload.Compress(StateFrames.Read(connection, transaction)));
        }
    }

    /// <summary>Packs the payload of an event.</summary>
    /// <remarks>
    /// <para>Purpose: One event that cannot be written must not cost the whole step.</para>
    /// <para>When to use: For each event of a step.</para>
    /// <para>Expected outcome: The type and the bytes, or a failed record that names the lost type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (string Type, byte[] Payload) Pack(MatchRecord record)
    {
        try
        {
            return (record.Type, RecordPayload.Pack(record.Payload));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The exception's text can quote the payload, so only its type is logged.
            GameLog.Error(new MatchStorageException("A record could not be written."), "The {0} record of turn {1} has no JSON form ({2}), so only its type is kept", record.Type, record.Step.Turn, exception.GetType().Name);
            return (FailedType, RecordPayload.Pack(new FailedRecord(record.Type)));
        }
    }

    /// <summary>Adds one row.</summary>
    /// <remarks>
    /// <para>Purpose: Frames and events go into the same table and differ only in their kind.</para>
    /// <para>When to use: Inside the transaction that writes the state.</para>
    /// <para>Expected outcome: One row more at the end of the table.</para>
    /// <para>Exceptions: An SQLite exception, which undoes the whole step.</para>
    /// </remarks>
    private static void Insert(SqliteConnection connection, SqliteTransaction transaction, StepKey key, string kind, string type, string? seat, byte[] payload)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO match_records (step_key, kind, record_type, record_version, scope, turn_number, battle_id, beat_number, seat_id, payload) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)";
        command.Parameters.AddWithValue("$1", key.ToString());
        command.Parameters.AddWithValue("$2", kind);
        command.Parameters.AddWithValue("$3", type);
        command.Parameters.AddWithValue("$4", RecordPayload.Version);
        command.Parameters.AddWithValue("$5", key.Battle is null ? "strategic" : "tactical");
        command.Parameters.AddWithValue("$6", key.Turn);
        command.Parameters.AddWithValue("$7", key.Battle?.Value ?? string.Empty);
        command.Parameters.AddWithValue("$8", key.Beat);
        command.Parameters.AddWithValue("$9", (object?)seat ?? DBNull.Value);
        command.Parameters.AddWithValue("$10", payload);
        command.ExecuteNonQuery();
        GameLog.Trace("Appended a {0} of {1}", kind, key.ToString());
    }

    /// <summary>The payload of a record that could not be written.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the type of the lost record in the file.</para>
    /// <para>When to use: Written by the table in place of the lost payload.</para>
    /// <para>Expected outcome: The type name only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="LostType">The lost record's type.</param>
    public sealed record FailedRecord(string LostType);
}
