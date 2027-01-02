using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Timelines;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Storage.Records;

/// <summary>Reads the steps, events and frames that a match file holds.</summary>
/// <remarks>
/// <para>Purpose: Lets a viewer, a test or a later replay read what the recorder wrote, without the live session.</para>
/// <para>When to use: On a file that is closed, or on a copy that <see cref="MatchDatabase.SaveCopyAsync"/> made.</para>
/// <para>Expected outcome: The steps in the order they were written, the events of each step and the last frame of a step.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a file that cannot be read. Its messages hold no path.</para>
/// </remarks>
public sealed class MatchRecordReader : IDisposable
{
    /// <summary>The read-only connection to the file.</summary>
    private readonly SqliteConnection _connection;

    /// <summary>Whether <see cref="Dispose"/> closes the connection.</summary>
    private readonly bool _ownsConnection;

    /// <summary>The steps once they were read, or null for a reader that lists them on first use.</summary>
    private ImmutableArray<StepKey>? _steps;

    /// <summary>Keeps the open connection and, for an opened file, its steps.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Open"/> makes a reader that owns its connection, and <see cref="Over"/> one that borrows it.</para>
    /// <para>When to use: By those two.</para>
    /// <para>Expected outcome: A reader that closes the connection only when it owns it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchRecordReader(SqliteConnection connection, ImmutableArray<StepKey>? steps, bool ownsConnection)
    {
        _connection = connection;
        _steps = steps;
        _ownsConnection = ownsConnection;
    }

    /// <summary>The steps in the order they were first written.</summary>
    /// <remarks>
    /// <para>Purpose: The list a viewer walks.</para>
    /// <para>When to use: After <see cref="Open"/>.</para>
    /// <para>Expected outcome: Each key once. A step has events, a frame or both. A reader made by <see cref="Over"/> lists them on first use, so a replay that never asks does not pay for it.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a step key that does not read.</para>
    /// </remarks>
    public ImmutableArray<StepKey> Steps => _steps ??= ReadSteps(_connection);

