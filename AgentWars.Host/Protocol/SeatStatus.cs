using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The public status of one seat, sent to every client.</summary>
/// <remarks>
/// <para>Purpose: Shows who is in the match and who is still planning, which every seat may know.</para>
/// <para>When to use: Sent in each <see cref="SeatViewUpdate"/>, one for each seat.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Kind">Whether it is human or AI.</param>
/// <param name="Nickname">The name shown for it.</param>
/// <param name="Phase">What it is doing this turn.</param>
public sealed record SeatStatus(SeatId Seat, SeatKind Kind, string Nickname, SeatPhase Phase);
