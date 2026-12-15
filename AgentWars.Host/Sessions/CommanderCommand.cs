namespace AgentWars.Host.Sessions;

/// <summary>A command that changes how the commanders plan.</summary>
/// <remarks>
/// <para>Purpose: The base of the events that the controls of the commanders post, so the session loop hands them all to one handler.</para>
/// <para>When to use: Derive from it for each command.</para>
/// <para>Expected outcome: A command is applied by <see cref="CommanderEvents"/> on the session loop.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal abstract record CommanderCommand : SessionEvent;
