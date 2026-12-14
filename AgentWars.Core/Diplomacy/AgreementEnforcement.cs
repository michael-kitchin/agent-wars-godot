using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Ends the agreements that the match no longer allows.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>enforceSideAgreementLimits</c>: for each active seat, a joint action against a side that has left is closed, and then the agreements the caps no longer allow are closed, with the older of two for one partner replaced.</para>
/// <para>When to use: After a knockout, and after the allowances were changed.</para>
/// <para>Expected outcome: A new state and the closed agreements. A second call closes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementEnforcement
{
    /// <summary>Enforces the limits.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the limits from the state as it stands, so a seat that is already marked out counts as gone. Every active seat is checked, humans too, because every seat is a peer.</para>
    /// <para>When to use: After a knockout is applied, or the options are changed.</para>
    /// <para>Expected outcome: The state with the agreements closed by the game on the given turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="cause">Why the limits are enforced.</param>
    /// <param name="turnNumber">The turn on which the agreements close. For a knockout it is the turn that is ending.</param>
    public static AgreementEnforcementResult Enforce(MatchState state, AgreementEnforcementCause cause, int turnNumber)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Enforcing the limits on agreements after {0} on turn {1}", cause, turnNumber);
        AgreementAvailability availability = AgreementAvailability.Read(state);
        MatchDiplomacy diplomacy = state.Diplomacy;
        List<AgreementRecorded> closed = [];
        foreach (SeatId seat in availability.ActiveSeats)
        {
            diplomacy = EnforceForSeat(diplomacy, seat, turnNumber, availability, closed);
        }

        return new AgreementEnforcementResult(state with { Diplomacy = diplomacy }, [.. closed]);
    }

    /// <summary>Lists the open agreements of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the standing, so one with a side that left is not open.</para>
    /// <para>When to use: By the enforcement.</para>
    /// <para>Expected outcome: The open agreements in number order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The agreements.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="availability">What is available.</param>
    private static List<SideAgreement> OpenRows(MatchDiplomacy diplomacy, SeatId seat, int turnNumber, AgreementAvailability availability) =>
        [.. AgreementRecords.ForSeat(diplomacy, seat).Where(row => AgreementRules.IsOpen(AgreementRules.Standing(row.Status, row.EndTurn, turnNumber, availability.ActiveSeats.Contains(row.Counterpart))))];

    /// <summary>Closes what one seat may no longer hold.</summary>
    /// <remarks>
    /// <para>Purpose: First the joint actions against a side that left, then what the caps no longer allow.</para>
    /// <para>When to use: By <see cref="Enforce"/>.</para>
    /// <para>Expected outcome: The agreements after the seat's closures. Each closure is added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The agreements.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="availability">What is available.</param>
    /// <param name="closed">The list of closures.</param>
    private static MatchDiplomacy EnforceForSeat(MatchDiplomacy diplomacy, SeatId seat, int turnNumber, AgreementAvailability availability, List<AgreementRecorded> closed)
    {
        MatchDiplomacy current = diplomacy;
        void Close(SideAgreement row, AgreementCloseCause cause)
        {
            (MatchDiplomacy ended, bool changed) = AgreementGameClose.End(current, row, turnNumber, cause);
            current = ended;
            if (changed)
            {
                closed.Add(new AgreementRecorded(AgreementRecords.Find(current, row.Id)!, row.Status));
            }
        }

        foreach (SideAgreement row in OpenRows(current, seat, turnNumber, availability))
        {
            if (row.Kind == AgreementKind.JointAction && row.Against is { } third && !availability.ActiveSeats.Contains(third))
            {
                Close(row, AgreementCloseCause.NotAllowed);
            }
        }

        List<SideAgreement> remaining = OpenRows(current, seat, turnNumber, availability);
        IReadOnlyList<AgreementClosure> causes = AgreementCapRules.CloseCauses(remaining.Select(row => new AgreementCapRow(row.Id, row.Kind, row.Counterpart, row.StartTurn)), availability.Limits);
        foreach (SideAgreement row in remaining)
        {
            if (causes.FirstOrDefault(entry => entry.Id == row.Id) is { } closure)
            {
                Close(row, closure.Cause);
            }
        }

        return current;
    }
}
