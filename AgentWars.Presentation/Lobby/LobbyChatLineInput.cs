namespace AgentWars.Presentation.Lobby;

/// <summary>One line of the lobby chat.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="HostLobbyModel"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The name of the writer.</param>
/// <param name="Text">The line.</param>
public sealed record LobbyChatLineInput(string From, string Text);
