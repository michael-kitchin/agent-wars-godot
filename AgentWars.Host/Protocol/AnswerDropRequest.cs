using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The host's answer to what a dropped player's seat should do.</summary>
/// <remarks>
/// <para>Purpose: Ends the question that a drop raises under Pause and ask the host, and settles a battle that waits for a dropped player.</para>
/// <para>When to use: By the person in control, and on a dedicated host by any seated player once two minutes passed with no answer, for a seat named in <see cref="PauseUpdate"/>.</para>
/// <para>Expected outcome: The question closes at once. Wait keeps the match paused until the player returns. Standing orders play the seat's orders until the player returns, and take the seat out of a battle that waits for it. A rejection when the sender may not answer, the seat is not away, or the stand-in is not set up.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat whose player dropped.</param>
/// <param name="Answer">What to do for the seat.</param>
public sealed record AnswerDropRequest(SeatId Seat, DropAnswer Answer) : ClientMessage;
