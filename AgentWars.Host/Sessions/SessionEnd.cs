namespace AgentWars.Host.Sessions;

/// <summary>How a session came to its end.</summary>
/// <remarks>
/// <para>Purpose: Tells <see cref="SessionClosing"/> what to say to the clients and how long to let them take it. A match that ended by its own rules is flushed at leisure, and a close that was asked for, or a failure, is quick.</para>
/// <para>When to use: Built once by the session when its loop ends.</para>
/// <para>Expected outcome: Read by the closing code only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="EndedNormally">Whether the match ended by its own rules. A cancelled or failed one does not wait long for its clients.</param>
/// <param name="Leaving">The token of the host's own caller, which is cancelled when the host wants to leave. From then on every client still being served gets two seconds in all.</param>
internal readonly record struct SessionEnd(bool EndedNormally, CancellationToken Leaving);
