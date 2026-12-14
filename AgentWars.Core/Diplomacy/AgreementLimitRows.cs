using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Reads the limit lines of one commander.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>readSideAgreementLimitRows</c>.</para>
/// <para>When to use: When the prompt of a commander lists what it may agree.</para>
/// <para>Expected outcome: One row for each available kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementLimitRows
{
    /// <summary>Reads the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the agreements that are open on the turn, with a partner that is still in the match.</para>
    /// <para>When to use: When a prompt is built.</para>
    /// <para>Expected outcome: The rows of the kinds that the match offers, or null when the match has no seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander.</param>
    /// <param name="turnNumber">The turn the standing is read on.</param>
    public static ImmutableArray<AgreementLimitRow>? Read(MatchState state, SeatId seat, int turnNumber)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Seats.IsDefaultOrEmpty)
        {
            return null;
        }

        AgreementAvailability availability = AgreementAvailability.Read(state);
        SideAgreement[] open = [.. AgreementRecords.ForSeat(state.Diplomacy, seat).Where(row => AgreementRules.IsOpen(AgreementRules.Standing(row.Status, row.EndTurn, turnNumber, availability.ActiveSeats.Contains(row.Counterpart))))];
        return
        [
            .. availability.Kinds.Select(kind =>
            {
                HashSet<SeatId> held = [.. open.Where(row => row.Kind == kind).Select(row => row.Counterpart)];
                ImmutableArray<SeatId> partners = [.. state.Seats.Select(row => row.Id).Where(held.Contains)];
                int cap = availability.Caps.For(kind);
                return new AgreementLimitRow(kind, cap, partners, Math.Max(0, cap - partners.Length), availability.OnePerSideKinds.Contains(kind));
            }),
        ];
    }
}
