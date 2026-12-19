namespace AgentWars.Host.Lobby;

/// <summary>A lobby cannot be made.</summary>
/// <remarks>
/// <para>Purpose: Carries the one sentence that tells why, for example that a finished match has nothing left to host.</para>
/// <para>When to use: When the host cannot open a lobby for what it was given.</para>
/// <para>Expected outcome: The message is one sentence with no path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LobbyRefusedException(string message) : Exception(message);
