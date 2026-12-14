using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>A message that has gone out.</summary>
/// <remarks>
/// <para>Purpose: Ports a sent row of <c>side_messages</c>: who wrote it, to whom, what it said, in which turn, and whether the recipient has read it.</para>
/// <para>When to use: In <see cref="MatchDiplomacy.Messages"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number of the message. It orders the messages and is never shown to a player, because gaps in it would show how many hidden messages exist.</param>
/// <param name="From">The sender.</param>
/// <param name="To">The recipient, or null for a message to the Public channel.</param>
/// <param name="Text">The cleaned text.</param>
/// <param name="TurnNumber">The turn in which it was delivered.</param>
/// <param name="IsSeen">Whether the recipient has read it.</param>
public sealed record SideMessage(int Id, SeatId From, SeatId? To, string Text, int TurnNumber, bool IsSeen);
