using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>One message that a client may read.</summary>
/// <remarks>
/// <para>Purpose: Carries who wrote it, to whom, what, and in which turn, and nothing that the reader may not know.</para>
/// <para>When to use: In <see cref="MessagesUpdate"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The side that wrote it.</param>
/// <param name="To">The side it is for, or null for Public.</param>
/// <param name="Text">The text.</param>
/// <param name="TurnNumber">The turn it was sent in.</param>
public sealed record MessageLine(SeatId From, SeatId? To, string Text, int TurnNumber);
