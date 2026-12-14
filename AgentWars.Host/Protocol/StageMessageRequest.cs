using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>Writes a message that goes out when the turn resolves.</summary>
/// <remarks>
/// <para>Purpose: A player's message to one side, or to Public, which every human reads. A new draft to the same recipient replaces the old one.</para>
/// <para>When to use: While the seat is planning. Take Ready back first when the seat is Ready.</para>
/// <para>Expected outcome: A new view for the sender's own client only, or a rejection. The sender is always the seat that the connection holds, so the request names no sender.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the message is written in.</param>
/// <param name="To">The recipient, or null for Public. A request that leaves the field out is unreadable, so a forgotten recipient is never Public.</param>
/// <param name="Text">The text. It is cleaned and cut to 280 characters.</param>
public sealed record StageMessageRequest(int TurnNumber, SeatId? To, string Text) : ClientMessage;
