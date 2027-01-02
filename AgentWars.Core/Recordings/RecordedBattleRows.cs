using System.Collections.Immutable;
using AgentWars.Core.Logging;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Recordings;

/// <summary>Reads the rows of a recording's tactical battles.</summary>
/// <remarks>
/// <para>Purpose: Adds the battles to a recording that has already opened, so that a fault in them never refuses it. Only the all-sides snapshots and results are read, never a prompt, a reply, a message or a side's view.</para>
/// <para>When to use: At the end of reading a recording, with what is left of the byte budget.</para>
/// <para>Expected outcome: The recording with its battles, or with none when they cannot be read or do not fit.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
/// </remarks>
internal static class RecordedBattleRows
{
    /// <summary>The record type of a snapshot row.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a beat's board from the result that leads out of it.</para>
    /// <para>When to use: When the headers are read.</para>
    /// <para>Expected outcome: The name that the Electron game writes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SnapshotType = "view_snapshot";

    /// <summary>Adds the battle rows and the strategic snapshots that lie just before a battle.</summary>
    /// <remarks>
    /// <para>Purpose: One pass over the file while it is open.</para>
    /// <para>When to use: Once for each open.</para>
    /// <para>Expected outcome: A battle whose rows do not fit the budget is left out whole.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="connection">The open file.</param>
    /// <param name="recording">What was read so far.</param>
    /// <param name="budget">The packed bytes that may still be read.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The recording with its battles.</returns>
    public static PackedRecording Read(SqliteConnection connection, PackedRecording recording, long budget, CancellationToken token)
    {
        try
        {
            ImmutableArray<Header> headers = Headers(connection);
            if (headers.IsEmpty)
            {
                return recording;
            }

            var battles = ImmutableArray.CreateBuilder<PackedBattle>();
            foreach (IGrouping<string, Header> group in headers.GroupBy(header => header.Battle, StringComparer.Ordinal))
            {
                token.ThrowIfCancellationRequested();
                if (Battle(connection, [.. group], ref budget, token) is { } battle)
                {
                    battles.Add(battle);
                }
                else
                {
                    GameLog.Info("A battle of a recording was left out: its rows could not be read");
                }
            }

            return recording with { Battles = battles.ToImmutable(), Turns = Between(connection, recording.Turns, battles, ref budget, token) };
        }
        catch (SqliteException)
        {
            token.ThrowIfCancellationRequested();
            GameLog.Info("The battle rows of a recording could not be read");
            return recording;
        }
        catch (Exception exception) when (exception is InvalidOperationException or InvalidCastException or FormatException or OverflowException)
        {
            GameLog.Info("The battle rows of a recording could not be read: {0}", exception.GetType().Name);
            return recording;
        }
    }

    /// <summary>Reads the packed rows of one battle.</summary>
    /// <remarks>
    /// <para>Purpose: A beat that was written more than once counts with its last row.</para>
    /// <para>When to use: Once for each battle of a recording.</para>
    /// <para>Expected outcome: The battle, or null when it has no snapshot, spans two turns, is over a size limit or has a row that cannot be read. The budget goes down by what was kept.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> when the file cannot be read.</para>
    /// </remarks>
    private static PackedBattle? Battle(SqliteConnection connection, ImmutableArray<Header> rows, ref long budget, CancellationToken token)
    {
        ImmutableArray<Header> kept =
        [
            .. rows.GroupBy(row => (row.IsSnapshot, row.Beat)).Select(beat => beat.Last()),
        ];
        long size = kept.Sum(row => row.Length);
        if (!kept.Any(row => row.IsSnapshot) || rows.Any(row => row.Turn != rows[0].Turn) || kept.Any(row => row.Length > RecordingRows.MaxPackedRowBytes) || size > budget)
        {
            return null;
        }

        budget -= size;
        var snapshots = ImmutableSortedDictionary.CreateBuilder<int, PackedRow>();
        var results = ImmutableSortedDictionary.CreateBuilder<int, PackedRow>();
        foreach (Header row in kept)
        {
            if (RecordingRows.TryReadPayload(connection, row.Id, token) is not { } payload)
            {
                return null;
            }

            (row.IsSnapshot ? snapshots : results)[row.Beat] = payload;
        }

        return new PackedBattle(rows[0].Turn, rows[0].Battle, rows[0].Id, snapshots.ToImmutable(), results.ToImmutable());
    }

