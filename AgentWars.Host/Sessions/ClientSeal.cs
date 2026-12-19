namespace AgentWars.Host.Sessions;

/// <summary>What a session-like holder of connections had when its queue was closed.</summary>
/// <remarks>
/// <para>Purpose: Lets the step that builds the match move every connection on and tell the new session about the drops that were still waiting.</para>
/// <para>When to use: Returned by the lobby and by the room that waits after a match when their queues are closed.</para>
/// <para>Expected outcome: Both lists are copies.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Clients">The connections that were attached, including any that dropped without the lobby noticing yet.</param>
/// <param name="Dropped">The connections whose drop or leave was still waiting in the queue.</param>
internal sealed record ClientSeal(IReadOnlyList<ClientConnection> Clients, IReadOnlyList<ClientConnection> Dropped);
