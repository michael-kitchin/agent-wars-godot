namespace AgentWars.Host.Sessions;

/// <summary>Something that can reach the host session's loop.</summary>
/// <remarks>
/// <para>Purpose: The base of the four events the loop reads from its one queue. Only the loop changes the game state, so everything else posts an event.</para>
/// <para>When to use: Derive only inside the session's folder.</para>
/// <para>Expected outcome: The loop handles each event one at a time, so nothing needs a lock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal abstract record SessionEvent;
