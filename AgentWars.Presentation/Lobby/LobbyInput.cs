using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>The lobby, as the host described it to this client.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="HostLobbyModel"/>. It mirrors the host's lobby state field for field, plus the names of the map and its homes.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbyInput
{
    /// <summary>The display name of the lobby's map.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map in the lobby's status line and setup column.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the installed map, and read by <see cref="HostLobbyModel.Of"/> for the status line and by the Godot client's <c>NetworkSetupColumn</c>.</para>
    /// <para>Expected outcome: The map's display name, or the host's map id when the map is not installed on this computer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string MapName { get; init; }

    /// <summary>The lobby's seats, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Holds who sits where, which the seat rows, the counts and the AI note are worked out from.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the host's lobby state, and read by <see cref="HostLobbyModel.Of"/> and <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: One <see cref="LobbySeatInput"/> for each seat, closed seats included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbySeatInput> Seats { get; init; }

    /// <summary>The options for matches with several people, and the match setup the host sent.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the values that the option rows and the setup rows show.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> builds the option and setup rows from it, and the Godot client's <c>HostLobbyDriver</c> sends a changed copy back when the host edits an option.</para>
    /// <para>Expected outcome: A <see cref="LobbySettingsInput"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySettingsInput Settings { get; init; }

    /// <summary>Whether the host's door is open to new players.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the lobby whether other people can join now.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/> for the status line and by the Godot client's <c>NetworkInviteColumn</c>.</para>
    /// <para>Expected outcome: True while the host listens for new players. False shows <c>Lobby closed to new players</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HostOpen { get; init; }

    /// <summary>The reasons that hold Start back, as the host reported them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the lobby say why the match cannot start yet, and which empty seats a start would leave out.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the host's start waits, and read by <see cref="HostLobbyModel.Of"/> through <see cref="LobbyWaiting.Describe"/> and <see cref="LobbyWaiting.ConfirmQuestion"/>.</para>
    /// <para>Expected outcome: Empty when nothing holds the start back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbyWaitInput> Waits { get; init; }

    /// <summary>Whether the host says the match can start now.</summary>
    /// <remarks>
    /// <para>Purpose: Enables the Start button only when the host would accept a start.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/>, which enables Start when this client is also in control.</para>
    /// <para>Expected outcome: True when the host would start the match on a press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanStart { get; init; }

    /// <summary>Whether a start must first be confirmed, which is so when empty seats would be left out.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the person in control agree before a start leaves human seats out.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/> to set <see cref="HostLobbyView.StartQuestion"/>.</para>
    /// <para>Expected outcome: True asks the question before the start is sent. False starts at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StartNeedsConfirmation { get; init; }

    /// <summary>Whether this client may start the match, and release and remove players.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the start and the removal controls to the person in control only.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/> and <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: True when the host gives this client control of the lobby: the host player's own client, or the player in control on a dedicated host. False hides Start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouControl { get; init; }

    /// <summary>Whether this client is the host player's own.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the host's controls, such as the seat kinds, the map and the door, to the host player only.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/> and <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: True on the computer that hosts the lobby. False for a joiner and for every client of a dedicated host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouHost { get; init; }

    /// <summary>Whether the host has no player of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the lobby's role line and wait text, and keeps the host's edits away from every client.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/> and <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: True for a <c>dedicated</c> host, where the map and the seats come from its settings file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Dedicated { get; init; }

    /// <summary>Whether the lobby is of a loaded match, whose map, options and seats are fixed.</summary>
    /// <remarks>
    /// <para>Purpose: Locks the map, the options and the seat kinds of a saved match, and offers Give to AI in their place.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="HostLobbyModel.Of"/>, <see cref="LobbySeatRows.Of"/> and the Godot client's <c>NetworkSeatTable</c> and <c>NetworkSetupColumn</c>.</para>
    /// <para>Expected outcome: True for a saved match that the host opened. False for a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Loaded { get; init; }

    /// <summary>The number of the seat this client holds, or null when it holds none.</summary>
    /// <remarks>
    /// <para>Purpose: Marks this client's own row and decides which rows it may edit.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c>, and read by <see cref="LobbySeatRows.Of"/> and the Godot client's <c>NetworkSeatTable</c>.</para>
    /// <para>Expected outcome: A seat number from 1. Null for a client that has not taken a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? YourSeat { get; init; }

    /// <summary>The display name of each home region of the map, by its id.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a seat row name its home in words.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the installed map's homes, and read by <see cref="LobbySeatRows.Of"/>.</para>
    /// <para>Expected outcome: Empty when the map is not installed here, and a seat then shows its home's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<string, string> HomeNames { get; init; }

    /// <summary>The lobby's chat lines, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the chat that the invite column shows.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the lines read so far, and read by <see cref="HostLobbyModel.Of"/>, which keeps the newest <see cref="HostLobbyModel.MaxChatLines"/>.</para>
    /// <para>Expected outcome: Empty when nobody has written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbyChatLineInput> Chat { get; init; }

    /// <summary>The most sides that the lobby's map takes, or 0 when the map is not installed here.</summary>
    /// <remarks>
    /// <para>Purpose: Caps the seats the host can add and tells the setup column how many sides the map takes.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter.Input</c> from the installed map. <see cref="HostLobbyModel.Of"/> uses it for Add a seat, and the Godot client's <c>NetworkSetupColumn</c> shows it.</para>
    /// <para>Expected outcome: The count of sides. 0 lifts the cap on Add a seat and makes the setup column say the map is not installed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int MaxSides { get; init; }
}