    /// <summary>Adds to each turn the snapshots that were written just before its battles.</summary>
    /// <remarks>
    /// <para>Purpose: The step of a turn that a battle follows shows the map as that battle began. The first and the newest snapshot of a turn are already held, so they are not read again.</para>
    /// <para>When to use: After the battles have been read.</para>
    /// <para>Expected outcome: The turns in their order, with the snapshots that fit the budget.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> when the file cannot be read.</para>
    /// </remarks>
    private static ImmutableArray<PackedTurn> Between(SqliteConnection connection, ImmutableArray<PackedTurn> turns, IReadOnlyList<PackedBattle> battles, ref long budget, CancellationToken token)
    {
        var result = ImmutableArray.CreateBuilder<PackedTurn>(turns.Length);
        foreach (PackedTurn turn in turns)
        {
            var rows = new SortedDictionary<long, PackedRow>();
            foreach (PackedBattle battle in battles.Where(battle => battle.Turn == turn.TurnNumber))
            {
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    "SELECT record_id, length(payload) FROM match_records WHERE kind = 'event' AND scope = 'strategic' AND format_version = $version " +
                    "AND visibility = 'engine' AND record_type = 'view_snapshot' AND turn_number = $turn AND record_id < $battle ORDER BY record_id DESC LIMIT 1";
                command.Parameters.AddWithValue("$version", RecordingRows.RowFormatVersion);
                command.Parameters.AddWithValue("$turn", turn.TurnNumber);
                command.Parameters.AddWithValue("$battle", battle.FirstRecordId);
                using SqliteDataReader reader = command.ExecuteReader();
                if (!reader.Read())
                {
                    continue;
                }

                long id = reader.GetInt64(0);
                long length = reader.GetInt64(1);
                if (id != turn.First.RecordId && id != turn.Newest.RecordId && !rows.ContainsKey(id) && length <= budget && RecordingRows.TryReadPayload(connection, id, token) is { } row)
                {
                    budget -= length;
                    rows[id] = row;
                }
            }

            result.Add(turn with { BeforeBattles = [.. rows.Values] });
        }

        return result.MoveToImmutable();
    }

    /// <summary>Lists the battle rows of the file without their payloads.</summary>
    /// <remarks>
    /// <para>Purpose: The sizes are checked before a payload is read.</para>
    /// <para>When to use: Before the battles are read.</para>
    /// <para>Expected outcome: The rows in the file's order, without those that have no battle, beat or packed payload.</para>
    /// <para>Exceptions: <see cref="SqliteException"/> when the file cannot be read.</para>
    /// </remarks>
    private static ImmutableArray<Header> Headers(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT record_id, record_type, turn_number, battle_id, beat_number, typeof(payload), length(payload) FROM match_records " +
            "WHERE kind = 'event' AND scope = 'tactical' AND format_version = $version AND visibility = 'engine' " +
            "AND record_type IN ('view_snapshot', 'resolution_view') ORDER BY record_id";
        command.Parameters.AddWithValue("$version", RecordingRows.RowFormatVersion);
        var headers = ImmutableArray.CreateBuilder<Header>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.IsDBNull(3) || reader.GetString(3).Length == 0 || reader.IsDBNull(4) || reader.GetString(5) != "blob"
                || reader.GetInt64(2) is < 1 or > int.MaxValue || reader.GetInt64(4) is < 1 or > int.MaxValue)
            {
                continue;
            }

            headers.Add(new Header(reader.GetInt64(0), reader.GetString(1) == SnapshotType, (int)reader.GetInt64(2), reader.GetString(3), (int)reader.GetInt64(4), reader.GetInt64(6)));
        }

        return headers.ToImmutable();
    }

    /// <summary>One battle row without its payload.</summary>
    /// <remarks>
    /// <para>Purpose: Lets rows be grouped and measured before they are read.</para>
    /// <para>When to use: By <see cref="Headers"/>.</para>
    /// <para>Expected outcome: The row's facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Id">The row's id.</param>
    /// <param name="IsSnapshot">True for a board, and false for a beat's result.</param>
    /// <param name="Turn">The turn of the battle.</param>
    /// <param name="Battle">The battle's id.</param>
    /// <param name="Beat">The beat, counted from 1.</param>
    /// <param name="Length">The bytes of the packed payload.</param>
    private sealed record Header(long Id, bool IsSnapshot, int Turn, string Battle, int Beat, long Length);
}
