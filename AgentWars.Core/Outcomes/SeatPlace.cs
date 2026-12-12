using AgentWars.Core.Seats;

namespace AgentWars.Core.Outcomes;

/// <summary>The final place of one seat.</summary>
/// <remarks>
/// <para>Purpose: Holds the seat and its place, where ties share a place.</para>
/// <para>When to use: In a ranking.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Place">The place from 1, which ties share.</param>
public sealed record SeatPlace(SeatId Seat, int Place);
