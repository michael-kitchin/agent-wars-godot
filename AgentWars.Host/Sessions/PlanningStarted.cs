namespace AgentWars.Host.Sessions;

/// <summary>Start: the models plan again.</summary>
/// <remarks>
/// <para>Purpose: Turns planning on, and lets the seats that Stop gave standing orders in this turn plan again.</para>
/// <para>When to use: Posted by the controls of the commanders.</para>
/// <para>Expected outcome: Ignored when no active AI side has a model and a key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record PlanningStarted : CommanderCommand;
