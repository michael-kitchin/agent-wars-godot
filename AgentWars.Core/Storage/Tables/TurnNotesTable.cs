using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>turn_notes_history</c> table.</summary>
/// <remarks>
/// <para>Purpose: Stores what each commander wrote on its strategic turns, and the losses of those turns and, in tactical rows, what each commander wrote and noted on each beat of the open battle with the columns and the name of the reference.</para>
/// <para>When to use: By the list of match tables.</para>
/// <para>Expected outcome: Rows for the seats that have any, written and read in a stable order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnNotesTable : IMatchTable
{
    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table in the match file.</para>
    /// <para>When to use: By the match file code.</para>
    /// <para>Expected outcome: <c>turn_notes_history</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "turn_notes_history";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the columns of the reference.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE IF NOT EXISTS</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS turn_notes_history (
          seat_id TEXT NOT NULL,
          scope TEXT NOT NULL CHECK(scope IN ('strategic', 'tactical')),
          battle_id TEXT NOT NULL DEFAULT '',
          turn_number INTEGER NOT NULL,
          strategy_text TEXT,
          message_text TEXT,
          own_loss_json TEXT,
          enemy_loss_json TEXT,
          beat_note_json TEXT,
          PRIMARY KEY (seat_id, scope, battle_id, turn_number)
        )
        """;

    /// <summary>Writes the rows of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the memory that the seats hold.</para>
    /// <para>When to use: When a turn is written.</para>
    /// <para>Expected outcome: One row for each stored item of each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="writer">The writer of the open transaction.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to write.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT OR REPLACE INTO turn_notes_history (seat_id, scope, battle_id, turn_number, strategy_text, message_text, own_loss_json, enemy_loss_json) VALUES ($1, 'strategic', '', $2, $3, $4, $5, $6)", 6);
        using RowInsert losses = writer.Insert("INSERT OR REPLACE INTO turn_notes_history (seat_id, scope, battle_id, turn_number, own_loss_json, enemy_loss_json) VALUES ($1, 'strategic', $2, $3, $4, $5)", 5);
        using RowInsert beats = writer.Insert("INSERT OR REPLACE INTO turn_notes_history (seat_id, scope, battle_id, turn_number, strategy_text, beat_note_json) VALUES ($1, 'tactical', $2, $3, $4, $5)", 5);
        foreach (MatchSeat seat in state.Seats)
        {
            string seatText = StoredText.Of(seat.Id);
            foreach (TurnNote note in seat.Memory.TurnNotes)
            {
                insert.Run(seatText, note.TurnNumber, note.StrategyText, note.MessageText, note.OwnLossJson, note.EnemyLossJson);
            }

            foreach (BattleLossEntry loss in seat.Memory.BattleLosses)
            {
                losses.Run(seatText, loss.Battle.Value, loss.TurnNumber, loss.OwnLossJson, loss.OtherLossJson);
            }

            WriteBeats(beats, seatText, seat, state.Battle);
        }
    }

    /// <summary>Writes the tactical row of each beat that a seat has an entry or a note for.</summary>
    /// <remarks>
    /// <para>Purpose: A seat, battle and beat have one row, so the entry's strategy and the note share it.</para>
    /// <para>When to use: By <see cref="Write"/>, once for each seat.</para>
    /// <para>Expected outcome: One row for each beat with a strategy or a note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beats">The insert for tactical rows.</param>
    /// <param name="seatText">The stored seat ID.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="battle">The open battle, whose beats the notes belong to.</param>
    private static void WriteBeats(RowInsert beats, string seatText, MatchSeat seat, Battle? battle)
    {
        // The order of the rows must not depend on the system's language, and a tuple would compare its text by language.
        var order = Comparer<(string Battle, int Beat)>.Create((left, right) =>
            string.CompareOrdinal(left.Battle, right.Battle) is var battles and not 0 ? battles : left.Beat.CompareTo(right.Beat));
        var rows = new SortedDictionary<(string Battle, int Beat), (string? Strategy, string? Note)>(order);
        foreach (BattleBeatEntry entry in seat.Memory.BattleBeats.Where(entry => entry.Strategy is not null))
        {
            rows[(entry.Battle.Value, entry.Beat)] = (entry.Strategy, null);
        }

        if (battle is not null)
        {
            foreach (BattleBeatNote note in seat.BattleNotes)
            {
                (string Battle, int Beat) key = (battle.Id.Value, note.Beat);
                rows[key] = (rows.GetValueOrDefault(key).Strategy, StoredJson.Write(note));
            }
        }

        foreach (((string battleId, int beat), (string? strategy, string? note)) in rows)
        {
            beats.Run(seatText, battleId, beat, strategy, note);
        }
    }

    /// <summary>Reads the rows back into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the memory that the seats held.</para>
    /// <para>When to use: When a match file is read, after the seats.</para>
    /// <para>Expected outcome: The state with the seats' memory filled in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The reader of the open file.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state read so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        foreach (IGrouping<SeatId, (SeatId Seat, TurnNote Note)> group in reader.Query(
            "SELECT seat_id, turn_number, strategy_text, message_text, own_loss_json, enemy_loss_json FROM turn_notes_history WHERE scope = 'strategic' AND battle_id = '' ORDER BY turn_number, rowid",
            row => (StoredText.ParseSeat(RowReader.Text(row, 0)), new TurnNote(row.GetInt32(1), RowReader.OptionalText(row, 2)) { MessageText = RowReader.OptionalText(row, 3), OwnLossJson = RowReader.OptionalText(row, 4), EnemyLossJson = RowReader.OptionalText(row, 5) })).GroupBy(row => row.Item1))
        {
            ImmutableArray<TurnNote> notes = [.. group.Select(row => row.Note)];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { TurnNotes = notes } });
        }

        foreach (IGrouping<SeatId, BattleLossEntry> group in reader.Query(
            "SELECT seat_id, battle_id, turn_number, own_loss_json, enemy_loss_json FROM turn_notes_history WHERE scope = 'strategic' AND battle_id <> '' ORDER BY rowid",
            row => (Seat: StoredText.ParseSeat(RowReader.Text(row, 0)), Entry: new BattleLossEntry(new BattleId(RowReader.Text(row, 1)), row.GetInt32(2), RowReader.OptionalText(row, 3), RowReader.OptionalText(row, 4))))
            .GroupBy(row => row.Seat, row => row.Entry))
        {
            ImmutableArray<BattleLossEntry> entries = [.. group];
            state = state.WithSeat(group.Key, own => own with { Memory = own.Memory with { BattleLosses = entries } });
        }

        if (state.Battle is { } battle)
        {
            foreach (IGrouping<SeatId, BattleBeatNote> group in reader.Query(
                "SELECT seat_id, beat_note_json FROM turn_notes_history WHERE scope = 'tactical' AND battle_id = '" + battle.Id.Value.Replace("'", "''", StringComparison.Ordinal) + "' AND beat_note_json IS NOT NULL ORDER BY turn_number",
                row => (Seat: StoredText.ParseSeat(RowReader.Text(row, 0)), Note: StoredJson.Read<BattleBeatNote>(RowReader.Text(row, 1))))
                .GroupBy(row => row.Seat, row => row.Note))
            {
                ImmutableArray<BattleBeatNote> notes = [.. group];
                state = state.WithSeat(group.Key, own => own with { BattleNotes = notes });
            }
        }

        return state;
    }
}
