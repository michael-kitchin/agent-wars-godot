using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>Stores the agreements that commanders recorded.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>side_agreements</c> table with the reference's columns and checks. The zone is a JSON list of H3 cells, and a damaged list reads as empty.</para>
/// <para>When to use: Registered in <see cref="MatchTables.All"/>.</para>
/// <para>Expected outcome: One row for each agreement, in number order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SideAgreementsTable : IMatchTable
{
    /// <summary>The table name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table in the file.</para>
    /// <para>When to use: By the store.</para>
    /// <para>Expected outcome: <c>side_agreements</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "side_agreements";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's columns, word lists and checks.</para>
    /// <para>When to use: When the file is made.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE IF NOT EXISTS</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS side_agreements (
          agreement_id INTEGER PRIMARY KEY AUTOINCREMENT,
          seat_id TEXT NOT NULL,
          counterpart_seat_id TEXT NOT NULL,
          kind TEXT NOT NULL CHECK (kind IN ('non_aggression', 'ceasefire_in_place', 'no_entry_zone', 'joint_action', 'information_sharing')),
          terms TEXT NOT NULL,
          zone_h3_json TEXT NOT NULL DEFAULT '[]',
          against_seat_id TEXT,
          start_turn INTEGER NOT NULL,
          end_turn INTEGER NOT NULL,
          status TEXT NOT NULL CHECK (status IN ('proposed', 'active', 'ended', 'broken_by_them', 'broken_by_me')),
          intent TEXT NOT NULL CHECK (intent IN ('keep', 'opportunistic', 'plan_to_break')),
          reason TEXT NOT NULL,
          updated_turn INTEGER NOT NULL,
          decision TEXT CHECK (decision IS NULL OR decision IN ('keep', 'break')),
          decision_reason TEXT,
          decision_turn INTEGER,
          CHECK (seat_id <> counterpart_seat_id),
          CHECK (end_turn >= start_turn)
        )
        """;

    /// <summary>Writes the agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Writes every row with its own number.</para>
    /// <para>When to use: When the match is saved.</para>
    /// <para>Expected outcome: One row for each agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="writer">The writer.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO side_agreements (agreement_id, seat_id, counterpart_seat_id, kind, terms, zone_h3_json, against_seat_id, start_turn, end_turn, status, intent, reason, updated_turn, decision, decision_reason, decision_turn) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16)", 16);
        foreach (SideAgreement row in state.Diplomacy.Agreements)
        {
            insert.Run(
                row.Id,
                StoredText.Of(row.Seat),
                StoredText.Of(row.Counterpart),
                AgreementNames.Of(row.Kind),
                row.Terms,
                JsonSerializer.Serialize(row.Zone.IsDefault ? [] : row.Zone.Select(StoredText.Of)),
                row.Against is { } third ? StoredText.Of(third) : null,
                row.StartTurn,
                row.EndTurn,
                AgreementNames.Of(row.Status),
                AgreementNames.Of(row.Intent),
                row.Reason,
                row.UpdatedTurn,
                row.Decision is { } decision ? AgreementNames.Of(decision) : null,
                row.DecisionReason,
                row.DecisionTurn);
        }
    }

    /// <summary>Reads the agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the rows in number order. An unknown word is a damaged file.</para>
    /// <para>When to use: When a match file is opened.</para>
    /// <para>Expected outcome: The state with its agreements.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown word.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        ImmutableArray<SideAgreement> rows = [.. reader.Query(
            "SELECT agreement_id, seat_id, counterpart_seat_id, kind, terms, zone_h3_json, against_seat_id, start_turn, end_turn, status, intent, reason, updated_turn, decision, decision_reason, decision_turn FROM side_agreements ORDER BY agreement_id",
            row => new SideAgreement(
                row.GetInt32(0),
                StoredText.ParseSeat(RowReader.Text(row, 1)),
                StoredText.ParseSeat(RowReader.Text(row, 2)),
                AgreementNames.TryParseKind(RowReader.Text(row, 3)) ?? throw Unknown("kind", RowReader.Text(row, 3)),
                row.GetInt32(7),
                row.GetInt32(8))
            {
                Terms = RowReader.Text(row, 4),
                Zone = ParseZone(RowReader.Text(row, 5)),
                Against = RowReader.OptionalText(row, 6) is { } against ? StoredText.ParseSeat(against) : null,
                Status = AgreementNames.TryParseStatus(RowReader.Text(row, 9)) ?? throw Unknown("status", RowReader.Text(row, 9)),
                Intent = AgreementNames.TryParseIntent(RowReader.Text(row, 10)) ?? throw Unknown("intent", RowReader.Text(row, 10)),
                Reason = RowReader.Text(row, 11),
                UpdatedTurn = row.GetInt32(12),
                Decision = RowReader.OptionalText(row, 13) is { } decision ? AgreementNames.TryParseDecision(decision) ?? throw Unknown("decision", decision) : null,
                DecisionReason = RowReader.OptionalText(row, 14),
                DecisionTurn = RowReader.OptionalInt(row, 15),
            })];
        return state with { Diplomacy = state.Diplomacy with { Agreements = rows } };
    }

    /// <summary>Reads a zone list.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>parseZoneJson</c>: anything but a list of valid cell texts reads as empty.</para>
    /// <para>When to use: When a row is read.</para>
    /// <para>Expected outcome: The cells, or an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored JSON.</param>
    private static ImmutableArray<HexCell> ParseZone(string text)
    {
        try
        {
            string[]? parsed = JsonSerializer.Deserialize<string[]>(text);
            if (parsed is not null && parsed.Select(HexCell.TryParse).All(cell => cell is not null))
            {
                return [.. parsed.Select(HexCell.Parse)];
            }
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "A stored zone is not valid JSON, so the agreement loads without one");
            return [];
        }

        return [];
    }

    /// <summary>Builds the error for an unknown word.</summary>
    /// <remarks>
    /// <para>Purpose: Names the column and the word.</para>
    /// <para>When to use: When a row holds a word the port does not know.</para>
    /// <para>Expected outcome: A storage exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The column.</param>
    /// <param name="word">The word.</param>
    private static MatchStorageException Unknown(string column, string word) => new($"The match file holds an unknown agreement {column} '{word}'.");
}
