using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Notes;

/// <summary>Writes the Side Records section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideCombatRecordText.ts</c>, <c>sideCombatRecordRead.ts</c> and the records block of <c>ordersMessagesBlock.ts</c> for a match without side messages: what each other side destroyed of the reader's units and the reverse, counted by the game.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text, or null when there is no record to show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideRecordsSection
{
    /// <summary>The closing sentence of the section.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the reader that the records are counted by the game from the loss lines and are not claims by any side.</para>
    /// <para>When to use: By Build, after the side lines.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Footer = "Each record is counted by the game from the loss lines in Recent Turn Notes. It is not a claim by any side.";

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Writes one line for each other active seat, in roster order, then the paragraph about the sides whose automatic fire the reader holds.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section at the top level, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="battleRows">The battle loss rows of the match.</param>
    public static string? Build(CommanderView view, IEnumerable<BattleLossRow> battleRows)
    {
        ArgumentNullException.ThrowIfNull(view);
        ImmutableArray<CombatRecordTurn> turns = TurnNoteHistory.CombatRecordTurns(view.State.Seats.First(seat => seat.Id == view.Seat).Memory.TurnNotes, view.State.TurnNumber, battleRows);
        MatchSeat[] others = [.. view.State.Seats.Where(seat => seat.IsActive && seat.Id != view.Seat)];
        SideCombatRecordSet? set = SideCombatRecords.Build(Owner.Of(view.Seat), others.Select(seat => Owner.Of(seat.Id)), turns);
        MatchSeat reader = view.State.Seats.First(seat => seat.Id == view.Seat);
        string? hold = HoldText(view, reader, set);
        if (set is null)
        {
            return hold is null ? null : $"{HeadingText.TopLevel(SideSectionHeadings.SideRecords)}\n\n{hold}";
        }

        List<string> lines = [];
        foreach (MatchSeat seat in view.State.Seats)
        {
            if (set.Records.FirstOrDefault(record => record.Side == Owner.Of(seat.Id)) is { } record && seat.Id != view.Seat)
            {
                lines.Add($"- {seat.Home.DisplayName} ({seat.Code}): {Text(record, seat.Code.ToString(), set.FirstTurn, set.LastTurn)}");
            }
        }

        if (lines.Count == 0 && hold is null)
        {
            return null;
        }

        List<string> parts = [HeadingText.TopLevel(SideSectionHeadings.SideRecords)];
        if (lines.Count > 0)
        {
            parts.Add(string.Join('\n', lines));
            parts.Add(Footer);
        }

        if (hold is not null)
        {
            parts.Add(hold);
        }

        return string.Join("\n\n", parts);
    }

    /// <summary>Writes the paragraph about the sides whose automatic fire the reader holds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's buildHoldAutomaticFireAgainstText for a strategic consultation: the list, and a line for each listed side whose ranged, air or missile attacks destroyed units since it was listed.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The paragraph, or null when the reader holds fire against no side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="reader">The seat that reads.</param>
    /// <param name="set">The records, or null when there are no turns.</param>
    private static string? HoldText(CommanderView view, MatchSeat reader, SideCombatRecordSet? set)
    {
        List<(MatchSeat Seat, int? Struck)> listed = [];
        foreach (MatchSeat seat in view.State.Seats.Where(seat => seat.Id != view.Seat))
        {
            if (reader.Memory.SparedSides.IsDefaultOrEmpty || reader.Memory.SparedSides.FirstOrDefault(spared => spared.Side == seat.Id) is not { } spared)
            {
                continue;
            }

            int? struck = set?.Records.FirstOrDefault(record => record.Side == Owner.Of(seat.Id))?.LatestTurnStruckYou;
            listed.Add((seat, struck is { } turn && turn >= spared.ListedTurn ? turn : null));
        }

        if (listed.Count == 0)
        {
            return null;
        }

        string Name(MatchSeat seat) => $"{seat.Home.DisplayName} ({seat.Code})";
        return string.Join('\n',
        [
            $"Holding automatic fire: your units do not fire on their own at {string.Join(", ", listed.Select(row => Name(row.Seat)))}. They still return fire, and an attack you order against a listed side still fires. Change the list with \"holdAutomaticFireAgainst\" in your orders reply.",
            .. listed.Where(row => row.Struck is not null).Select(row => $"{Name(row.Seat)} is on this list, and the game's record shows its ranged, air, or missile attacks destroyed units of yours since you listed it, last on turn {row.Struck}."),
        ]);
    }

    /// <summary>Writes the record of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's formatSideCombatRecord.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The sentence group after the side's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    /// <param name="code">The side's code.</param>
    /// <param name="firstTurn">The first turn counted.</param>
    /// <param name="lastTurn">The last turn counted.</param>
    public static string Text(SideCombatRecord record, string code, int firstTurn, int lastTurn)
    {
        ArgumentNullException.ThrowIfNull(record);
        string prefix = firstTurn == lastTurn ? $"Record, turn {firstTurn}:" : $"Record, turns {firstTurn} to {lastTurn}:";
        if (record.DestroyedOfYours.Total == 0 && record.DestroyedOfTheirs.Total == 0)
        {
            return $"{prefix} no losses either way.";
        }

        return $"{prefix} {Theirs(record.DestroyedOfYours, code, record.LatestTurnDestroyedYours)} {Yours(record.DestroyedOfTheirs, code)}";
    }

    /// <summary>Writes what the other side destroyed of the reader's units.</summary>
    /// <remarks>
    /// <para>Purpose: Splits the reader's losses to one side by who attacked first.</para>
    /// <para>When to use: By Text.</para>
    /// <para>Expected outcome: A sentence with the count and its latest turn, or that the side destroyed none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The loss counts.</param>
    /// <param name="code">The other side's code.</param>
    /// <param name="latestTurn">The latest turn of such a loss.</param>
    private static string Theirs(CombatLossCounts counts, string code, int? latestTurn) =>
        counts.Total == 0
            ? $"{code} destroyed none of your units."
            : $"{code} destroyed {counts.Total} of your units (latest turn {latestTurn}): {Parts(counts, $"when {code} attacked", "when you attacked")}.";

    /// <summary>Writes what the reader destroyed of the other side's units.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors Theirs with the roles swapped.</para>
    /// <para>When to use: By Text.</para>
    /// <para>Expected outcome: A sentence with the count, or that the reader destroyed none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The loss counts.</param>
    /// <param name="code">The other side's code.</param>
    private static string Yours(CombatLossCounts counts, string code) =>
        counts.Total == 0
            ? "You destroyed none of theirs."
            : $"You destroyed {counts.Total} of theirs: {Parts(counts, "when you attacked", $"when {code} attacked")}.";

    /// <summary>Lists how a set of losses came about.</summary>
    /// <remarks>
    /// <para>Purpose: Breaks a total into who attacked, close combat and other causes, and leaves out the zero counts.</para>
    /// <para>When to use: By Theirs and Yours.</para>
    /// <para>Expected outcome: A comma separated list such as "2 when you attacked, 1 in close combat or battle".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The loss counts.</param>
    /// <param name="responsibleAttacked">The words for losses where the responsible side attacked.</param>
    /// <param name="victimAttacked">The words for losses where the victim attacked.</param>
    private static string Parts(CombatLossCounts counts, string responsibleAttacked, string victimAttacked) =>
        string.Join(", ", new[] { (counts.ResponsibleAttacked, responsibleAttacked), (counts.VictimAttacked, victimAttacked), (counts.CloseCombat, "in close combat or battle"), (counts.Other, "in other ways") }.Where(part => part.Item1 > 0).Select(part => $"{part.Item1} {part.Item2}"));
}
