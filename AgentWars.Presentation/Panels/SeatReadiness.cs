using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>What the console and top bar need to know about one seat's readiness.</summary>
/// <remarks>
/// <para>Purpose: This project cannot see the host's seat status, so it takes this small record, and the Godot project converts.</para>
/// <para>When to use: One per seat of the match, from the host's seat statuses and the view's knockouts.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Kind">Whether it is a human or an AI seat.</param>
/// <param name="IsReady">Whether it has pressed Ready this turn.</param>
/// <param name="IsKnockedOut">Whether the view lists it as knocked out. The host's phase says Planning for such a seat, so this decides.</param>
public readonly record struct SeatReadiness(SeatId Seat, SeatKind Kind, bool IsReady, bool IsKnockedOut)
{
    /// <summary>Whether a stand-in commander plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The view shows a stand-in seat as a person's, with a mark, so the kind alone cannot tell that it plans by itself.</para>
    /// <para>When to use: Set from the host's seat status.</para>
    /// <para>Expected outcome: False for every seat of a solo match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsStandIn { get; init; }

    /// <summary>Whether the seat's person is there, away or never came.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat that is away or vacant plays its standing orders and holds nobody up.</para>
    /// <para>When to use: Set from the host's players list.</para>
    /// <para>Expected outcome: Present for every seat of a solo match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatPresence Presence { get; init; }

    /// <summary>Whether the seat plans by itself, as an AI commander or a stand-in does.</summary>
    /// <remarks>
    /// <para>Purpose: Such a seat counts as a commander that plans, not as a human who has yet to press Ready.</para>
    /// <para>When to use: Wherever a count or a wait tells commanders from people.</para>
    /// <para>Expected outcome: True for an AI seat and for a stand-in seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlansItself => Kind == SeatKind.Ai || IsStandIn;

    /// <summary>Whether the turn waits for this person to press Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Only a person who is there holds the turn up.</para>
    /// <para>When to use: Wherever a count or a wait asks who is yet to press Ready.</para>
    /// <para>Expected outcome: True for a human seat that nobody else plays and whose person is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsPerson => Kind == SeatKind.Human && !IsStandIn && Presence == SeatPresence.Present;
}
