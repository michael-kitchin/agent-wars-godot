using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The notes about entries that were not recorded.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementLimitNotes.ts</c> as pure changes of <see cref="MatchDiplomacy"/>.</para>
/// <para>When to use: When a reply is recorded, or a prompt reads the note of a seat.</para>
/// <para>Expected outcome: New states only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementLimitNotes
{
    /// <summary>Reads the note of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readSideAgreementLimitNote</c>.</para>
    /// <para>When to use: When the prompt of the seat is built.</para>
    /// <para>Expected outcome: The note, or null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="seat">The seat.</param>
    public static AgreementLimitNote? Of(MatchDiplomacy diplomacy, SeatId seat) => diplomacy.LimitNotes.FirstOrDefault(note => note.Seat == seat);

    /// <summary>Writes or removes the note of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>writeSideAgreementLimitNote</c>: a missing or empty note removes the stored one.</para>
    /// <para>When to use: After a reply is recorded.</para>
    /// <para>Expected outcome: A state with the note replacing any older one, or without a note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="note">The note, or null.</param>
    public static MatchDiplomacy Write(MatchDiplomacy diplomacy, SeatId seat, AgreementLimitNote? note)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ImmutableArray<AgreementLimitNote> others = [.. diplomacy.LimitNotes.Where(row => row.Seat != seat)];
        return diplomacy with { LimitNotes = note is null || note.Entries.IsDefaultOrEmpty ? others : [.. others.Append(note with { Seat = seat }).OrderBy(row => row.Seat.Number)] };
    }

    /// <summary>Removes every note.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>clearSideAgreementLimitNotes</c>.</para>
    /// <para>When to use: When a new match starts.</para>
    /// <para>Expected outcome: A state with no notes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    public static MatchDiplomacy Clear(MatchDiplomacy diplomacy) => diplomacy with { LimitNotes = [] };
}
