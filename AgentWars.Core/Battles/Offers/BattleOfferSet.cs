using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Battles.Offers;

/// <summary>One hex of the list that a seat is shown at the pause before melee.</summary>
/// <remarks>
/// <para>Purpose: The reference's melee intercept row: the hex, who is on it, and whether a battle can be fought there.</para>
/// <para>When to use: In <see cref="SeatOffer.Rows"/> and <see cref="AiOnlyOffer.Rows"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Candidate">The hex and its parties.</param>
/// <param name="Eligible">Whether the seat may choose to fight a battle on it.</param>
public sealed record OfferRow(MeleeCandidate Candidate, bool Eligible);

/// <summary>What one human seat is offered at the pause before melee.</summary>
/// <remarks>
/// <para>Purpose: The hexes the seat sees where owners meet, and the ones among them that it may fight a battle on.</para>
/// <para>When to use: In <see cref="BattleOfferSet.Seats"/>.</para>
/// <para>Expected outcome: Plain data. A seat that offers no battles has rows and no offered hexes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Rows">Every contested hex the seat sees, in candidate order.</param>
public sealed record SeatOffer(SeatId Seat, ImmutableArray<OfferRow> Rows)
{
    /// <summary>The hexes the seat may choose, in candidate order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's candidate hexes of the pause.</para>
    /// <para>When to use: To check the seat's choice and to widen its view.</para>
    /// <para>Expected outcome: The rows that are eligible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Offered => [.. Rows.Where(row => row.Eligible).Select(row => row.Candidate.Cell)];
}

/// <summary>The AI-only battle that an observed match may fight this turn.</summary>
/// <remarks>
/// <para>Purpose: The reference's AI-only offer: every contested hex as a row, and the one hex of two active AI sides that is chosen.</para>
/// <para>When to use: In <see cref="BattleOfferSet.AiOnly"/>.</para>
/// <para>Expected outcome: Plain data. Only the chosen row is eligible.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">Every contested hex.</param>
/// <param name="Chosen">The chosen hex, or null when none can be fought.</param>
public sealed record AiOnlyOffer(ImmutableArray<OfferRow> Rows, HexCell? Chosen);

/// <summary>The offers of a paused turn.</summary>
/// <remarks>
/// <para>Purpose: Who may fight a battle in which hex before melee: each playing human seat in seat order, or the AI-only choice when no human is playing.</para>
/// <para>When to use: As the result of <see cref="BattleOffers.For"/>.</para>
/// <para>Expected outcome: Plain data. The turn pauses when any seat has an offered hex or an AI-only hex is chosen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seats">The offer of each human seat that is playing and sees a contested hex or may be probed, in seat order.</param>
/// <param name="AiOnly">The AI-only offer, or null when a human is still playing or the setting is off.</param>
public sealed record BattleOfferSet(ImmutableArray<SeatOffer> Seats, AiOnlyOffer? AiOnly)
{
    /// <summary>Whether the turn waits for an answer.</summary>
    /// <remarks>
    /// <para>Purpose: The reference pauses when a human has a hex to fight on, or an AI-only battle was chosen.</para>
    /// <para>When to use: After <see cref="BattleOffers.For"/>.</para>
    /// <para>Expected outcome: True when any seat has an offered hex or the AI-only choice exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Pauses => AiOnly?.Chosen is not null || Seats.Any(seat => !seat.Offered.IsEmpty);
}
