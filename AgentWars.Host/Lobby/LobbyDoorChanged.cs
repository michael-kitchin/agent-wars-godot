using AgentWars.Host.Sessions;

namespace AgentWars.Host.Lobby;

/// <summary>Tells the lobby that the door to other computers opened or closed.</summary>
/// <remarks>
/// <para>Purpose: The host owns the listener, so the lobby learns of the door through its own queue.</para>
/// <para>When to use: Posted by <see cref="LobbySession.SetHostOpen"/>.</para>
/// <para>Expected outcome: The lobby tells every client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Open">Whether the door is open.</param>
internal sealed record LobbyDoorChanged(bool Open) : SessionEvent;
