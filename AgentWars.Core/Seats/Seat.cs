namespace AgentWars.Core.Seats;

/// <summary>One seat in a match.</summary>
/// <remarks>
/// <para>Purpose: Holds what is public about a seat. The map side and commander settings come later.</para>
/// <para>When to use: Built by <see cref="SeatList.Create"/> and read by the host and the views.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The seat's neutral ID.</param>
/// <param name="Kind">Whether a person or a commander plays it.</param>
/// <param name="Nickname">The name shown to other seats.</param>
public sealed record Seat(SeatId Id, SeatKind Kind, string Nickname);
