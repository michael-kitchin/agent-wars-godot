using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>One message that a talk reply sends.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkReplyMessage</c> of the reference.</para>
/// <para>When to use: In a parsed talk reply.</para>
/// <para>Expected outcome: The recipient and the cleaned text, which is never empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="To">The recipient.</param>
/// <param name="Text">The cleaned text.</param>
public sealed record TalkMessage(SeatId To, string Text);
