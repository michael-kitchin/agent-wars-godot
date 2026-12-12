using AgentWars.Core.Seats;

namespace AgentWars.Core.Outcomes;

/// <summary>The result of an ended match.</summary>
/// <remarks>
/// <para>Purpose: Holds why it ended and who won, if anyone.</para>
/// <para>When to use: In the match state once the match has ended.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">Why the match ended.</param>
/// <param name="Winner">The winning seat, or null when nobody won.</param>
public sealed record MatchResult(GameEndReason Reason, SeatId? Winner);
