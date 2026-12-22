namespace AgentWars.Presentation.Players;

/// <summary>A clock, as the host sent it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="ClockModel"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Which clock it is.</param>
/// <param name="TotalMilliseconds">The whole time.</param>
/// <param name="RemainingMilliseconds">What is left.</param>
/// <param name="Running">Whether it counts down, which it does not while the match is paused.</param>
public sealed record ClockInput(ClockKindInput Kind, long TotalMilliseconds, long RemainingMilliseconds, bool Running);
