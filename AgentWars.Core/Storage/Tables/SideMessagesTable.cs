using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The table of messages and drafts.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="MatchDiplomacy.Messages"/> and <see cref="MatchDiplomacy.Drafts"/> in the reference's <c>side_messages</c> table. A sent message has the status <c>sent</c>, and a draft the status <c>staged</c>, the turn being played and a number after the last message. The whole table is written again each time, so a draft's number means nothing. A message to Public has the recipient <c>public</c>.</para>
/// <para>When to use: Listed in <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: The messages and drafts come back in order. A message written in a battle has the scope <c>tactical</c> with its battle and beat, and any other has <c>strategic</c>, an empty battle and beat 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SideMessagesTable : IMatchTable
{
    /// <summary>The recipient text of a message to Public.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the frozen word in one place.</para>
    /// <para>When to use: When a recipient is written or read.</para>
    /// <para>Expected outcome: The text <c>public</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string PublicText = "public";

    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table for the writer and the reader.</para>
    /// <para>When to use: By the base interface.</para>
    /// <para>Expected outcome: The text <c>side_messages</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "side_messages";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's columns and checks.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A table with the reference's columns, and a check that the sender is not the recipient.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS side_messages (
          message_id INTEGER PRIMARY KEY AUTOINCREMENT,
          from_seat_id TEXT NOT NULL,
          to_seat_id TEXT NOT NULL,
          status TEXT NOT NULL CHECK (status IN ('staged', 'sent')),
          body TEXT NOT NULL,
          scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
          turn_number INTEGER NOT NULL,
          battle_id TEXT NOT NULL DEFAULT '',
          beat_number INTEGER NOT NULL DEFAULT 0,
          seen_by_recipient INTEGER NOT NULL DEFAULT 0 CHECK (seen_by_recipient IN (0, 1)),
          from_stand_in INTEGER NOT NULL DEFAULT 0 CHECK (from_stand_in IN (0, 1)),
          to_stand_in INTEGER NOT NULL DEFAULT 0 CHECK (to_stand_in IN (0, 1)),
          CHECK (from_seat_id <> to_seat_id)
        )
        """;

    /// <summary>Writes the messages and drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Stores each message under its own number, and the drafts after the last one.</para>
    /// <para>When to use: When a turn is written.</para>
    /// <para>Expected outcome: One row for each message and draft.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="writer">The row writer.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to write.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO side_messages (message_id, from_seat_id, to_seat_id, status, body, scope, turn_number, battle_id, beat_number, seen_by_recipient, from_stand_in, to_stand_in) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)", 12);
        MatchDiplomacy diplomacy = state.Diplomacy;
        foreach (SideMessage message in diplomacy.Messages)
        {
            insert.Run(
                message.Id, StoredText.Of(message.From), RecipientText(message.To), "sent", message.Text, message.Battle is null ? "strategic" : "tactical", message.TurnNumber,
                message.Battle?.Value ?? string.Empty, message.Beat, message.IsSeen ? 1 : 0, message.FromStandIn ? 1 : 0, message.ToStandIn ? 1 : 0);
        }

        int next = MessageRules.NextId(diplomacy);
        foreach (MessageDraft draft in diplomacy.Drafts)
        {
            insert.Run(next++, StoredText.Of(draft.From), RecipientText(draft.To), "staged", draft.Text, "strategic", state.TurnNumber, string.Empty, 0, 0, 0, 0);
        }
    }

    /// <summary>Reads the messages and drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Restores them in the order of their numbers.</para>
    /// <para>When to use: When a match file is read.</para>
    /// <para>Expected outcome: The state with its messages and drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The row reader.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        List<(int Id, SeatId From, SeatId? To, string Status, string Text, int Turn, bool Seen, string Battle, int Beat, bool FromStandIn, bool ToStandIn)> rows = reader.Query(
            "SELECT message_id, from_seat_id, to_seat_id, status, body, turn_number, seen_by_recipient, battle_id, beat_number, from_stand_in, to_stand_in FROM side_messages ORDER BY message_id",
            row => (row.GetInt32(0), StoredText.ParseSeat(RowReader.Text(row, 1)), ParseRecipient(RowReader.Text(row, 2)), RowReader.Text(row, 3), RowReader.Text(row, 4), row.GetInt32(5), row.GetInt32(6) == 1, RowReader.Text(row, 7), row.GetInt32(8), row.GetInt32(9) == 1, row.GetInt32(10) == 1));
        ImmutableArray<SideMessage> messages = [.. rows.Where(row => row.Status == "sent").Select(row => new SideMessage(row.Id, row.From, row.To, row.Text, row.Turn, row.Seen) { Battle = row.Battle.Length == 0 ? null : new BattleId(row.Battle), Beat = row.Beat, FromStandIn = row.FromStandIn, ToStandIn = row.ToStandIn })];
        ImmutableArray<MessageDraft> drafts = [.. rows.Where(row => row.Status == "staged").Select(row => new MessageDraft(row.From, row.To, row.Text))];
        return state with { Diplomacy = state.Diplomacy with { Messages = messages, Drafts = drafts } };
    }

    /// <summary>Writes a recipient as text.</summary>
    /// <remarks>
    /// <para>Purpose: Public has no seat, so it has its own word.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: The seat text, or <c>public</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="to">The recipient, or null for Public.</param>
    private static string RecipientText(SeatId? to) => to is { } seat ? StoredText.Of(seat) : PublicText;

    /// <summary>Reads a recipient from text.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="RecipientText"/>.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The seat, or null for <c>public</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    /// <exception cref="MatchStorageException">The text is neither a seat nor <c>public</c>.</exception>
    private static SeatId? ParseRecipient(string text) => string.Equals(text, PublicText, StringComparison.Ordinal) ? null : StoredText.ParseSeat(text);
}
