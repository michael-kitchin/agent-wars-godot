using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>The words of the match-over dialog.</summary>
/// <remarks>
/// <para>Purpose: Names the winner, with the seat's number for its flag, or says that no side won.</para>
/// <para>When to use: Returned by <see cref="EndDialogs.MatchOver"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The sentence, such as "Netherlands won." or "No side won.".</param>
/// <param name="Winner">The winning seat, or null when no side won.</param>
public sealed record MatchOverText(string Heading, SeatId? Winner);
