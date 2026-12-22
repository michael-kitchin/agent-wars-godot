namespace AgentWars.Host.Protocol;

/// <summary>Asks the host for one recorded beat of the open battle, as the client's seat may see it.</summary>
/// <remarks>
/// <para>Purpose: Gives the beat replay one picture.</para>
/// <para>When to use: After <see cref="ReplayBeatsRequest"/> was answered, and one request at a time.</para>
/// <para>Expected outcome: One <see cref="ReplayBeatUpdate"/> with the same request number, never a bare rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">A number that the client counts up, so that it can drop a stale answer.</param>
/// <param name="Battle">The id of the battle.</param>
/// <param name="Beat">The beat to show, counted from 1.</param>
public sealed record ReplayBeatRequest(int Request, string Battle, int Beat) : ClientMessage;
