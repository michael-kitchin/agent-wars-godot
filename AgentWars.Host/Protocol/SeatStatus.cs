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
public sealed record SeatStatus(SeatId Seat, SeatKind Kind, string Nickname, SeatPhase Phase)
{
    /// <summary>Whether the stand-in commander plays the seat for a player who is away. The kind stays human, as every other client sees the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the clients mark the seat and count it as a commander that plans, and not as a person who has yet to press Ready.</para>
    /// <para>When to use: Read by the clients when they show a seat.</para>
    /// <para>Expected outcome: False for every seat but one that the stand-in plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsStandIn { get; init; }
}
