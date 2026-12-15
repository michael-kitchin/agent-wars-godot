namespace AgentWars.Host.Sessions;

/// <summary>Stop: the models stop planning.</summary>
/// <remarks>
/// <para>Purpose: Turns planning off and ends every running consultation, so the seats that a model leads play their standing orders.</para>
/// <para>When to use: Posted by the controls of the commanders.</para>
/// <para>Expected outcome: Every led seat that was still planning commits its standing orders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record PlanningStopped : CommanderCommand;
