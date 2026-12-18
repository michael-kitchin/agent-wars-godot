using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The host seat gives a human seat that never came back to an AI commander.</summary>
/// <remarks>
/// <para>Purpose: Lets a match that was loaded go on when a person who played a seat before the save does not come back, so the others do not wait for that seat for ever.</para>
/// <para>When to use: By the host seat, in a match that was loaded and is still played, while some human seat has not been claimed since the load.</para>
/// <para>Expected outcome: The seat becomes an AI seat with a scripted commander, remembers its former player, and plans from the turn that is open. A request that does not fit is refused with <see cref="RejectionReason.SeatCannotBeHandedOver"/> and one sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The human seat to hand over.</param>
public sealed record HandSeatToAiRequest(SeatId Seat) : ClientMessage;
