using System.Collections.Immutable;

using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The store of recorded agreements.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementStore.ts</c> as pure changes of <see cref="MatchDiplomacy"/>.</para>
/// <para>When to use: When a reply records, updates or decides on an agreement.</para>
/// <para>Expected outcome: New states only; the input is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementRecords
{
    /// <summary>Records a new agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>insertSideAgreement</c>: the number is one more than the last, the update turn is the start turn and there is no decision.</para>
    /// <para>When to use: When a reply offers a new agreement that the limits allow.</para>
    /// <para>Expected outcome: The state with the agreement, and the agreement as stored.</para>
    /// <para>Exceptions: The seat is the counterpart, or the end turn is before the start turn, as the table's checks refuse.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="agreement">The agreement. Its number, update turn and decision are ignored.</param>
    /// <exception cref="ArgumentException">The seat is the counterpart, or the end turn is before the start turn.</exception>
    public static (MatchDiplomacy Diplomacy, SideAgreement Agreement) Insert(MatchDiplomacy diplomacy, SideAgreement agreement)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(agreement);
        if (agreement.Seat == agreement.Counterpart)
        {
            throw new ArgumentException("A side cannot make an agreement with itself.", nameof(agreement));
        }

        if (agreement.EndTurn < agreement.StartTurn)
        {
            throw new ArgumentException("An agreement cannot end before it starts.", nameof(agreement));
        }

        int id = diplomacy.Agreements.Length == 0 ? 1 : diplomacy.Agreements.Max(row => row.Id) + 1;
        SideAgreement stored = agreement with { Id = id, UpdatedTurn = agreement.StartTurn, Decision = null, DecisionReason = null, DecisionTurn = null };
        return (diplomacy with { Agreements = diplomacy.Agreements.Add(stored) }, stored);
    }

    /// <summary>Finds one agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>getSideAgreement</c>.</para>
    /// <para>When to use: When a reply names an agreement by number.</para>
    /// <para>Expected outcome: The agreement, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="id">The number.</param>
    public static SideAgreement? Find(MatchDiplomacy diplomacy, int id) => diplomacy.Agreements.FirstOrDefault(row => row.Id == id);

    /// <summary>Lists the agreements of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listSideAgreementsForSeat</c>.</para>
    /// <para>When to use: When the commander's ledger or a limit is worked out.</para>
    /// <para>Expected outcome: The agreements the seat recorded, in number order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="seat">The seat.</param>
    public static ImmutableArray<SideAgreement> ForSeat(MatchDiplomacy diplomacy, SeatId seat) => [.. diplomacy.Agreements.Where(row => row.Seat == seat).OrderBy(row => row.Id)];

    /// <summary>Changes an agreement, writing only when a field differs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>updateSideAgreement</c>.</para>
    /// <para>When to use: When a reply keeps or changes an agreement of the commander.</para>
    /// <para>Expected outcome: The result, or null for an unknown number. The update turn moves only when something changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="update">The new fields.</param>
    public static AgreementUpdateResult? Update(MatchDiplomacy diplomacy, AgreementUpdate update)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(update);
        if (Find(diplomacy, update.Id) is not { } stored)
        {
            return null;
        }

        bool same = string.Equals(stored.Terms, update.Terms, StringComparison.Ordinal)
            && stored.Zone.SequenceEqual(update.Zone)
            && stored.EndTurn == update.EndTurn
            && stored.Status == update.Status
            && stored.Intent == update.Intent
            && string.Equals(stored.Reason, update.Reason, StringComparison.Ordinal);
        if (same)
        {
            return new AgreementUpdateResult(diplomacy, false, stored.Status, stored);
        }

        SideAgreement changed = stored with { Terms = update.Terms, Zone = update.Zone, EndTurn = update.EndTurn, Status = update.Status, Intent = update.Intent, Reason = update.Reason, UpdatedTurn = update.TurnNumber };
        return new AgreementUpdateResult(Replace(diplomacy, changed), true, stored.Status, changed);
    }

    /// <summary>Stores or replaces the decision on an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>setSideAgreementDecision</c>.</para>
    /// <para>When to use: When a reply keeps or breaks an agreement.</para>
    /// <para>Expected outcome: The new state and true, or the same state and false for an unknown number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="id">The number.</param>
    /// <param name="decision">The decision.</param>
    /// <param name="reason">The reason, which can be empty.</param>
    /// <param name="turnNumber">The turn of the decision.</param>
    public static (MatchDiplomacy Diplomacy, bool Found) SetDecision(MatchDiplomacy diplomacy, int id, AgreementDecision decision, string reason, int turnNumber)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(reason);
        return Find(diplomacy, id) is { } stored
            ? (Replace(diplomacy, stored with { Decision = decision, DecisionReason = reason, DecisionTurn = turnNumber }), true)
            : (diplomacy, false);
    }

    /// <summary>Puts a changed agreement in place of the stored one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of the rows.</para>
    /// <para>When to use: By the changes above.</para>
    /// <para>Expected outcome: A new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="changed">The agreement with the same number.</param>
    private static MatchDiplomacy Replace(MatchDiplomacy diplomacy, SideAgreement changed) =>
        diplomacy with { Agreements = [.. diplomacy.Agreements.Select(row => row.Id == changed.Id ? changed : row)] };
}
