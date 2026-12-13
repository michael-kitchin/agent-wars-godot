namespace AgentWars.Core.Memories;

/// <summary>A public statement that a commander made on one strategic turn.</summary>
/// <remarks>
/// <para>Purpose: Other commanders read broadcasts in the Broadcasts and Side Records sections of their briefing.</para>
/// <para>When to use: By the reply handling and the briefing.</para>
/// <para>Expected outcome: The turn and the text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn on which the commander broadcast the statement.</param>
/// <param name="Body">The text of the statement.</param>
public sealed record Broadcast(int TurnNumber, string Body);
