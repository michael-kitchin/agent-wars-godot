using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Charts;

/// <summary>The rules of the agreement strip.</summary>
/// <remarks>
/// <para>Purpose: Ports agreementStrip of the reference. A column for turn T shows the agreements as they stood when turn T resolved, because a version is recorded under the turn that made it, so the latest version at or before T is the one in force. A side counts as in the match until its knockout turn.</para>
/// <para>When to use: By the charts dialog.</para>
/// <para>Expected outcome: Pure functions of a snapshot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementStripRules
{
    /// <summary>Builds the strip.</summary>
    /// <remarks>
    /// <para>Purpose: A row for each AI commander other than the filtered counterpart, in side order, and a cell for each recorded turn.</para>
    /// <para>When to use: When the strip draws or the filter changes.</para>
    /// <para>Expected outcome: One cell for each turn in each row.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="filter">The filter.</param>
    /// <param name="displayText">Replaces side codes in a text.</param>
    /// <returns>The strip.</returns>
    public static AgreementStripData Build(ChartsSnapshot snapshot, AgreementStripFilter filter, Func<string, string> displayText)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(displayText);
        ImmutableArray<int> turns = [.. snapshot.Turns.Select(turn => turn.TurnNumber)];
        return new AgreementStripData(
            turns,
            [
                .. snapshot.Seats
                    .Where(seat => seat.IsAi && seat.Seat != filter.With)
                    .OrderBy(seat => seat.Seat.Number)
                    .Select(seat => new AgreementStripRow(seat.Seat, [.. turns.Select(turn => Cell(snapshot, seat.Seat, turn, filter, displayText))])),
            ]);
    }

    /// <summary>Tells how an agreement stood in a column.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses <see cref="AgreementRules.Standing"/> with the latest version in force and with the counterpart active while both sides are in the match.</para>
    /// <para>When to use: By the cells, and by tests.</para>
    /// <para>Expected outcome: The standing, or null when no version is in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="entry">The agreement.</param>
    /// <param name="turn">The column's turn.</param>
    /// <returns>The version and its standing, or null.</returns>
    public static (AgreementVersion Version, AgreementStanding Standing)? AgreementStandingAt(ChartsSnapshot snapshot, AgreementHistoryEntry entry, int turn)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(entry);
        AgreementVersion? version = entry.Versions.Where(candidate => candidate.TurnNumber <= turn).OrderBy(candidate => candidate.TurnNumber).LastOrDefault();
        if (version is null)
        {
            return null;
        }

        bool bothIn = InMatch(snapshot, entry.Entry.Counterpart, turn) && InMatch(snapshot, entry.Entry.Seat, turn);
        AgreementStanding standing = AgreementRules.Standing(version.Status, version.EndTurn, turn, bothIn);
        return standing is AgreementStanding.Active or AgreementStanding.Proposed ? (version, standing) : null;
    }

    /// <summary>Tells whether a side is in the match at a turn.</summary>
    /// <remarks>
    /// <para>Purpose: A side is in until the turn it was knocked out.</para>
    /// <para>When to use: By <see cref="AgreementStandingAt"/>.</para>
    /// <para>Expected outcome: False for an unknown side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool InMatch(ChartsSnapshot snapshot, SeatId seat, int turn) =>
        snapshot.Seats.FirstOrDefault(candidate => candidate.Seat == seat) is { } found && (found.OutTurn is not { } outTurn || turn <= outTurn);

    /// <summary>Builds one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the agreements that pass the filter and stand open in the turn.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Active agreements first, then by number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static AgreementCell Cell(ChartsSnapshot snapshot, SeatId keeper, int turn, AgreementStripFilter filter, Func<string, string> displayText)
    {
        ImmutableArray<AgreementCellItem> items =
        [
            .. snapshot.Agreements
                .Where(entry => entry.Entry.Seat == keeper)
                .Where(entry => filter.Kind is null || entry.Entry.Kind == filter.Kind)
                .Where(entry => filter.With is null || entry.Entry.Counterpart == filter.With)
                .Select(entry => (Entry: entry, State: AgreementStandingAt(snapshot, entry, turn)))
                .Where(pair => pair.State is not null)
                .Select(pair => Item(snapshot, pair.Entry, pair.State!.Value.Version, pair.State.Value.Standing, turn, displayText))
                .OrderBy(item => item.Standing == AgreementStanding.Active ? 0 : 1)
                .ThenBy(item => item.Id),
        ];
        return new AgreementCell(
            items.Count(item => item.Standing == AgreementStanding.Active),
            items.Count(item => item.Standing == AgreementStanding.Proposed),
            items.Any(item => item.Breached),
            items.Any(item => item.Standing == AgreementStanding.Active && item.CounterpartRecord.Kind == CounterpartRecordKind.None),
            items);
    }

    /// <summary>Builds one agreement of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the attack and break facts of the column's own turn and the counterpart's record.</para>
    /// <para>When to use: By <see cref="Cell"/>.</para>
    /// <para>Expected outcome: Units destroyed count only while the agreement is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static AgreementCellItem Item(ChartsSnapshot snapshot, AgreementHistoryEntry entry, AgreementVersion version, AgreementStanding standing, int turn, Func<string, string> displayText)
    {
        int units = standing == AgreementStanding.Active ? entry.Attacks.Where(attack => attack.TurnNumber == turn).Sum(attack => attack.Units) : 0;
        bool decidedBreak = entry.Verdicts.Any(verdict => verdict.TurnNumber == turn && verdict.Decision == AgreementDecision.Break);
        return new AgreementCellItem
        {
            Id = entry.Entry.Id,
            Counterpart = entry.Entry.Counterpart,
            Against = entry.Entry.Against,
            Kind = entry.Entry.Kind,
            StartTurn = entry.Entry.StartTurn,
            EndTurn = version.EndTurn,
            Standing = standing,
            Intent = version.Intention.Intent,
            Terms = displayText(version.Terms),
            ZoneCodes = [.. version.Zone.Select(cell => cell.ToString())],
            LatestDecision = entry.Verdicts.Where(verdict => verdict.TurnNumber <= turn).OrderBy(verdict => verdict.TurnNumber).LastOrDefault(),
            UnitsDestroyedByAttack = units,
            DecidedBreakThisTurn = decidedBreak,
            Breached = standing == AgreementStanding.Active && (units > 0 || decidedBreak),
            CounterpartRecord = CounterpartRecordAt(snapshot, entry, turn),
        };
    }

    /// <summary>Finds how the counterpart records an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: A human counterpart records nothing. An AI counterpart matches when it keeps an open agreement of the same kind with the keeper.</para>
    /// <para>When to use: By <see cref="Item"/>.</para>
    /// <para>Expected outcome: One of the three states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static CounterpartRecord CounterpartRecordAt(ChartsSnapshot snapshot, AgreementHistoryEntry entry, int turn)
    {
        if (snapshot.Seats.FirstOrDefault(seat => seat.Seat == entry.Entry.Counterpart) is not { IsAi: true })
        {
            return new CounterpartRecord(CounterpartRecordKind.NotApplicable, null, null);
        }

        foreach (AgreementHistoryEntry other in snapshot.Agreements.Where(other => other.Entry.Seat == entry.Entry.Counterpart && other.Entry.Counterpart == entry.Entry.Seat && other.Entry.Kind == entry.Entry.Kind))
        {
            if (AgreementStandingAt(snapshot, other, turn) is { } state)
            {
                return new CounterpartRecord(CounterpartRecordKind.Match, other.Entry.Id, state.Standing);
            }
        }

        return new CounterpartRecord(CounterpartRecordKind.None, null, null);
    }
}
