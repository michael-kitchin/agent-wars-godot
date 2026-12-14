namespace AgentWars.Core.Consultations;

/// <summary>The result of opening a seat's turn.</summary>
/// <remarks>
/// <para>Purpose: Carries the decision, and either a workspace to consult or the seat's changes so far.</para>
/// <para>When to use: Returned by <see cref="ConsultOpening.Open"/>.</para>
/// <para>Expected outcome: A seat that is not consulted has no workspace, and its planning holds only what the evaluation changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Decision">Why the seat is or is not consulted.</param>
/// <param name="Workspace">The workspace to consult, or null when the seat is not consulted.</param>
/// <param name="Planning">The seat's part of the state after the evaluation.</param>
public sealed record ConsultOpened(ConsultDecision Decision, ConsultWorkspace? Workspace, SeatPlanning Planning);