    /// <summary>Opens a match file for reading.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the record table, not the state tables.</para>
    /// <para>When to use: Once per file.</para>
    /// <para>Expected outcome: A reader that the caller disposes.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the file cannot be opened or holds no records table.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    public static MatchRecordReader Open(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        GameLog.Debug("Opening the records of a match file");
        var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        try
        {
            connection.Open();
            return new MatchRecordReader(connection, ReadSteps(connection), ownsConnection: true);
        }
        catch (SqliteException exception)
        {
            // The message can quote the path, so only the type is logged.
            GameLog.Error(exception, "The records of a match file could not be read");
            connection.Dispose();
            throw new MatchStorageException("The match file has no records that can be read.", exception);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>Reads the records through a connection that the caller owns.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the writer's loop read the records of the open match file without a second connection, which the lock forbids.</para>
    /// <para>When to use: Only by <see cref="MatchDatabase.ReadRecordsAsync"/>, on the writer's loop.</para>
    /// <para>Expected outcome: A reader whose <see cref="Dispose"/> leaves the connection open. It is meant for <see cref="StrategicTurns"/>, <see cref="EventsOf"/>, <see cref="Payload"/> and <see cref="FrameAt"/>, and lists <see cref="Steps"/> only when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="connection">The open connection, which must stay open while the reader is used.</param>
    internal static MatchRecordReader Over(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        return new MatchRecordReader(connection, null, ownsConnection: false);
    }

    /// <summary>Lists the turns that have a frame and no battle, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: The turns that a replay can step through, which are the strategic ones with a state to show.</para>
    /// <para>When to use: When a replay opens.</para>
    /// <para>Expected outcome: Each turn once, in ascending order. A step inside a battle and a turn with no frame are left out.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a step key that does not read.</para>
    /// </remarks>
    public ImmutableArray<int> StrategicTurns()
    {
        GameLog.Trace("Listing the strategic turns that have a frame");
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT step_key FROM match_records WHERE kind = 'frame'";
        using SqliteDataReader reader = command.ExecuteReader();
        SortedSet<int> turns = [];
        while (reader.Read())
        {
            StepKey key = StepKey.TryParse(reader.GetString(0)) ?? throw new MatchStorageException("A record in the match file has a step key that does not read.");
            if (key.Battle is null)
            {
                turns.Add(key.Turn);
            }
        }

        return [.. turns];
    }

    /// <summary>Lists the step keys that hold a frame of one battle, in beat order.</summary>
    /// <remarks>
    /// <para>Purpose: The beats that a replay of a battle can step through, which are the ones with a state to show.</para>
    /// <para>When to use: When a beat replay opens, and for each beat it shows.</para>
    /// <para>Expected outcome: Each key once, with the lowest beat first. Frames of another battle and of strategic steps are left out. A beat that left no frame of its own is missing from the list.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a step key that does not read.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    public ImmutableArray<StepKey> BattleSteps(BattleId battle)
    {
        GameLog.Trace("Listing the frames of a battle");
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT step_key FROM match_records WHERE kind = 'frame'";
        using SqliteDataReader reader = command.ExecuteReader();
        List<StepKey> keys = [];
        while (reader.Read())
        {
            StepKey key = StepKey.TryParse(reader.GetString(0)) ?? throw new MatchStorageException("A record in the match file has a step key that does not read.");
            if (key.Battle is { } found && found == battle)
            {
                keys.Add(key);
            }
        }

        return [.. keys.OrderBy(key => key.Beat)];
    }

    /// <summary>Lists every frame's step and place, without reading a frame.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the playback timeline comes from the order in which the frames were written.</para>
    /// <para>When to use: When a timeline is listed or a step of it is read.</para>
    /// <para>Expected outcome: One mark for each frame, in the order written. A step that was written again has one mark for each time.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a step key that does not read.</para>
    /// </remarks>
    public ImmutableArray<TimelineMark> FrameMarks()
    {
        GameLog.Trace("Listing the marks of the frames");
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT sequence, step_key FROM match_records WHERE kind = 'frame' ORDER BY sequence";
        using SqliteDataReader reader = command.ExecuteReader();
        ImmutableArray<TimelineMark>.Builder marks = ImmutableArray.CreateBuilder<TimelineMark>();
        while (reader.Read())
        {
            StepKey key = Key(reader.GetString(1));
            marks.Add(new TimelineMark(new TimelineStep(key.Turn, key.Battle?.Value, key.Beat), reader.GetInt64(0)));
        }

        return marks.ToImmutable();
    }

    /// <summary>Lists every event of one type, with the step of each.</summary>
    /// <remarks>
    /// <para>Purpose: Finds facts that belong to no one step, such as where each battle started.</para>
    /// <para>When to use: When the whole file is searched for one type.</para>
    /// <para>Expected outcome: The events in the order they were written, with no payload read yet.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a damaged row.</para>
    /// </remarks>
    /// <param name="type">The event's type.</param>
    public ImmutableArray<StepEvent> EventsOfType(string type)
    {
        ArgumentNullException.ThrowIfNull(type);
        GameLog.Trace("Listing the recorded events of type {0}", type);
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT step_key, sequence, record_type, record_version, seat_id FROM match_records WHERE kind = 'event' AND record_type = $1 ORDER BY sequence";
        command.Parameters.AddWithValue("$1", type);
        using SqliteDataReader reader = command.ExecuteReader();
        ImmutableArray<StepEvent>.Builder events = ImmutableArray.CreateBuilder<StepEvent>();
        while (reader.Read())
        {
            events.Add(new StepEvent(Key(reader.GetString(0)), Row(reader, 1)));
        }

        return events.ToImmutable();
    }

    /// <summary>Lists the events of a step.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what happened in a step.</para>
    /// <para>When to use: For each step a viewer shows.</para>
    /// <para>Expected outcome: The events in the order they were written, with no payload read yet.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a damaged row.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public ImmutableArray<RecordRow> EventsOf(StepKey step)
    {
        GameLog.Trace("Listing the recorded events of step {0}", step);
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT sequence, record_type, record_version, seat_id FROM match_records WHERE kind = 'event' AND step_key = $1 ORDER BY sequence";
        command.Parameters.AddWithValue("$1", step.ToString());
        using SqliteDataReader reader = command.ExecuteReader();
        ImmutableArray<RecordRow>.Builder rows = ImmutableArray.CreateBuilder<RecordRow>();
        while (reader.Read())
        {
            rows.Add(Row(reader, 0));
        }

        return rows.ToImmutable();
    }

    /// <summary>Reads the payload of an event.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the facts of a record.</para>
    /// <para>When to use: After <see cref="EventsOf"/>.</para>
    /// <para>Expected outcome: The payload as the given type.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a version this build does not know, or a payload that does not read.</para>
    /// </remarks>
    /// <typeparam name="T">The payload's type.</typeparam>
    /// <param name="row">The row.</param>
    public T Payload<T>(RecordRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        GameLog.Trace("Reading record {0} of type {1}", row.Sequence, row.Type);
        return RecordPayload.Unpack<T>(PayloadBytes(row.Sequence), row.Version);
    }

    /// <summary>Reads the state that the last frame of a step shows.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the state at a step with the normal table readers.</para>
    /// <para>When to use: For each step a viewer opens.</para>
    /// <para>Expected outcome: The state, without the five histories that the file keeps whole.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the step has no frame or the frame does not read.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="map">The match's map.</param>
    public MatchState FrameAt(StepKey step, GameMap map)
    {
        GameLog.Trace("Reading the recorded frame of step {0}", step);
        return Frame(step, map, long.MaxValue);
    }

    /// <summary>Reads the state that the last frame of a step before a place shows.</summary>
    /// <remarks>
    /// <para>Purpose: A turn with a battle started from a map marker has a frame from before the battle and one from after it.</para>
    /// <para>When to use: With the place from <see cref="TimelineOrder.TurnFrameLimit"/>.</para>
    /// <para>Expected outcome: As <see cref="FrameAt(StepKey, GameMap)"/>, of the frames written before the place.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the step has no such frame or the frame does not read.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="before">The sequence that the frame's must be lower than.</param>
    public MatchState FrameAt(StepKey step, GameMap map, long before)
    {
        GameLog.Trace("Reading the recorded frame of step {0} before place {1}", step, before);
        return Frame(step, map, before);
    }

    /// <summary>Reads the last frame of a step as it is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller restore frames away from the file's writer.</para>
    /// <para>When to use: When many frames are read.</para>
    /// <para>Expected outcome: The frame's bytes, or null when the step has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public PackedFrame? PackedFrameAt(StepKey step) => Packed(step, long.MaxValue);

    /// <summary>Closes the file.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the file.</para>
    /// <para>When to use: When the reader is no longer needed.</para>
    /// <para>Expected outcome: The file can be moved or deleted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_ownsConnection)
        {
            _connection.Dispose();
        }
    }

