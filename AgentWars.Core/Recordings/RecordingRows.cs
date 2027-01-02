using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using AgentWars.Core.Logging;
using AgentWars.Core.Storage;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace AgentWars.Core.Recordings;

/// <summary>Copies the wanted rows out of a recording file and unpacks them.</summary>
/// <remarks>
/// <para>Purpose: A recording holds the commanders' prompts and replies, which are private. This reader selects only the record types and columns that a replay needs, never the display text and never the state frames, and closes the file before it returns.</para>
/// <para>When to use: By the recording's <c>Open</c>, on a worker thread.</para>
/// <para>Expected outcome: The packed rows of every strategic turn. The file is opened read-only, never written, and nothing is left beside it.</para>
/// <para>Exceptions: <see cref="RecordingException"/> for every refusal, and <see cref="OperationCanceledException"/> when the token is cancelled.</para>
/// </remarks>
internal static class RecordingRows
{
    /// <summary>The most turns that a recording may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hostile file from making endless work.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: 5,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxTurns = 5000;

    /// <summary>The most packed bytes of all kept rows together.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the memory use bounded before any payload is read.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: 512 MB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const long MaxPackedBytes = 512L * 1024 * 1024;

    /// <summary>The most bytes that one payload may unpack to.</summary>
    /// <remarks>
    /// <para>Purpose: A small file can hold a payload that unpacks to gigabytes.</para>
    /// <para>When to use: By <see cref="Unpack{T}"/>.</para>
    /// <para>Expected outcome: 64 MB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const long MaxUnpackedBytes = 64L * 1024 * 1024;

    /// <summary>The format version of the rows that are read.</summary>
    /// <remarks>
    /// <para>Purpose: A row of another version may have another layout.</para>
    /// <para>When to use: In the query of <see cref="Read"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const int RowFormatVersion = 1;

    /// <summary>The record type of a side statistics event.</summary>
    internal const string StatisticsType = "side_statistics";

    /// <summary>The record type of a recorded agreement.</summary>
    internal const string AgreementType = "agreement_recorded";

    /// <summary>The record type of a keep-or-break decision.</summary>
    internal const string DecisionType = "agreement_decision";

    /// <summary>The record type of attributed losses.</summary>
    internal const string LossesType = "losses_attributed";

    /// <summary>The loss causes that a responsible side started: ranged, air and missile strikes.</summary>
    internal static readonly ImmutableArray<string> AttackedCauses = ["ranged", "airStrike", "missileStrike"];

    /// <summary>The JSON options for every payload.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the Electron game's camel case names, and never throws for an unwanted member.</para>
    /// <para>When to use: By <see cref="Unpack{T}"/>.</para>
    /// <para>Expected outcome: Web defaults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Reads the wanted rows of a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the header, opens the database read-only without pooling, lists the wanted rows by their lengths, judges the limits, then reads the kept payloads one by one and closes the file.</para>
    /// <para>When to use: When a recording is opened.</para>
    /// <para>Expected outcome: The packed rows of each turn that has a snapshot.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The file is refused. The message never quotes the file.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    /// <param name="path">The path of the recording.</param>
    /// <param name="token">Ends the read, also a statement that is running.</param>
    public static PackedRecording Read(string path, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(path);
        token.ThrowIfCancellationRequested();
        RecordingHeader.Check(path);
        try
        {
            return ReadDatabase(path, token);
        }
        catch (SqliteException exception)
        {
            token.ThrowIfCancellationRequested();

            // The exception's message can quote the file, so only its code is kept.
            RecordingProblem problem = ProblemOf(exception.SqliteErrorCode);
            GameLog.Info("A recording could not be read: {0}", problem);
            throw new RecordingException(problem);
        }
        catch (Exception exception) when (exception is InvalidOperationException or InvalidCastException or FormatException)
        {
            GameLog.Info("A recording could not be read: {0}", exception.GetType().Name);
            throw new RecordingException(RecordingProblem.Damaged);
        }
    }

