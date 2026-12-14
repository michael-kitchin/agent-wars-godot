using AgentWars.Core.Consultations;

namespace AgentWars.Core.Commanders;

/// <summary>What a model-led commander is asked to plan.</summary>
/// <remarks>
/// <para>Purpose: Carries the workspace of the consultation and the decision that opened it.</para>
/// <para>When to use: Made by the host for each consulted seat and each turn, and passed to <see cref="IModelCommander"/>.</para>
/// <para>Expected outcome: An immutable record. The workspace is the one place the consultation changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Workspace">The seat's workspace, made from the evaluated and prepared state.</param>
/// <param name="Decision">Why the seat is consulted.</param>
public sealed record ConsultRequest(ConsultWorkspace Workspace, ConsultDecision Decision);
