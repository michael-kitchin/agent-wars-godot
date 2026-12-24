using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>Everything the multiplayer lobby shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The texts, rows and role flags of the lobby for one client, so the screen only draws them.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record HostLobbyView
{
    /// <summary>The lobby's title.</summary>
    /// <remarks>
    /// <para>Purpose: Names the screen, as the reference's lobby does.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> to <see cref="HostLobbyModel.Title"/>. The Godot client's <c>NetworkLobbyScreen</c> reads the constant when it builds its bar, so only the tests read this property.</para>
    /// <para>Expected outcome: <c>Multiplayer lobby</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The line at the top right that says who hosts the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Tells this client whether it hosts, joined, or is connected to a dedicated host.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and drawn by the Godot client's <c>NetworkLobbyScreen</c>.</para>
    /// <para>Expected outcome: <c>Dedicated host</c>, <c>You are hosting</c> or <c>Joined</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Role { get; init; }

    /// <summary>The text on the right of the Seats card's header: how many open seats are filled.</summary>
    /// <remarks>
    /// <para>Purpose: Shows at a glance how many seats still wait for a player.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and drawn as the card's aside by the Godot client's <c>NetworkSeatTable</c>.</para>
    /// <para>Expected outcome: Such as <c>2 of 3 filled</c>, which counts AI seats and taken human seats among the seats that are not closed, followed by <c> · Host sets AI seats</c> for the host of a lobby that is not dedicated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string SeatsHeader { get; init; }

    /// <summary>One row for each seat of the lobby, closed seats included.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the seat table draws and which actions each seat offers this client.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> with <see cref="LobbySeatRows.Of"/>. The Godot client's <c>NetworkSeatTable</c> draws the rows that are not closed and looks up a seat's player by its number before it asks to release or remove them.</para>
    /// <para>Expected outcome: The rows in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbySeatRow> Rows { get; init; }

    /// <summary>The rows of the multiplayer options: turn timer, battles, player drops, pause, what knocked-out players see, and messages.</summary>
    /// <remarks>
    /// <para>Purpose: Shows each option's value, and lets the host change it when it may.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>. The Godot client's <c>NetworkSetupColumn</c> draws one row each and adds the stand-in choice under Player drops.</para>
    /// <para>Expected outcome: The rows in a fixed order. The human beat limit row is there only when battles between every side are on. Each row says whether this client may edit it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HostLobbyOptionRow> Options { get; init; }

    /// <summary>The note under the options that states their defaults, or null when it is not shown.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the host what the options start as while the host can still change them.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> for a client that can change the options, and drawn by the Godot client's <c>NetworkSetupColumn</c>.</para>
    /// <para>Expected outcome: <see cref="HumanOptionTexts.DefaultsNote"/>. Null when this client cannot change the options, such as a joiner or the host of a loaded match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? DefaultsNote { get; init; }

    /// <summary>The note about who pays for and runs the AI commanders, or null when no seat is AI.</summary>
    /// <remarks>
    /// <para>Purpose: Tells players that AI seats use the host's key and machine and that the cost is shown to everyone.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and drawn under the seat table by the Godot client's <c>NetworkSeatTable</c>.</para>
    /// <para>Expected outcome: <see cref="HostLobbyModel.AiNote"/> when at least one seat is AI, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? AiNote { get; init; }

    /// <summary>The reasons that hold Start back, one sentence for each kind of reason.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reasons apart so that a screen or a test can read each one.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> from <see cref="LobbyWaiting.Describe"/>. The client draws them joined in <see cref="Footer"/>, so only the tests read this list.</para>
    /// <para>Expected outcome: Empty when nothing holds the start back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> WaitSentences { get; init; }

    /// <summary>The sentence beside the Start button that says what the start waits for.</summary>
    /// <remarks>
    /// <para>Purpose: Tells each client why the game has not started yet.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and drawn by the Godot client's <c>NetworkSeatTable</c>.</para>
    /// <para>Expected outcome: For a client not in control, <see cref="HostLobbyModel.WaitingForHost"/>, or <see cref="HostLobbyModel.WaitingForControl"/> on a dedicated host. For the client in control, <see cref="WaitSentences"/> joined with periods, or <see cref="HostLobbyModel.ReadyToStart"/> when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Footer { get; init; }

    /// <summary>The label of the Start button.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the button the reference's words.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> to <see cref="HostLobbyModel.StartLabel"/>, and drawn by the Godot client's <c>NetworkSeatTable</c>.</para>
    /// <para>Expected outcome: <c>Start game</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StartLabel { get; init; }

    /// <summary>Whether the Start button can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a start from being sent before the host allows it.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and read by the Godot client's <c>NetworkSeatTable</c>, which disables the button when it is false.</para>
    /// <para>Expected outcome: True only when this client is in control and the host says the match can start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StartEnabled { get; init; }

    /// <summary>The question that a press of Start asks before the start is sent, or null to start at once.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the person in control confirm that empty human seats will be left out.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> with <see cref="LobbyWaiting.ConfirmQuestion"/>. The Godot client's <c>NetworkSeatTable</c> keeps it and passes it with the Start press.</para>
    /// <para>Expected outcome: A question that names the empty seats when Start is enabled and the host asks for a confirmation, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? StartQuestion { get; init; }

    /// <summary>The line at the bottom left: whether the lobby is open, the number of human and AI seats, and the map.</summary>
    /// <remarks>
    /// <para>Purpose: Sums up the lobby in one line.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>, and drawn by the Godot client's <c>NetworkLobbyScreen</c>.</para>
    /// <para>Expected outcome: Such as <c>Lobby open · 2 humans · 1 AI · Western Europe</c>, or <c>Lobby closed to new players</c> first when the door is shut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StatusLine { get; init; }

    /// <summary>The line at the bottom right.</summary>
    /// <remarks>
    /// <para>Purpose: Tells players that a dropped player can come back to the same seat.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> to <see cref="HostLobbyModel.Hint"/>, and drawn by the Godot client's <c>NetworkLobbyScreen</c>.</para>
    /// <para>Expected outcome: <c>A player who drops can rejoin the same seat.</c></para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Hint { get; init; }

    /// <summary>The lobby's chat lines, each with its writer apart from its text.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the lobby chat that the invite column shows.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> from the newest lines of <see cref="LobbyInput.Chat"/>. The Godot client's <c>NetworkInviteColumn</c> draws them and <c>NetworkLobbyScreen</c> counts them for its fold.</para>
    /// <para>Expected outcome: At most <see cref="HostLobbyModel.MaxChatLines"/> lines, oldest first. Empty when nobody has written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbyChatLineInput> Chat { get; init; }

    /// <summary>What this client may do in the lobby, by its role.</summary>
    /// <remarks>
    /// <para>Purpose: Shows or hides the controls of the host and of the person in control.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>. The Godot client's <c>NetworkSeatTable</c>, <c>NetworkSetupColumn</c> and <c>NetworkInviteColumn</c> read its flags to show and enable their controls.</para>
    /// <para>Expected outcome: A <see cref="LobbyRoleControls"/> worked out from whether this client hosts, controls the start, and opened a saved match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbyRoleControls Controls { get; init; }

    /// <summary>The Add a seat control, or null when this client may not add one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host open a closed seat while the lobby allows more sides.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/>. The Godot client's <c>NetworkSeatTable</c> shows the button only when it is not null.</para>
    /// <para>Expected outcome: An <see cref="AddSeatRow"/> for the host of a new match that is not dedicated, enabled while a seat is closed and the map takes more sides. Null for everyone else and for a loaded match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AddSeatRow? AddSeat { get; init; }

    /// <summary>The game size and starting month in words, empty when the host sent no setup.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the forces part of the match setup to players who cannot change it.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> with <see cref="HostLobbySetup.Forces"/>, and drawn by the Godot client's <c>NetworkSetupColumn</c>.</para>
    /// <para>Expected outcome: Two rows, or none without a setup. The default array, which the column reads as empty, when a view is built without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HostLobbySetupRow> ForcesRows { get; init; }

    /// <summary>Victory, fog of war and agreements in words, empty when the host sent no setup.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the game part of the match setup to players who cannot change it.</para>
    /// <para>When to use: Set by <see cref="HostLobbyModel.Of"/> with <see cref="HostLobbySetup.Game"/>, and drawn by the Godot client's <c>NetworkSetupColumn</c>.</para>
    /// <para>Expected outcome: The rows, or none without a setup. The default array, which the column reads as empty, when a view is built without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HostLobbySetupRow> GameRows { get; init; }
}
