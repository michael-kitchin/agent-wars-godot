namespace AgentWars.Presentation.Lobby;

/// <summary>What this client may do with the lobby as a whole.</summary>
/// <remarks>
/// <para>Purpose: One flag for each control that depends on the role: host player, player in control, guest or dedicated host.</para>
/// <para>When to use: In a <see cref="HostLobbyView"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CanChangeMap">Change the map.</param>
/// <param name="CanChangeOptions">Change the match options.</param>
/// <param name="CanEditSeats">Add, close and swap seats and set commanders.</param>
/// <param name="CanOpenDoor">Open and close the door to players.</param>
/// <param name="CanLoad">Load a saved match.</param>
/// <param name="CanStart">Press Start, which the host may still refuse.</param>
/// <param name="CanChat">Write in the lobby chat.</param>
/// <param name="CanLeave">Leave the lobby.</param>
public sealed record LobbyRoleControls(bool CanChangeMap, bool CanChangeOptions, bool CanEditSeats, bool CanOpenDoor, bool CanLoad, bool CanStart, bool CanChat, bool CanLeave);
