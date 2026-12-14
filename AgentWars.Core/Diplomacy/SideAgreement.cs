using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>One agreement that a commander recorded.</summary>
/// <remarks>
/// <para>Purpose: Ports a row of <c>side_agreements</c>. The agreement is the commander's own record: the terms, zone, third side, reason, intent and decision are its private notes, and no other seat reads them.</para>
/// <para>When to use: In <see cref="MatchDiplomacy.Agreements"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number of the agreement. Prompts show it to the commander, and a player never receives it.</param>
/// <param name="Seat">The commander that recorded it.</param>
/// <param name="Counterpart">The other side.</param>
/// <param name="Kind">The kind.</param>
/// <param name="StartTurn">The first turn.</param>
/// <param name="EndTurn">The last turn.</param>
public sealed record SideAgreement(int Id, SeatId Seat, SeatId Counterpart, AgreementKind Kind, int StartTurn, int EndTurn)
{
    /// <summary>What the sides agreed, in the commander's words.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: The cleaned terms, at most 160 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Terms { get; init; } = string.Empty;

    /// <summary>The hexes that a no-entry zone covers.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: At most 6 hexes. Empty for the other kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Zone { get; init; } = [];

    /// <summary>The third side that a joint action is against.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: A seat, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Against { get; init; }

    /// <summary>The stored status.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: The status. An open agreement can still have expired or lapsed. See <see cref="AgreementRules.Standing"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementStatus Status { get; init; }

    /// <summary>What the commander privately intends.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: The intent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementIntent Intent { get; init; }

    /// <summary>Why the commander made or changed the agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: The cleaned reason, at most 160 characters. The game writes a fixed reason when it ends an agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Reason { get; init; } = string.Empty;

    /// <summary>The turn of the last change.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: A turn number, the start turn at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int UpdatedTurn { get; init; }

    /// <summary>What the commander decided in its last talk.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: Keep, break, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementDecision? Decision { get; init; }

    /// <summary>Why the commander decided.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: The reason, which can be empty, or null when there is no decision.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? DecisionReason { get; init; }

    /// <summary>The turn of the decision.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one column of the stored row.</para>
    /// <para>When to use: Read by the ledger and the prompts of the commander.</para>
    /// <para>Expected outcome: A turn number, or null when there is no decision.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? DecisionTurn { get; init; }
}
