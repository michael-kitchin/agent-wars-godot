using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>Takes back a message that has not gone out.</summary>
/// <remarks>
/// <para>Purpose: Lets a player change their mind until the turn resolves.</para>
/// <para>When to use: While the seat is planning. Take Ready back first when the seat is Ready.</para>
/// <para>Expected outcome: A new view for the sender's own client only. Cancelling a draft that is not there changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the message was written in.</param>
/// <param name="To">The recipient of the draft, or null for Public. A request that leaves the field out is unreadable.</param>
public sealed record CancelMessageRequest(int TurnNumber, SeatId? To) : ClientMessage;
