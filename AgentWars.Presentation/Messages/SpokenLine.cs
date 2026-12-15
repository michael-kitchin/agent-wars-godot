using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>One line of a commander's words to one side.</summary>
/// <remarks>
/// <para>Purpose: A message that a commander wrote to a side, in the order the window shows it.</para>
/// <para>When to use: In <see cref="CommanderDispatch"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="To">The side it was written to.</param>
/// <param name="Text">The text, trimmed. Never markup.</param>
public sealed record SpokenLine(SeatId To, string Text);
