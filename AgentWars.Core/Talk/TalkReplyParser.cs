using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>Reads the reply of a talk.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>parseTalkReply</c>, <c>parseSideAgreementEntries</c> and <c>seatIdForSideCode</c> of the reference. A bad entry drops only itself and is counted.</para>
/// <para>When to use: After a model answered a talk request.</para>
/// <para>Expected outcome: The messages, stances and agreements that were usable, or null when the text holds no JSON object.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkReplyParser
{
    /// <summary>The longest reason of a stance or an agreement.</summary>
    private const int ReasonMaxChars = 160;

    /// <summary>The largest whole number that a JavaScript number holds exactly.</summary>
    private const double MaxSafeInteger = 9007199254740991d;

    /// <summary>Reads a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the text from the first opening brace to the last closing brace and reads it as one object, so text and code fences around it do no harm.</para>
    /// <para>When to use: Once for each talk reply.</para>
    /// <para>Expected outcome: Null when there is no object between braces, when it is not valid JSON, or when it is not an object. Otherwise the parsed reply. With agreements not allowed, the agreements are not read and not counted.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="replyText">The model's text.</param>
    /// <param name="own">The seat that talks.</param>
    /// <param name="addressable">The sides it may write to, with their codes.</param>
    /// <param name="allowAgreements">Whether agreements are offered in this talk.</param>
    public static ParsedTalkReply? Parse(string replyText, SeatId own, IReadOnlyList<(SeatId Seat, string Code)> addressable, bool allowAgreements)
    {
        ArgumentNullException.ThrowIfNull(replyText);
        ArgumentNullException.ThrowIfNull(addressable);
        int start = replyText.IndexOf('{', StringComparison.Ordinal);
        int end = replyText.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        JsonObject? record = ReadObject(replyText[start..(end + 1)]);
        if (record is null)
        {
            return null;
        }

        int dropped = 0;
        List<TalkMessage> messages = [];
        HashSet<SeatId> recipients = [];
        foreach (JsonNode? entry in Entries(record["messages"]))
        {
            JsonObject? row = entry as JsonObject;
            SeatId? to = row is null ? null : SeatFor(row["to"], addressable);
            string text = Clean(row?["text"], HumanDrafts.MaxChars);
            if (to is not { } found || found == own || text.Length == 0 || !recipients.Add(found))
            {
                dropped++;
                continue;
            }

            messages.Add(new TalkMessage(found, text));
        }

        List<TalkStance> stances = [];
        HashSet<SeatId> toward = [];
        foreach (JsonNode? entry in Entries(record["stances"]))
        {
            JsonObject? row = entry as JsonObject;
            SeatId? target = row is null ? null : SeatFor(row["toward"], addressable);
            Stance? stance = row is null ? null : StanceNames.TryParse(JsValues.Text(row["stance"]));
            if (row is null || target is not { } found || found == own || stance is not { } kind || !toward.Add(found))
            {
                dropped++;
                continue;
            }

            stances.Add(new TalkStance(found, kind, Clean(row["reason"], ReasonMaxChars), RelationshipScores.Clean(row["trust"]), RelationshipScores.Clean(row["threat"])));
        }

        (ImmutableArray<OfferedAgreement> agreements, int agreementDrops) = allowAgreements ? Agreements(record["agreements"], own, addressable) : ([], 0);
        GameLog.Debug("Read a talk reply of {0} with {1} messages, {2} stances and {3} agreements, and dropped {4}", own, messages.Count, stances.Count, agreements.Length, dropped + agreementDrops);
        return new ParsedTalkReply([.. messages], [.. stances], agreements, dropped + agreementDrops);
    }

    /// <summary>Finds the side that a code names.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>seatIdForSideCode</c>. The code is trimmed and lowered, and must be the code of one of the sides.</para>
    /// <para>When to use: For every side a reply names.</para>
    /// <para>Expected outcome: The seat, or null for a value that is not text, is empty, or names no side the seat may write to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The value in the reply.</param>
    /// <param name="addressable">The sides it may write to, with their codes.</param>
    public static SeatId? SeatFor(JsonNode? code, IReadOnlyList<(SeatId Seat, string Code)> addressable)
    {
        ArgumentNullException.ThrowIfNull(addressable);
        if (JsValues.Text(code) is not { } text)
        {
            return null;
        }

        string normalized = ReplyJsonText.JsTrim(text).ToLowerInvariant();
        if (normalized.Length == 0)
        {
            return null;
        }

        foreach ((SeatId seat, string known) in addressable)
        {
            if (string.Equals(known, normalized, StringComparison.Ordinal))
            {
                return seat;
            }
        }

        return null;
    }

    /// <summary>Reads text as one JSON object.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the guard of the reference: a value that is not valid, or is not an object, gives no reply.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The object, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text between the first and the last brace.</param>
    private static JsonObject? ReadObject(string text)
    {
        try
        {
            return ReplyJson.ParseNode(text) as JsonObject;
        }
        catch (JsonException)
        {
            // The text of the exception can hold a piece of the reply, so a stand-in is logged.
            GameLog.Error(new JsonException("The text is not valid JSON."), "A talk reply could not be read");
            return null;
        }
    }

    /// <summary>Lists the entries of a field.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>entryList</c>: a field that is not a list has no entries.</para>
    /// <para>When to use: For each list of the reply.</para>
    /// <para>Expected outcome: The items, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The field's value.</param>
    private static JsonArray Entries(JsonNode? value) => value as JsonArray ?? new JsonArray();

    /// <summary>Cleans a text field.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cleanSideMessageText</c> for a value that may not be text.</para>
    /// <para>When to use: For every text of the reply.</para>
    /// <para>Expected outcome: The cleaned text, or an empty text for a value that is not text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The field's value.</param>
    /// <param name="maxChars">The most characters kept.</param>
    private static string Clean(JsonNode? value, int maxChars) => JsValues.Text(value) is { } text ? Replies.SideMessageText.Clean(text, maxChars) : string.Empty;

    /// <summary>Reads the agreement entries.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>parseSideAgreementEntries</c>. Each entry is read alone and a bad one is counted and left out.</para>
    /// <para>When to use: By <see cref="Parse"/> while agreements are offered.</para>
    /// <para>Expected outcome: The usable entries and the number that were not. A field that is not a list gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field's value.</param>
    /// <param name="own">The seat that talks.</param>
    /// <param name="addressable">The sides it may write to, with their codes.</param>
    private static (ImmutableArray<OfferedAgreement> Agreements, int Dropped) Agreements(JsonNode? raw, SeatId own, IReadOnlyList<(SeatId Seat, string Code)> addressable)
    {
        if (raw is not JsonArray list)
        {
            return ([], 0);
        }

        List<OfferedAgreement> kept = [];
        HashSet<int> seen = [];
        int dropped = 0;
        foreach (JsonNode? entry in list)
        {
            if (OneEntry(entry, own, addressable, seen) is { } agreement)
            {
                kept.Add(agreement);
            }
            else
            {
                dropped++;
            }
        }

        return ([.. kept], dropped);
    }

    /// <summary>Reads one agreement entry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>parseOneEntry</c> and its checks in the reference's order: the entry is an object, the number is a safe whole number from 0, the side is one it may write to, and the kind, status and intent are known. The terms are not empty, the end turn is a whole number, a number is not repeated, a joint action names a third side and a no-entry zone names a zone.</para>
    /// <para>When to use: By <see cref="Agreements"/>.</para>
    /// <para>Expected outcome: The agreement, or null for a bad entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <param name="own">The seat that talks.</param>
    /// <param name="addressable">The sides it may write to, with their codes.</param>
    /// <param name="seen">The numbers read so far.</param>
    private static OfferedAgreement? OneEntry(JsonNode? entry, SeatId own, IReadOnlyList<(SeatId Seat, string Code)> addressable, HashSet<int> seen)
    {
        if (entry is not JsonObject row)
        {
            return null;
        }

        double id = row.ContainsKey("id") ? JsValues.Number(row["id"]) ?? -1 : 0;
        if (id < 0 || Math.Floor(id) != id || id > MaxSafeInteger || id > int.MaxValue)
        {
            return null;
        }

        SeatId? with = SeatFor(row["with"], addressable);
        AgreementKind? kind = AgreementNames.TryParseKind(JsValues.Text(row["kind"]));
        AgreementStatus? status = AgreementNames.TryParseStatus(JsValues.Text(row["status"]));
        AgreementIntent? intent = AgreementNames.TryParseIntent(JsValues.Text(row["intent"]));
        string terms = Clean(row["terms"], AgreementLimits.TermsMaxChars);
        double? endTurn = JsValues.Number(row["endTurn"]);
        if (with is not { } partner || partner == own || kind is not { } named || status is not { } state || intent is not { } plan || terms.Length == 0 || endTurn is not { } turn || !double.IsInteger(turn))
        {
            return null;
        }

        if (id > 0 && seen.Contains((int)id))
        {
            return null;
        }

        SeatId? against = null;
        if (named == AgreementKind.JointAction)
        {
            against = SeatFor(row["against"], addressable);
            if (against is not { } third || third == own || third == partner)
            {
                return null;
            }
        }

        ImmutableArray<string> zone = named == AgreementKind.NoEntryZone ? ZoneStrings(row["zone"]) : [];
        if (named == AgreementKind.NoEntryZone && zone.Length == 0)
        {
            return null;
        }

        if (id > 0)
        {
            seen.Add((int)id);
        }

        return new OfferedAgreement
        {
            Id = (int)id,
            With = partner,
            Kind = named,
            Terms = terms,
            ZoneCodes = zone,
            Against = against,
            EndTurn = (int)Math.Clamp(turn, int.MinValue, int.MaxValue),
            Status = state,
            Intent = plan,
            Reason = Clean(row["reason"], ReasonMaxChars),
        };
    }

    /// <summary>Reads the codes of a zone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>zoneStrings</c>: the text items of a list, trimmed, without the empty ones.</para>
    /// <para>When to use: For a no-entry zone.</para>
    /// <para>Expected outcome: The codes, or none when the value is not a list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zone">The field's value.</param>
    private static ImmutableArray<string> ZoneStrings(JsonNode? zone) =>
        zone is JsonArray list ? [.. list.Select(JsValues.Text).OfType<string>().Select(ReplyJsonText.JsTrim).Where(code => code.Length > 0)] : [];
}
