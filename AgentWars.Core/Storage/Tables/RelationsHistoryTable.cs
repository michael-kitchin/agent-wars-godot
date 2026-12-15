using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Relations;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The table of the history of agreements, stances and postures.</summary>
/// <remarks>
/// <para>Purpose: Holds the records of <see cref="RelationsHistory"/> in one table: the kind of record, the turn, two key columns and the record as JSON. Nothing else writes it and it writes nothing else.</para>
/// <para>When to use: Part of every match file, in <see cref="MatchTables"/>.</para>
/// <para>Expected outcome: The history written is the history read back, in the order the recorder keeps.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RelationsHistoryTable : IMatchTable
{
    /// <summary>The kind column's value for a stance record.</summary>
    private const string Stance = "stance";

    /// <summary>The kind column's value for an agreement record.</summary>
    private const string Agreement = "agreement";

    /// <summary>The kind column's value for a version record.</summary>
    private const string Version = "version";

    /// <summary>The kind column's value for a verdict record.</summary>
    private const string Verdict = "verdict";

    /// <summary>The kind column's value for an attack record.</summary>
    private const string Attack = "attack";

    /// <summary>The kind column's value for a posture record.</summary>
    private const string Posture = "posture";

    /// <summary>The name of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table for the delete and create statements.</para>
    /// <para>When to use: By the match tables.</para>
    /// <para>Expected outcome: relations_history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "relations_history";

    /// <summary>The statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: One table for six kinds of record, with a primary key over the first four columns.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: A statement that is safe to run twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => """
        CREATE TABLE IF NOT EXISTS relations_history (
          kind TEXT NOT NULL CHECK (kind IN ('stance', 'agreement', 'version', 'verdict', 'attack', 'posture')),
          turn_number INTEGER NOT NULL,
          key_a TEXT NOT NULL,
          key_b TEXT NOT NULL,
          record_json TEXT NOT NULL,
          PRIMARY KEY (kind, turn_number, key_a, key_b)
        )
        """;

    /// <summary>Writes the history.</summary>
    /// <remarks>
    /// <para>Purpose: Stores every record of the history.</para>
    /// <para>When to use: When the match is saved.</para>
    /// <para>Expected outcome: One row for each record.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="writer">The writer.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(state);
        using RowInsert insert = writer.Insert("INSERT INTO relations_history (kind, turn_number, key_a, key_b, record_json) VALUES ($1, $2, $3, $4, $5)", 5);
        RelationsHistory history = state.Relations;
        foreach (StanceEntry entry in history.Stances)
        {
            insert.Run(Stance, entry.TurnNumber, StoredText.Of(entry.Seat), StoredText.Of(entry.Toward), StoredJson.Write(entry));
        }

        foreach (AgreementEntry entry in history.Agreements)
        {
            insert.Run(Agreement, entry.StartTurn, Number(entry.Id), string.Empty, StoredJson.Write(entry));
        }

        foreach (AgreementVersion version in history.Versions)
        {
            insert.Run(Version, version.TurnNumber, Number(version.Id), string.Empty, StoredJson.Write(version));
        }

        foreach (AgreementVerdict verdict in history.Verdicts)
        {
            insert.Run(Verdict, verdict.TurnNumber, Number(verdict.Id), string.Empty, StoredJson.Write(verdict));
        }

        foreach (AgreementAttack attack in history.Attacks)
        {
            insert.Run(Attack, attack.TurnNumber, Number(attack.Id), string.Empty, StoredJson.Write(attack));
        }

        foreach (PostureEntry entry in history.Postures)
        {
            insert.Run(Posture, entry.TurnNumber, StoredText.Of(entry.Seat), string.Empty, StoredJson.Write(entry));
        }
    }

    /// <summary>Reads the history.</summary>
    /// <remarks>
    /// <para>Purpose: Reads every record back and sorts each list as the recorder keeps it.</para>
    /// <para>When to use: When a match file is loaded.</para>
    /// <para>Expected outcome: The state with its history.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing. A storage exception when a row holds JSON that cannot be read.</para>
    /// </remarks>
    /// <param name="reader">The reader.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <returns>The state with the history.</returns>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(state);
        ILookup<string, string> rows = reader.Query("SELECT kind, record_json FROM relations_history", row => (Kind: RowReader.Text(row, 0), Json: RowReader.Text(row, 1))).ToLookup(row => row.Kind, row => row.Json, StringComparer.Ordinal);
        return state with
        {
            Relations = new RelationsHistory
            {
                Stances = Records<StanceEntry>(rows, Stance),
                Agreements = Records<AgreementEntry>(rows, Agreement),
                Versions = Records<AgreementVersion>(rows, Version),
                Verdicts = Records<AgreementVerdict>(rows, Verdict),
                Attacks = Records<AgreementAttack>(rows, Attack),
                Postures = Records<PostureEntry>(rows, Posture),
            }.Sorted(),
        };
    }

    /// <summary>Reads the records of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: Turns each stored JSON text into a record.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The records, in no set order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The stored texts by kind.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The records.</returns>
    private static ImmutableArray<T> Records<T>(ILookup<string, string> rows, string kind) => [.. rows[kind].Select(StoredJson.Read<T>)];

    /// <summary>Writes a number as a key.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the key column text, whatever the culture.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: The number in invariant digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The number.</param>
    /// <returns>The text.</returns>
    private static string Number(int id) => id.ToString(CultureInfo.InvariantCulture);
}
