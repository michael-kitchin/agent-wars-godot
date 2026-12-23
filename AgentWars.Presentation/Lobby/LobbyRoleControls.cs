namespace AgentWars.Presentation.Lobby;

/// <summary>What this client may do with the lobby as a whole.</summary>
/// <remarks>
/// <para>Purpose: One flag for each control that depends on the role: host player, player in control, guest or dedicated host.</para>
/// <para>When to use: In a <see cref="HostLobbyView"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbyRoleControls
{
    /// <summary>Change the map.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies change the map.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChangeMap { get; init; }

    /// <summary>Change the match options.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies change the match options.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChangeOptions { get; init; }

    /// <summary>Add, close and swap seats and set commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies add, close and swap seats and set commanders.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanEditSeats { get; init; }

    /// <summary>Open and close the door to players.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies open and close the door to players.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanOpenDoor { get; init; }

    /// <summary>Load a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies load a saved match.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanLoad { get; init; }

    /// <summary>Press Start, which the host may still refuse.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies press Start, which the host may still refuse.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanStart { get; init; }

    /// <summary>Write in the lobby chat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies write in the lobby chat.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChat { get; init; }

    /// <summary>Leave the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies leave the lobby.</para>
    /// <para>When to use: Set it when a <see cref="LobbyRoleControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanLeave { get; init; }
}