    /// <summary>Reads the last frame of a step before a place.</summary>
    /// <remarks>
    /// <para>Purpose: The body of both reads of a frame.</para>
    /// <para>When to use: By <see cref="FrameAt(StepKey, GameMap)"/> and <see cref="FrameAt(StepKey, GameMap, long)"/>.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when there is no such frame or it does not read.</para>
    /// </remarks>
    private MatchState Frame(StepKey step, GameMap map, long before) =>
        Packed(step, before)?.Restore(map) ?? throw new MatchStorageException("The match file holds no frame for that step.");

    /// <summary>Reads the stored bytes of the last frame of a step before a place.</summary>
    /// <remarks>
    /// <para>Purpose: The query of every read of a frame.</para>
    /// <para>When to use: By <see cref="Frame"/> and <see cref="PackedFrameAt"/>.</para>
    /// <para>Expected outcome: The bytes, or null when the step has no such frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PackedFrame? Packed(StepKey step, long before)
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT payload, record_version FROM match_records WHERE kind = 'frame' AND step_key = $1 AND sequence < $2 ORDER BY sequence DESC LIMIT 1";
        command.Parameters.AddWithValue("$1", step.ToString());
        command.Parameters.AddWithValue("$2", before);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? new PackedFrame((byte[])reader.GetValue(0), reader.GetInt32(1)) : null;
    }

    /// <summary>Reads a step key of a row.</summary>
    /// <remarks>
    /// <para>Purpose: Every read refuses a key that does not parse in the same words.</para>
    /// <para>When to use: For each row that a list reads.</para>
    /// <para>Expected outcome: The key.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a key that does not read.</para>
    /// </remarks>
    private static StepKey Key(string text) =>
        StepKey.TryParse(text) ?? throw new MatchStorageException("A record in the match file has a step key that does not read.");

    /// <summary>Reads the event row that starts at a column.</summary>
    /// <remarks>
    /// <para>Purpose: The two lists of events read the same four columns.</para>
    /// <para>When to use: For each row of those lists.</para>
    /// <para>Expected outcome: The sequence, type, version and seat.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a seat that does not read.</para>
    /// </remarks>
    private static RecordRow Row(SqliteDataReader reader, int first)
    {
        SeatId? seat = reader.IsDBNull(first + 3)
            ? null
            : SeatId.TryParse(reader.GetString(first + 3)) ?? throw new MatchStorageException("A record in the match file names a seat that does not read.");
        return new RecordRow(reader.GetInt64(first), reader.GetString(first + 1), reader.GetInt32(first + 2), seat);
    }

    /// <summary>Lists each step key once, in the order of its first record.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="Open"/> and the lazy <see cref="Steps"/>.</para>
    /// <para>When to use: Once for each reader.</para>
    /// <para>Expected outcome: The keys in the order they were written.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a key that does not read.</para>
    /// </remarks>
    /// <param name="connection">The connection to read through.</param>
    private static ImmutableArray<StepKey> ReadSteps(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT step_key FROM match_records ORDER BY sequence";
        using SqliteDataReader reader = command.ExecuteReader();
        List<StepKey> steps = [];
        HashSet<StepKey> seen = [];
        while (reader.Read())
        {
            StepKey key = StepKey.TryParse(reader.GetString(0)) ?? throw new MatchStorageException("A record in the match file has a step key that does not read.");
            if (seen.Add(key))
            {
                steps.Add(key);
            }
        }

        return [.. steps];
    }

    /// <summary>Reads the stored bytes of one record.</summary>
    /// <remarks>
    /// <para>Purpose: A row is listed without its payload, which can be large.</para>
    /// <para>When to use: By <see cref="Payload"/>.</para>
    /// <para>Expected outcome: The compressed bytes.</para>
    /// <para>Exceptions: A storage exception when the record is missing.</para>
    /// </remarks>
    private byte[] PayloadBytes(long sequence)
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT payload FROM match_records WHERE sequence = $1";
        command.Parameters.AddWithValue("$1", sequence);
        return (byte[])(command.ExecuteScalar() ?? throw new MatchStorageException("A record of the match file is missing."));
    }
}
