using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>A replay read ended, and its answer is ready to send.</summary>
/// <remarks>
/// <para>Purpose: The read runs on the file writer's loop, and only the session's own loop may send to a client.</para>
/// <para>When to use: Posted by <see cref="ReplayRequests"/> from the worker that did the read.</para>
/// <para>Expected outcome: The loop sends the answer to the client if it is still attached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Client">The client that asked.</param>
/// <param name="Answer">The answer, already checked for its size.</param>
internal sealed record ReplayAnswered(ClientConnection Client, HostMessage Answer) : SessionEvent;
