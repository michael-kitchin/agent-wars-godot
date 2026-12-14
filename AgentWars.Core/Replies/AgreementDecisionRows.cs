using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Replies;

/// <summary>Reads the <c>agreementDecisions</c> field of an orders reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>normalizeAgreementDecisions</c> of the reference.</para>
/// <para>When to use: By the reply reader, while agreements are in play.</para>
/// <para>Expected outcome: The decisions that were usable, and a reason for each entry that was not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AgreementDecisionRows
{
    /// <summary>The longest reason that a decision keeps.</summary>
    private const int ReasonMaxChars = 160;

    /// <summary>Reads the field.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the first entry for each agreement and the first fifteen entries, drops the rest and says why.</para>
    /// <para>When to use: By the reply reader.</para>
    /// <para>Expected outcome: A missing field gives nothing. A field that is not an array gives one reason. A bad entry gives one reason. A repeated number gives one reason. Entries past the limit give one reason in all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field's value, or null when it is missing.</param>
    /// <param name="present">Whether the field is in the reply.</param>
    public static (ImmutableArray<ParsedAgreementDecision> Decisions, ImmutableArray<string> Drops) Read(JsonNode? raw, bool present)
    {
        if (!present)
        {
            return ([], []);
        }

        if (raw is not JsonArray array)
        {
            return ([], ["agreementDecisions dropped: expected an array."]);
        }

        GameLog.Trace("Reading {0} agreement decisions", array.Count);
        List<ParsedAgreementDecision> decisions = [];
        List<string> drops = [];
        HashSet<int> seen = [];
        bool overLimit = false;
        foreach (JsonNode? entry in array)
        {
            if (Row(entry) is not { } row)
            {
                drops.Add("agreementDecisions entry dropped: expected a positive integer id and a decision of keep or break.");
                continue;
            }

            if (seen.Contains(row.Id))
            {
                drops.Add($"agreementDecisions entry dropped: agreement {row.Id} appears more than once.");
                continue;
            }

            if (decisions.Count >= AgreementLimits.MaxDecisions)
            {
                overLimit = true;
                continue;
            }

            seen.Add(row.Id);
            decisions.Add(new ParsedAgreementDecision(row.Id, row.Decision, row.Reason));
        }

        if (overLimit)
        {
            drops.Add($"agreementDecisions dropped: at most {AgreementLimits.MaxDecisions} decisions are read.");
        }

        return ([.. decisions], [.. drops]);
    }

    /// <summary>Reads one entry.</summary>
    /// <remarks>
    /// <para>Purpose: An entry needs an object, a positive whole number below 2 to the power 53 for its id, and exactly "keep" or "break" for its decision.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The entry, or null when it is not usable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    private static (int Id, AgreementDecision Decision, string Reason)? Row(JsonNode? entry)
    {
        if (entry is not JsonObject row || JsValues.Number(row["id"]) is not { } id || id <= 0 || id != Math.Floor(id) || id > 9007199254740991d || id > int.MaxValue)
        {
            return null;
        }

        AgreementDecision? decision = AgreementNames.TryParseDecision(JsValues.Text(row["decision"]));
        return decision is { } found ? ((int)id, found, SideMessageText.Clean(JsValues.Text(row["reason"]) ?? string.Empty, ReasonMaxChars)) : null;
    }
}
