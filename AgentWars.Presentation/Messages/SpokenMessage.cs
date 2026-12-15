using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>A message that one side wrote to another.</summary>
/// <remarks>
/// <para>Purpose: The client's copy of a message line, without the host's type.</para>
/// <para>When to use: By <see cref="CommanderSpeech"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The writer.</param>
/// <param name="To">The recipient. A message with no recipient is Public and is not a commander's line.</param>
/// <param name="Turn">The turn it was written on.</param>
/// <param name="Text">The text.</param>
public sealed record SpokenMessage(SeatId From, SeatId To, int Turn, string Text);
