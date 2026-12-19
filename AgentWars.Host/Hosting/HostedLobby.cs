using AgentWars.Host.Lobby;

namespace AgentWars.Host.Hosting;

/// <summary>What a hosted game's lobby starts with and how it becomes a match.</summary>
/// <remarks>
/// <para>Purpose: Keeps the lobby's content, which the players see, with the plan that builds the match from what they chose.</para>
/// <para>When to use: Given to <see cref="HostedGame.BeginLobby"/> and to <see cref="HostedGame.ReturnToLobbyAsync"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Content">The map, seats and options of the lobby.</param>
/// <param name="Plan">How the match is built.</param>
internal sealed record HostedLobby(LobbyContent Content, HostedMatchPlan Plan);
