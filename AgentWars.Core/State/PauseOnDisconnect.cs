namespace AgentWars.Core.State;

/// <summary>Which matches pause when no human is connected.</summary>
/// <remarks>
/// <para>Purpose: Keeps the choice of the match's options for a match that every person has left.</para>
/// <para>When to use: In <see cref="HumanSettings.PauseOnDisconnect"/>.</para>
/// <para>Expected outcome: <see cref="AnyMatch"/> for a match that names none, as decided on December 12, 2026.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PauseOnDisconnect
{
    /// <summary>Every match with a human seat pauses.</summary>
    AnyMatch = 0,

    /// <summary>Only a match in which every seat is human pauses.</summary>
    AllHumanOnly = 1,
}
