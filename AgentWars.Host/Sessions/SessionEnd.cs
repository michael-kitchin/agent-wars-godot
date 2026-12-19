using AgentWars.Host.Protocol;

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
/// <param name="Handback">Where the connections go after a normal end instead of being closed, or null to close them.</param>
/// <param name="StopReason">What the goodbye says when the match did not end by its own rules. A player's own game says that the host left, and a dedicated host that it stopped.</param>
internal readonly record struct SessionEnd(bool EndedNormally, CancellationToken Leaving, Func<IReadOnlyList<ClientConnection>, Task>? Handback = null, GoodbyeReason StopReason = GoodbyeReason.HostStopped);
