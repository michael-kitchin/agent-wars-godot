namespace AgentWars.Host.Protocol;

/// <summary>Asks the host for the beats of the open battle that a replay can show.</summary>
/// <remarks>
/// <para>Purpose: Opens the replay of a battle's beats, the way <see cref="ReplayTurnsRequest"/> opens the replay of the turns.</para>
/// <para>When to use: When the player turns replay on inside a battle that the client shows, and one request at a time.</para>
/// <para>Expected outcome: One <see cref="ReplayBeatsUpdate"/> with the same request number, never a bare rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">A number that the client counts up, so that it can drop a stale answer.</param>
/// <param name="Battle">The id of the battle, as <c>BattleView.Id</c> gives it.</param>
public sealed record ReplayBeatsRequest(int Request, string Battle) : ClientMessage;
