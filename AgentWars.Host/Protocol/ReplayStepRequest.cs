namespace AgentWars.Host.Protocol;

/// <summary>Asks the host for one recorded turn, as the client's seat may see it.</summary>
/// <remarks>
/// <para>Purpose: Gives the replay one picture.</para>
/// <para>When to use: After <see cref="ReplayTurnsRequest"/> was answered, and one request at a time.</para>
/// <para>Expected outcome: One <see cref="ReplayStepUpdate"/> with the same request number, never a bare rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">A number that the client counts up, so that it can drop a stale answer.</param>
/// <param name="Turn">The turn to show.</param>
public sealed record ReplayStepRequest(int Request, int Turn) : ClientMessage;
