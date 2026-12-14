using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>One seat's talk, ready to run.</summary>
/// <remarks>
/// <para>Purpose: Lets a round start every talk without knowing how a commander makes its request.</para>
/// <para>When to use: The host makes one for each AI seat that talks in a round.</para>
/// <para>Expected outcome: Run, with the token of the round, gives the seat's result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that talks.</param>
/// <param name="Run">Runs the talk. It gets the token that the round cancels at its limit.</param>
public sealed record TalkJob(SeatId Seat, Func<CancellationToken, Task<TalkResult>> Run);
