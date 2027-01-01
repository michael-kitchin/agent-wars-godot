namespace AgentWars.Host.Protocol;

/// <summary>Asks for the steps of the match's playback timeline.</summary>
/// <remarks>
/// <para>Purpose: Opens a playback of the match in progress, with every turn and battle beat that the client may see.</para>
/// <para>When to use: Sent by a seated client or an observer.</para>
/// <para>Expected outcome: A <see cref="ReplayTimelineUpdate"/> with the same request number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number that the client counts up, returned in the answer.</param>
public sealed record ReplayTimelineRequest(int Request) : ClientMessage;
