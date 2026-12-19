namespace AgentWars.Host.Protocol;

/// <summary>Writes a line in the lobby chat.</summary>
/// <remarks>
/// <para>Purpose: One request of the lobby.</para>
/// <para>When to use: Any player.</para>
/// <para>Expected outcome: The line goes to everyone, or is rejected when it is too long, holds control characters or comes too fast.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The text, at most 300 characters.</param>
public sealed record LobbyChatRequest(string Text) : LobbyRequest;
