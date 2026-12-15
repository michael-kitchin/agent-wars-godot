using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>One piece of the result line.</summary>
/// <remarks>
/// <para>Purpose: The result line names sides, and each name is drawn with its numbered flag, so the line is a list of runs of text and sides.</para>
/// <para>When to use: In <see cref="MatchResultText.Line"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The words, or the side's name when <paramref name="Seat"/> is set.</param>
/// <param name="Seat">The seat whose flag goes with the name, or null for plain words.</param>
public sealed record ResultRun(string Text, SeatId? Seat = null);
