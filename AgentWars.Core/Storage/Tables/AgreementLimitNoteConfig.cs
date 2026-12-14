using System.Text.Json.Nodes;
using System.Text.Json;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>Stores what each commander was told about entries it could not record.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementLimitNotes.ts</c>: one <c>game_config</c> key for each seat with a note.</para>
/// <para>When to use: Registered in <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: A key for each note, with its JSON text. A damaged value reads as no note.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class AgreementLimitNoteConfig : IConfigGroup
{
    /// <summary>The start of every key.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_AGREEMENT_LIMIT_NOTE_KEY_PREFIX</c>.</para>
    /// <para>When to use: When a key is made or recognised.</para>
    /// <para>Expected outcome: <c>side_agreement_limit_note_</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Prefix = "side_agreement_limit_note_";

    /// <summary>Writes the notes.</summary>
    /// <remarks>
    /// <para>Purpose: Writes one compact JSON value for each note, in the reference's key order.</para>
    /// <para>When to use: When the match is saved.</para>
    /// <para>Expected outcome: A key for each note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (AgreementLimitNote note in state.Diplomacy.LimitNotes)
        {
            var entries = new JsonArray();
            foreach (NotRecordedAgreement entry in note.Entries)
            {
                entries.Add(new JsonObject
                {
                    ["cause"] = AgreementNames.Of(entry.Cause),
                    ["kind"] = AgreementNames.Of(entry.Kind),
                    ["counterpartSeatId"] = StoredText.Of(entry.Counterpart),
                    ["cap"] = entry.Cap,
                });
            }

            var value = new JsonObject { ["turnNumber"] = note.TurnNumber, ["entries"] = entries };
            yield return new(Prefix + StoredText.Of(note.Seat), value.ToJsonString());
        }
    }

    /// <summary>Reads the notes.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each key with the prefix. A value that does not parse, or has no usable entry, reads as no note.</para>
    /// <para>When to use: When a match file is opened.</para>
    /// <para>Expected outcome: The state with its notes, sorted by seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The stored keys.</param>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        List<AgreementLimitNote> notes = [];
        foreach (KeyValuePair<string, string> pair in values.Where(pair => pair.Key.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            if (SeatId.TryParse(pair.Key[Prefix.Length..]) is { } seat && Parse(seat, pair.Value) is { } note)
            {
                notes.Add(note);
            }
        }

        return state with { Diplomacy = state.Diplomacy with { LimitNotes = [.. notes.OrderBy(note => note.Seat.Number)] } };
    }

    /// <summary>Parses one note.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the guards of <c>readSideAgreementLimitNote</c>.</para>
    /// <para>When to use: When a key is read.</para>
    /// <para>Expected outcome: The note, or null when the value is damaged or holds no usable entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the key.</param>
    /// <param name="text">The stored JSON.</param>
    private static AgreementLimitNote? Parse(SeatId seat, string text)
    {
        try
        {
            if (JsonNode.Parse(text) is not JsonObject root || root["turnNumber"] is not JsonValue turnValue || !turnValue.TryGetValue(out int turn) || root["entries"] is not JsonArray array)
            {
                return null;
            }

            List<NotRecordedAgreement> entries = [];
            foreach (JsonNode? node in array)
            {
                if (node is JsonObject entry
                    && entry["cause"] is JsonValue cause && cause.TryGetValue(out string? causeText) && AgreementNames.TryParseCause(causeText) is { } parsedCause
                    && entry["kind"] is JsonValue kind && kind.TryGetValue(out string? kindText) && AgreementNames.TryParseKind(kindText) is { } parsedKind
                    && entry["counterpartSeatId"] is JsonValue other && other.TryGetValue(out string? otherText) && SeatId.TryParse(otherText) is { } counterpart
                    && entry["cap"] is JsonValue cap && cap.TryGetValue(out int capValue))
                {
                    entries.Add(new NotRecordedAgreement(parsedCause, parsedKind, counterpart, capValue));
                }
            }

            return entries.Count > 0 ? new AgreementLimitNote(seat, turn, [.. entries]) : null;
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "A stored note about agreement limits is not valid JSON, so it is left out");
            return null;
        }
    }
}
