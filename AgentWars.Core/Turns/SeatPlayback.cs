using AgentWars.Core.Seats;

namespace AgentWars.Core.Turns;

/// <summary>The playback of one seat.</summary>
/// <remarks>
/// <para>Purpose: Pairs a seat with its own playback of a turn.</para>
/// <para>When to use: In <see cref="TurnResult.Playbacks"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Playback">What it may watch.</param>
public sealed record SeatPlayback(SeatId Seat, TurnPlayback Playback);
