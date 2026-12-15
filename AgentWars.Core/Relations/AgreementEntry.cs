using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Relations;

/// <summary>The fixed facts of one agreement.</summary>
/// <remarks>
/// <para>Purpose: Names the agreement that the versions, verdicts and attacks of a history belong to.</para>
/// <para>When to use: Recorded once for each agreement, when it first appears.</para>
/// <para>Expected outcome: An immutable value that never changes after it is recorded.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The agreement's number.</param>
/// <param name="Seat">The commander who recorded it.</param>
/// <param name="Counterpart">The other side.</param>
/// <param name="Kind">The kind of agreement.</param>
/// <param name="StartTurn">The first turn of the agreement.</param>
public sealed record AgreementEntry(int Id, SeatId Seat, SeatId Counterpart, AgreementKind Kind, int StartTurn)
{
    /// <summary>The third side that a joint action is against.</summary>
    /// <remarks>
    /// <para>Purpose: Says who the agreement is aimed at.</para>
    /// <para>When to use: Read by a chart.</para>
    /// <para>Expected outcome: A seat, or null for a kind that has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Against { get; init; }
}
