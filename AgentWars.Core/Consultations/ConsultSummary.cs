using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>What one model run was and used, with no free text.</summary>
/// <remarks>
/// <para>Purpose: Lets a match file say what each consultation cost and how it ended, without keeping a prompt or a reply.</para>
/// <para>When to use: Reported by <see cref="IConsultLog.Finished"/> in a <c>finally</c>, so a run that failed, timed out or was cancelled has one too.</para>
/// <para>Expected outcome: Numbers, names and ids only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that was consulted.</param>
/// <param name="Kind">Which job it was.</param>
/// <param name="Place">The turn, battle and beat.</param>
/// <param name="Model">The model's settings.</param>
/// <param name="Spend">What the run used.</param>
/// <param name="End">How it ended.</param>
public sealed record ConsultSummary(SeatId Seat, ConsultKind Kind, ConsultPlace Place, ConsultModelFacts Model, ConsultSpend Spend, ConsultEnd End);
