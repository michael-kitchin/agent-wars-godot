using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.Text;

namespace AgentWars.Core.Talk;

/// <summary>One other side, as the table of agreement limits names it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementLimitSide</c> of the reference.</para>
/// <para>When to use: By <see cref="AgreementLimitText.Format"/>.</para>
/// <para>Expected outcome: The seat, its name and its code.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Label">The side's name.</param>
/// <param name="Code">The side's code.</param>
public sealed record AgreementLimitSide(SeatId Seat, string Label, string Code);

/// <summary>The text of the agreement limits of the diplomacy situation.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementLimitText.ts</c> of the reference. The commander reads its limits as a table and its dropped entries as a list.</para>
/// <para>When to use: By the talk prompt, while agreements are in play.</para>
/// <para>Expected outcome: A block with a title, a table of the kinds, the kinds at their limit, the rule for each side, and the entries that the last diplomacy step could not record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementLimitText
{
    /// <summary>Writes the block for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatSideAgreementLimits</c>.</para>
    /// <para>When to use: By the talk prompt.</para>
    /// <para>Expected outcome: The blocks joined with a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The limit rows, one for each offered kind.</param>
    /// <param name="otherSides">The other sides that the seat has.</param>
    /// <param name="note">What the last diplomacy step could not record, or null.</param>
    public static string Format(IReadOnlyList<AgreementLimitRow> rows, IReadOnlyList<AgreementLimitSide> otherSides, AgreementLimitNote? note)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(otherSides);
        GameLog.Trace("Writing the agreement limits for {0} rows", rows.Count);
        string sideList = string.Join(", ", otherSides.Select(side => $"{side.Label} ({side.Code})"));
        string counted = otherSides.Count == 1 ? "1 other side" : $"{otherSides.Count} other sides";
        IReadOnlyList<string> table = MarkdownTables.Lines(
            ["Kind", "Sides allowed at one time", "Sides you hold it with now", "More sides you may add"],
            [.. rows.Select(row =>
            {
                string[] partners = [.. row.Partners.SelectMany(partner => otherSides.Where(side => side.Seat == partner).Select(side => side.Code))];
                return (IReadOnlyList<object?>)[AgreementNames.Of(row.Kind), row.Cap, partners.Length > 0 ? string.Join(", ", partners) : "none", row.FreeCount];
            })]);
        List<string> blocks =
        [
            $"### {DiplomacyRuleText.LimitsTitle}\nYou have {counted} in this match: {sideList}.",
            string.Join('\n', table),
        ];
        string[] atLimit = [.. rows.Where(row => row.FreeCount == 0).Select(row => AgreementNames.Of(row.Kind))];
        if (atLimit.Length > 0)
        {
            blocks.Add($"At their limit now:\n{string.Join('\n', atLimit.Select(kind => $"- {kind}: you hold it with as many sides as allowed. To make it with another side, end one you hold in the same reply."))}");
        }

        blocks.Add($"These are the only kinds of agreement you can record. With any one side you may hold at most {AgreementLimits.MaxOpenPerSide} proposed or active agreements of all kinds together.");
        string[] onePerSide = [.. rows.Where(row => row.OnePerSide).Select(row => AgreementNames.Of(row.Kind))];
        if (onePerSide.Length > 0)
        {
            blocks.Add($"One agreement per side applies to {string.Join(", ", onePerSide)}: when you record a newer one with a side, the game ends the older one.");
        }

        string[] bullets = [.. (note?.Entries ?? []).SelectMany(entry => otherSides.Where(side => side.Seat == entry.Counterpart).Select(side => NotRecordedBullet(note!.TurnNumber, entry, side)))];
        if (bullets.Length > 0)
        {
            blocks.Add($"### {DiplomacyRuleText.NotRecordedTitle}\n{string.Join('\n', bullets)}");
        }

        return string.Join("\n\n", blocks);
    }

    /// <summary>Writes the bullet for one entry that was not recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>notRecordedBullet</c>. A kind that the match does not allow is not named.</para>
    /// <para>When to use: By <see cref="Format"/>.</para>
    /// <para>Expected outcome: The bullet for an unavailable kind, or for a cap that was passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn of the note.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="side">The other side of the entry.</param>
    private static string NotRecordedBullet(int turnNumber, NotRecordedAgreement entry, AgreementLimitSide side)
    {
        string named = $"{side.Label} ({side.Code})";
        if (entry.Cause == NotRecordedCause.KindUnavailable)
        {
            return $"- Turn {turnNumber}: an agreement with {named} was not recorded, because its kind cannot be used in this match.";
        }

        string kind = AgreementNames.Of(entry.Kind);
        string sides = entry.Cap == 1 ? "1 side" : $"{entry.Cap} sides";
        return $"- Turn {turnNumber}: {kind} with {named} was not recorded. You may hold {kind} with at most {sides} at one time.";
    }
}
