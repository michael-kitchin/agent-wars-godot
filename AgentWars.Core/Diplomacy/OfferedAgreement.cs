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
public sealed record OfferedAgreement
{
    /// <summary>The number of an agreement of the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a change from a new offer.</para>
    /// <para>When to use: By the recording of the entry.</para>
    /// <para>Expected outcome: 0 for a new agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Id { get; init; }

    /// <summary>The partner.</summary>
    /// <remarks>
    /// <para>Purpose: The other side of the agreement.</para>
    /// <para>When to use: By the recording of the entry.</para>
    /// <para>Expected outcome: A side that the commander may write to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId With { get; init; }

    /// <summary>The kind.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the rules that the entry must follow.</para>
    /// <para>When to use: By the recording of the entry.</para>
    /// <para>Expected outcome: One of the known kinds, offered in this match or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementKind Kind { get; init; }

    /// <summary>The terms, cleaned.</summary>
    /// <remarks>
    /// <para>Purpose: What the commander says was agreed.</para>
    /// <para>When to use: By the recording of the entry. Never log it.</para>
    /// <para>Expected outcome: Never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Terms { get; init; }

    /// <summary>The hex codes of a no-entry zone.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hexes as the model wrote them.</para>
    /// <para>When to use: For a no-entry zone.</para>
    /// <para>Expected outcome: Empty for every other kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> ZoneCodes { get; init; }

    /// <summary>The third side of a joint action.</summary>
    /// <remarks>
    /// <para>Purpose: Names the common enemy.</para>
    /// <para>When to use: For a joint action.</para>
    /// <para>Expected outcome: Null for every other kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Against { get; init; }

    /// <summary>The last turn that the commander asks for.</summary>
    /// <remarks>
    /// <para>Purpose: The recording limits it to the span of the kind.</para>
    /// <para>When to use: By the recording of the entry.</para>
    /// <para>Expected outcome: Any whole number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EndTurn { get; init; }

    /// <summary>The status that the commander reports.</summary>
    /// <remarks>
    /// <para>Purpose: Tells an offer from a deal that stands or has ended.</para>
    /// <para>When to use: By the recording of the entry.</para>
    /// <para>Expected outcome: One of the known statuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementStatus Status { get; init; }

    /// <summary>The commander's private intent.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether it means to keep the deal.</para>
    /// <para>When to use: By the recording of the entry. No other side is told it.</para>
    /// <para>Expected outcome: One of the known intents.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementIntent Intent { get; init; }

    /// <summary>The reason.</summary>
    /// <remarks>
    /// <para>Purpose: The commander's private note about the entry.</para>
    /// <para>When to use: By the recording of the entry. Never log it.</para>
    /// <para>Expected outcome: Cleaned, and possibly empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Reason { get; init; }
}
