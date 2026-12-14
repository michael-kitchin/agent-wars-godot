using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>One entry of a reply that was not recorded because of a limit.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementNotRecorded</c>.</para>
/// <para>When to use: In <see cref="AgreementLimitNote.Entries"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cause">Why the entry was not recorded.</param>
/// <param name="Kind">The kind of the entry.</param>
/// <param name="Counterpart">The other side of the entry.</param>
/// <param name="Cap">The cap that applied.</param>
public sealed record NotRecordedAgreement(NotRecordedCause Cause, AgreementKind Kind, SeatId Counterpart, int Cap);