    /// <summary>Unpacks and parses one payload.</summary>
    /// <remarks>
    /// <para>Purpose: Streams through the zlib decoder and a counting stream into the JSON reader, so a small file cannot fill the memory. The type declares only the wanted members.</para>
    /// <para>When to use: For one snapshot or one result.</para>
    /// <para>Expected outcome: The parsed payload.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The payload is too large, does not unpack or does not parse. The cause is never chained.</exception>
    /// <typeparam name="T">The type with the wanted members.</typeparam>
    /// <param name="row">The packed row.</param>
    public static T Unpack<T>(PackedRow row)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(row);
        try
        {
            using var packed = new MemoryStream(row.Bytes, writable: false);
            using var zlib = new ZLibStream(packed, CompressionMode.Decompress);
            using var counted = new CountingStream(zlib, MaxUnpackedBytes);
            return JsonSerializer.Deserialize<T>(counted, JsonOptions) ?? throw new RecordingException(RecordingProblem.Damaged);
        }
        catch (UnpackedTooLargeException)
        {
            throw new RecordingException(RecordingProblem.TooLarge);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or InvalidOperationException or NotSupportedException or IOException or ArgumentException)
        {
            // JsonException and its kin quote the text of the file, so the exception is dropped here.
            GameLog.Debug("A recorded payload does not parse: {0}", exception.GetType().Name);
            throw new RecordingException(RecordingProblem.Damaged);
        }
    }

    /// <summary>Maps a SQLite error code to a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each database failure one sentence.</para>
    /// <para>When to use: When a <see cref="SqliteException"/> ends a read.</para>
    /// <para>Expected outcome: Busy and locked mean in use, read-only means not closed (a journal to undo), cannot open means cannot open, and everything else means damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The primary SQLite error code.</param>
    private static RecordingProblem ProblemOf(int code) => code switch
    {
        5 or 6 => RecordingProblem.InUse,
        8 => RecordingProblem.NotClosed,
        14 => RecordingProblem.CannotOpen,
        _ => RecordingProblem.Damaged,
    };

    /// <summary>Opens the database and reads the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the connection and the interrupt registration for exactly as long as the read lasts, and disposes the registration first.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The packed rows.</para>
    /// </remarks>
    /// <exception cref="SqliteException">SQLite refused a statement.</exception>
    /// <exception cref="RecordingException">The file has no turns, or a limit is passed.</exception>
    /// <param name="path">The path.</param>
    /// <param name="token">The cancellation token.</param>
    private static PackedRecording ReadDatabase(string path, CancellationToken token)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        // The interrupt ends a statement that is running, and the token is also checked between payloads.
        using CancellationTokenRegistration registration = token.Register(() => raw.sqlite3_interrupt(connection.Handle));
        Execute(connection, "PRAGMA trusted_schema=OFF");
        if (!HasHistoryTable(connection))
        {
            throw new RecordingException(RecordingProblem.NoTurns);
        }

        ImmutableArray<RowHeader> headers = ListHeaders(connection);
        ImmutableArray<TurnPlan> plans = Plan(headers);
        if (plans.IsEmpty)
        {
            throw new RecordingException(RecordingProblem.NoTurns);
        }

        var turns = ImmutableArray.CreateBuilder<PackedTurn>(plans.Length);
        foreach (TurnPlan plan in plans)
        {
            PackedRow first = ReadPayload(connection, plan.First, token);
            PackedRow newest = plan.Newest.RecordId == plan.First.RecordId ? first : ReadPayload(connection, plan.Newest, token);
            ImmutableArray<PackedRow> results = [.. plan.Results.Select(header => ReadPayload(connection, header, token))];
            turns.Add(new PackedTurn(plan.TurnNumber, first, newest, results));
        }

        long budget = MaxPackedBytes - plans.Sum(plan => plan.First.Length + (plan.Newest.RecordId == plan.First.RecordId ? 0 : plan.Newest.Length) + plan.Results.Sum(header => header.Length));
        ImmutableArray<PackedChartRow> charts = ReadChartRows(connection, budget, token);
        budget -= charts.Sum(row => (long)row.Bytes.Length);
        return RecordedBattleRows.Read(connection, new PackedRecording(turns.MoveToImmutable()) { ChartRows = charts }, budget, token);
    }

    /// <summary>Reads the packed chart rows.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the payload of each statistics, agreement, decision and losses row of the strategic scope, never the display text. A row that is not a packed blob, or does not fit the byte budget, is left out and counted, and a failing query empties the charts. No chart row ever refuses the recording.</para>
    /// <para>When to use: At the end of <see cref="ReadDatabase"/>.</para>
    /// <para>Expected outcome: The rows in file order.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token is cancelled.</para>
    /// </remarks>
    private static ImmutableArray<PackedChartRow> ReadChartRows(SqliteConnection connection, long budget, CancellationToken token)
    {
        var rows = ImmutableArray.CreateBuilder<PackedChartRow>();
        int skipped = 0;
        try
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                "SELECT record_id, record_type, ifnull(turn_number, -1), typeof(payload), ifnull(length(payload), 0) FROM match_records " +
                "WHERE kind = 'event' AND scope = 'strategic' AND format_version = $version " +
                "AND record_type IN ('side_statistics', 'agreement_recorded', 'agreement_decision', 'losses_attributed') ORDER BY record_id";
            command.Parameters.AddWithValue("$version", RowFormatVersion);
            var headers = new List<(long Id, string Type, long Turn, string Kind, long Length)>();
            using (SqliteDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    headers.Add((reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2), reader.GetString(3), reader.GetInt64(4)));
                }
            }

            foreach ((long id, string type, long turn, string kind, long length) in headers)
            {
                token.ThrowIfCancellationRequested();
                if (kind != "blob" || turn is < 0 or > int.MaxValue || length > budget)
                {
                    skipped++;
                    continue;
                }

                budget -= length;
                using SqliteCommand payload = connection.CreateCommand();
                payload.CommandText = "SELECT payload FROM match_records WHERE record_id = $id";
                payload.Parameters.AddWithValue("$id", id);
                using SqliteDataReader read = payload.ExecuteReader();
                if (read.Read() && !read.IsDBNull(0))
                {
                    rows.Add(new PackedChartRow(id, type, (int)turn, read.GetFieldValue<byte[]>(0)));
                }
            }
        }
        catch (SqliteException exception)
        {
            token.ThrowIfCancellationRequested();
            GameLog.Info("The chart rows of a recording could not be read: {0}", ProblemOf(exception.SqliteErrorCode));
            return [];
        }
        catch (Exception exception) when (exception is InvalidOperationException or InvalidCastException or FormatException)
        {
            GameLog.Info("The chart rows of a recording could not be read: {0}", exception.GetType().Name);
            return [];
        }

        if (skipped > 0)
        {
            GameLog.Info("A recording has {0} chart rows that were left out", skipped);
        }

        return rows.ToImmutable();
    }

    /// <summary>Runs a statement with no result.</summary>
    /// <remarks>
    /// <para>Purpose: Sets a pragma.</para>
    /// <para>When to use: By <see cref="ReadDatabase"/>.</para>
    /// <para>Expected outcome: The statement ran.</para>
    /// </remarks>
    /// <exception cref="SqliteException">SQLite refused it.</exception>
    /// <param name="connection">The open connection.</param>
    /// <param name="sql">The statement.</param>
    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Checks that the history table is a real table.</summary>
    /// <remarks>
    /// <para>Purpose: A view or a virtual table with that name has a root page of 0 and could run code or read other tables.</para>
    /// <para>When to use: Before any row is selected.</para>
    /// <para>Expected outcome: True for a table with a root page above 0.</para>
    /// </remarks>
    /// <exception cref="SqliteException">SQLite refused the query.</exception>
    /// <param name="connection">The open connection.</param>
    private static bool HasHistoryTable(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT type, rootpage FROM sqlite_master WHERE name = 'match_records'";
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() && reader.GetString(0) == "table" && reader.GetInt64(1) > 0;
    }

    /// <summary>Lists the wanted rows by their lengths, with no payload.</summary>
    /// <remarks>
    /// <para>Purpose: Judges the size limits from lengths alone. Only strategic events of format 1 are selected, the snapshots of the engine's own view and the results.</para>
    /// <para>When to use: By <see cref="ReadDatabase"/>.</para>
    /// <para>Expected outcome: The row headers in file order.</para>
    /// </remarks>
    /// <exception cref="SqliteException">SQLite refused the query.</exception>
    /// <exception cref="RecordingException">A row has a payload that is no blob or a negative turn.</exception>
    /// <param name="connection">The open connection.</param>
    private static ImmutableArray<RowHeader> ListHeaders(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT record_id, record_type, turn_number, typeof(payload), length(payload) FROM match_records " +
            "WHERE kind = 'event' AND scope = 'strategic' AND format_version = $version AND visibility = 'engine' " +
            "AND record_type IN ('view_snapshot', 'resolution_view') ORDER BY record_id";
        command.Parameters.AddWithValue("$version", RowFormatVersion);
        var headers = ImmutableArray.CreateBuilder<RowHeader>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.GetString(3) != "blob" || reader.GetInt64(2) is < 1 or > int.MaxValue)
            {
                throw new RecordingException(RecordingProblem.Damaged);
            }

            headers.Add(new RowHeader(reader.GetInt64(0), reader.GetString(1) == "view_snapshot", (int)reader.GetInt64(2), reader.GetInt64(4)));
        }

        return headers.ToImmutable();
    }

    /// <summary>Chooses the rows to keep and judges the limits.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the first and the newest snapshot of each turn and every result of a turn that has a snapshot.</para>
    /// <para>When to use: By <see cref="ReadDatabase"/>.</para>
    /// <para>Expected outcome: One plan for each turn, in turn order.</para>
    /// </remarks>
    /// <exception cref="RecordingException">There are more than 5,000 turns, or more than 512 MB of packed rows.</exception>
    /// <param name="headers">The row headers in file order.</param>
    private static ImmutableArray<TurnPlan> Plan(ImmutableArray<RowHeader> headers)
    {
        var snapshots = new SortedDictionary<int, List<RowHeader>>();
        var results = new Dictionary<int, List<RowHeader>>();
        foreach (RowHeader header in headers)
        {
            if (header.IsSnapshot)
            {
                if (!snapshots.TryGetValue(header.TurnNumber, out List<RowHeader>? list))
                {
                    list = [];
                    snapshots[header.TurnNumber] = list;
                    if (snapshots.Count > MaxTurns)
                    {
                        throw new RecordingException(RecordingProblem.TooLarge);
                    }
                }

                list.Add(header);
            }
            else if (results.TryGetValue(header.TurnNumber, out List<RowHeader>? kept))
            {
                kept.Add(header);
            }
            else
            {
                results[header.TurnNumber] = [header];
            }
        }

        long total = 0;
        var plans = ImmutableArray.CreateBuilder<TurnPlan>(snapshots.Count);
        foreach ((int turn, List<RowHeader> list) in snapshots)
        {
            RowHeader first = list[0];
            RowHeader newest = list[^1];
            List<RowHeader> turnResults = results.GetValueOrDefault(turn) ?? [];
            total += first.Length + (newest.RecordId == first.RecordId ? 0 : newest.Length) + turnResults.Sum(header => header.Length);
            if (total > MaxPackedBytes)
            {
                throw new RecordingException(RecordingProblem.TooLarge);
            }

            plans.Add(new TurnPlan(turn, first, newest, [.. turnResults]));
        }

        return plans.MoveToImmutable();
    }

    /// <summary>The largest packed row of a battle that is read.</summary>
    /// <remarks>
    /// <para>Purpose: A huge row is left out before it is held in memory.</para>
    /// <para>When to use: By <see cref="RecordedBattleRows"/>.</para>
    /// <para>Expected outcome: The same limit as for an unpacked row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const long MaxPackedRowBytes = MaxUnpackedBytes;

    /// <summary>Reads one row's packed payload, or nothing when the row is gone or empty.</summary>
    /// <remarks>
    /// <para>Purpose: A battle row that cannot be read leaves the battle out and does not refuse the recording.</para>
    /// <para>When to use: By <see cref="RecordedBattleRows"/>.</para>
    /// <para>Expected outcome: The row, or null.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled, and what the database throws.</para>
    /// </remarks>
    /// <param name="connection">The open file.</param>
    /// <param name="id">The row's ID.</param>
    /// <param name="token">Cancels the read.</param>
    internal static PackedRow? TryReadPayload(SqliteConnection connection, long id, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT payload FROM match_records WHERE record_id = $id";
        command.Parameters.AddWithValue("$id", id);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() && !reader.IsDBNull(0) ? new PackedRow(id, reader.GetFieldValue<byte[]>(0)) : null;
    }

    /// <summary>Reads one payload by its row ID.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the kept rows one at a time, so that a cancel is noticed between them.</para>
    /// <para>When to use: By <see cref="ReadDatabase"/>.</para>
    /// <para>Expected outcome: The packed row.</para>
    /// </remarks>
    /// <exception cref="SqliteException">SQLite refused the query.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    /// <exception cref="RecordingException">The row is gone.</exception>
    /// <param name="connection">The open connection.</param>
    /// <param name="header">The row to read.</param>
    /// <param name="token">The cancellation token.</param>
    private static PackedRow ReadPayload(SqliteConnection connection, RowHeader header, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT payload FROM match_records WHERE record_id = $id";
        command.Parameters.AddWithValue("$id", header.RecordId);
        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read() || reader.IsDBNull(0))
        {
            throw new RecordingException(RecordingProblem.Damaged);
        }

        return new PackedRow(header.RecordId, reader.GetFieldValue<byte[]>(0));
    }

    /// <summary>The header of one wanted row.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the query returns before any payload is read.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="RecordId">The row ID.</param>
    /// <param name="IsSnapshot">True for a snapshot, false for a result.</param>
    /// <param name="TurnNumber">The turn number of the row.</param>
    /// <param name="Length">The packed length.</param>
    private sealed record RowHeader(long RecordId, bool IsSnapshot, int TurnNumber, long Length);

    /// <summary>The rows kept for one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the choice before the payloads are read.</para>
    /// <para>When to use: By <see cref="ReadDatabase"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="TurnNumber">The turn.</param>
    /// <param name="First">The first snapshot.</param>
    /// <param name="Newest">The newest snapshot.</param>
    /// <param name="Results">The results.</param>
    private sealed record TurnPlan(int TurnNumber, RowHeader First, RowHeader Newest, ImmutableArray<RowHeader> Results);

    /// <summary>Thrown by the counting stream when a payload unpacks past its limit.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Unpack{T}"/> tell a limit from damage, even when the JSON reader wraps nothing around it.</para>
    /// <para>When to use: Only by <see cref="CountingStream"/>.</para>
    /// <para>Expected outcome: Caught inside this class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class UnpackedTooLargeException : IOException;

    /// <summary>A read-only stream that counts the bytes it hands out.</summary>
    /// <remarks>
    /// <para>Purpose: Ends an unpacking at a fixed size, because a small file can unpack to gigabytes.</para>
    /// <para>When to use: Between the zlib stream and the JSON reader.</para>
    /// <para>Expected outcome: Passes bytes through until the limit, then throws <see cref="UnpackedTooLargeException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The stream to read from.</param>
    /// <param name="limit">The most bytes that may pass.</param>
    private sealed class CountingStream(Stream inner, long limit) : Stream
    {
        /// <summary>The bytes passed so far.</summary>
        /// <remarks>
        /// <para>Purpose: Compared with the limit on every read.</para>
        /// <para>When to use: By <c>Read</c>.</para>
        /// <para>Expected outcome: Grows with every read.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private long _count;

        /// <inheritdoc />
        public override bool CanRead => true;

        /// <inheritdoc />
        public override bool CanSeek => false;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc />
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            int read = inner.Read(buffer);
            _count += read;
            return _count > limit ? throw new UnpackedTooLargeException() : read;
        }

        /// <inheritdoc />
        public override void Flush()
        {
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
