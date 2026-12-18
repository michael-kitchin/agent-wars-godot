namespace AgentWars.Core.Consultations;

/// <summary>How a model run ended.</summary>
/// <remarks>
/// <para>Purpose: Keeps the outcome, and for a failure only its HTTP status, never the provider's words, because those can name an account.</para>
/// <para>When to use: In <see cref="ConsultSummary"/>.</para>
/// <para>Expected outcome: A name such as <c>Finished</c>, <c>Failed</c>, <c>TimedOut</c>, <c>Cancelled</c> or <c>Faulted</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Outcome">The outcome's name.</param>
/// <param name="HttpStatus">The status of the last failed call, or null.</param>
/// <param name="Elapsed">How long the run took.</param>
public sealed record ConsultEnd(string Outcome, int? HttpStatus, TimeSpan Elapsed);
