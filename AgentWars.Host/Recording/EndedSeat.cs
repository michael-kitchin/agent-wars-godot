using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Recording;

/// <summary>A seat's place and tally at the end of a match.</summary>
/// <remarks>
/// <para>Purpose: Part of <see cref="MatchEndedFacts"/>.</para>
/// <para>When to use: In the payload of <c>match_ended</c>.</para>
/// <para>Expected outcome: No nickname.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Place">Its place, or null.</param>
/// <param name="Tally">What its commander used.</param>
public sealed record EndedSeat(SeatId Seat, int? Place, CommanderTally Tally);
