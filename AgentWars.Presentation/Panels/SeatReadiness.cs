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
public readonly record struct SeatReadiness(SeatId Seat, SeatKind Kind, bool IsReady, bool IsKnockedOut);
