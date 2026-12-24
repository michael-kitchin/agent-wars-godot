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
    /// <summary>Whether this client may change the lobby's map.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the map tabs to the host player only, while the map is not fixed by a saved match.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and read by the Godot client's <c>NetworkSetupColumn</c>, which shows the map tabs in place of the map's name.</para>
    /// <para>Expected outcome: True for the host player of a new match that is not dedicated. False for everyone else and for a loaded match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChangeMap { get; init; }

    /// <summary>Whether this client may change the match options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host player edit the setup and the multiplayer options, and shows them read-only to everyone else.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>. It also makes the option rows editable and sets <see cref="HostLobbyView.DefaultsNote"/>, and the Godot client's <c>NetworkSetupColumn</c> shows the setup editor when it is true.</para>
    /// <para>Expected outcome: True for the host player of a new match that is not dedicated. False for everyone else and for a loaded match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChangeOptions { get; init; }

    /// <summary>Whether this client may add, close and swap seats and set their commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat and commander controls to the host player.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and read by the Godot client's <c>NetworkSeatTable</c> for its host note and by <c>NetworkSetupColumn</c>, which keeps an editable lobby model only when it is true.</para>
    /// <para>Expected outcome: True for the host player of a lobby that is not dedicated, a loaded match included. False for every joiner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanEditSeats { get; init; }

    /// <summary>Whether this client may open and close the door to other players.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the invite controls only to the computer whose door it is.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and read by the Godot client's <c>NetworkInviteColumn</c>, which shows the invite controls when it is true.</para>
    /// <para>Expected outcome: True for the host player of a lobby that is not dedicated. False for every joiner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanOpenDoor { get; init; }

    /// <summary>Whether this client may load a saved match into the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Shows Load saved match to the host player of a new match.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and read by the Godot client's <c>NetworkSeatTable</c>, which shows the button when it is true and a load handler is set.</para>
    /// <para>Expected outcome: True for the host player of a new match that is not dedicated. False for everyone else and once a saved match is loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanLoad { get; init; }

    /// <summary>Whether this client may press Start, which the host may still refuse.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the Start button to the person in control only.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> from <see cref="LobbyInput.YouControl"/>, and read by the Godot client's <c>NetworkSeatTable</c>, which shows the button when it is true.</para>
    /// <para>Expected outcome: True for the client in control. Whether the button is enabled is <see cref="HostLobbyView.StartEnabled"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanStart { get; init; }

    /// <summary>Whether this client may write in the lobby chat.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the chat line accepts typing.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, always true now, and read by the Godot client's <c>NetworkInviteColumn</c>, which makes the chat line editable when it is true.</para>
    /// <para>Expected outcome: True for every client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChat { get; init; }

    /// <summary>Whether this client may leave the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one switch for leaving the lobby as a whole, apart from each row's Leave seat.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, always true now. The Godot client's lobby bar always offers to leave and does not read it.</para>
    /// <para>Expected outcome: True for every client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanLeave { get; init; }
}
