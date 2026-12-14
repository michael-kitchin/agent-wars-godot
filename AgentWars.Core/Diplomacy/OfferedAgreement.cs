using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>One agreement entry of a commander's reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkReplyAgreement</c>. A number of 0 offers a new agreement, and any other number names one of the commander's own.</para>
/// <para>When to use: When a parsed reply is recorded.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number of an agreement of the commander, or 0 for a new one.</param>
/// <param name="With">The partner.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Terms">The terms, cleaned.</param>
/// <param name="ZoneCodes">The hex codes of a no-entry zone.</param>
/// <param name="Against">The third side of a joint action, or null.</param>
/// <param name="EndTurn">The last turn that the commander asks for.</param>
/// <param name="Status">The status.</param>
/// <param name="Intent">The intent.</param>
/// <param name="Reason">The reason.</param>
public sealed record OfferedAgreement(int Id, SeatId With, AgreementKind Kind, string Terms, ImmutableArray<string> ZoneCodes, SeatId? Against, int EndTurn, AgreementStatus Status, AgreementIntent Intent, string Reason);
