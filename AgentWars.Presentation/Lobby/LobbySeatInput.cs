namespace AgentWars.Presentation.Lobby;

/// <summary>One seat of the lobby, as the host sent it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="HostLobbyModel"/>, field for field as the host's message holds it.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbySeatInput
{
    /// <summary>The seat's number, which also picks its flag.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the seat in every lobby action and orders the rows.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat. <see cref="LobbySeatRows.Of"/> copies it to the row, and <see cref="LobbyHomeChoices.For"/> and the Godot client's <c>NetworkSeatTable</c> match seats by it.</para>
    /// <para>Expected outcome: A seat number from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>Whether the seat is a human seat, an AI seat or closed.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which cells, status and controls the seat's row has, and which seats count as filled.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="HostLobbyModel.Of"/>, <see cref="LobbySeatRows.Of"/> and <see cref="HostSeatKindChoices"/>.</para>
    /// <para>Expected outcome: A <see cref="LobbySeatKindInput"/>. A closed seat is left out of the counts and drawn as closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKindInput Kind { get; init; }

    /// <summary>The name of the seat's player, or null when no player holds it.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side of a held human seat in its row and fills this client's name field.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/> and the Godot client's <c>NetworkSeatTable</c>.</para>
    /// <para>Expected outcome: The side's name as the player chose it. Null, or a name with a presence of open, leaves a human seat unheld and shows <c>Open seat</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PlayerName { get; init; }

    /// <summary>Whether the seat's player is connected, away, or the seat is open.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether a human seat is held and whether its player may be released.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/> and <see cref="HostLobbyModel.Of"/>.</para>
    /// <para>Expected outcome: <see cref="LobbyPresenceInput.Open"/> leaves the seat free to take. <see cref="LobbyPresenceInput.Away"/> shows <c>Away</c> and allows a release.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbyPresenceInput Presence { get; init; }

    /// <summary>The id of the seat's home region, or null while it is not picked.</summary>
    /// <remarks>
    /// <para>Purpose: Shows where the side starts and keeps two seats from picking the same home.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/>, <see cref="LobbyHomeChoices.For"/> and <see cref="NetworkShadow"/>.</para>
    /// <para>Expected outcome: A home region id of the map. Null shows <c>Choosing…</c> for a human seat, and <see cref="LobbySeatRows.AiHomeLater"/> for an AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeId { get; init; }

    /// <summary>The name of the commander of an AI seat, or empty.</summary>
    /// <remarks>
    /// <para>Purpose: Names an AI seat in its player cell.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: The commander's name. Empty or blank shows <c>AI commander</c>. Not read for a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CommanderName { get; init; }

    /// <summary>The id of the model that leads an AI seat, or null for a scripted commander.</summary>
    /// <remarks>
    /// <para>Purpose: Shows in the commander cell what leads an AI side.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: A model id such as <c>openai/gpt-4o</c>. Null shows <see cref="LobbySeatRows.ScriptedCommander"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }

    /// <summary>Whether a settings file fixed the name of the seat's player.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a player from renaming a seat that a dedicated host's settings file named.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/> for <see cref="LobbySeatControls.CanRename"/>.</para>
    /// <para>Expected outcome: True hides the name field for this seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool NameFixed { get; init; }

    /// <summary>Whether a settings file fixed the seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a player from moving a seat whose home a dedicated host's settings file chose.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/> for <see cref="LobbySeatControls.CanPickHome"/>.</para>
    /// <para>Expected outcome: True shows the home as text with no picker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeFixed { get; init; }

    /// <summary>Whether the seat's side was knocked out, in a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: Tells players of a saved match which human seats no longer play.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/> for the seat's status.</para>
    /// <para>Expected outcome: True shows <c>Knocked out</c> in the muted tone for a human seat. Always false in a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KnockedOut { get; init; }

    /// <summary>The name the person signed in with when the seat keeps another name for its side, else null.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who plays a side whose name came from a saved match or a settings file.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby seat, and read by <see cref="LobbySeatRows.Of"/>, which adds <c>played by</c> and the name when it differs from the side's.</para>
    /// <para>Expected outcome: The person's name. Null, blank, or equal to <see cref="PlayerName"/> shows the side's name alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? PlayedBy { get; init; }
}
