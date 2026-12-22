namespace AgentWars.Host.Protocol;

/// <summary>Asks the host for the turns that a replay can show.</summary>
/// <remarks>
/// <para>Purpose: Opens a replay of the match in progress.</para>
/// <para>When to use: When the player turns replay on, from a client that holds a seat or observes.</para>
/// <para>Expected outcome: One <see cref="ReplayTurnsUpdate"/> with the same request number, never a bare rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">A number that the client counts up, so that it can drop a stale answer.</param>
public sealed record ReplayTurnsRequest(int Request) : ClientMessage;
