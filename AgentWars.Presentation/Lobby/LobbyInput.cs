using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>The lobby, as the host described it to this client.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="HostLobbyModel"/>. It mirrors the host's lobby state field for field, plus the names of the map and its homes.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapName">The map's display name.</param>
/// <param name="Seats">The seats in order.</param>
/// <param name="Settings">The options for several humans.</param>
/// <param name="HostOpen">Whether the host's door is open.</param>
/// <param name="Waits">What holds Start back.</param>
/// <param name="CanStart">Whether the host says Start can be pressed.</param>
/// <param name="StartNeedsConfirmation">Whether Start first needs a confirmation, which is so when empty seats would be left out.</param>
/// <param name="YouControl">Whether this client may start, release and remove.</param>
/// <param name="YouHost">Whether this client is the host player's own.</param>
/// <param name="Dedicated">Whether the host has no player of its own.</param>
/// <param name="Loaded">Whether the lobby is of a loaded match, whose map, options and seats are fixed.</param>
/// <param name="YourSeat">This client's seat number, or null.</param>
/// <param name="HomeNames">The display name of each home region id.</param>
/// <param name="Chat">The chat lines, oldest first.</param>
/// <param name="MaxSides">The most sides that the map takes, or 0 when the map is not installed here.</param>
public sealed record LobbyInput(
    string MapName,
    ImmutableArray<LobbySeatInput> Seats,
    LobbySettingsInput Settings,
    bool HostOpen,
    ImmutableArray<LobbyWaitInput> Waits,
    bool CanStart,
    bool StartNeedsConfirmation,
    bool YouControl,
    bool YouHost,
    bool Dedicated,
    bool Loaded,
    int? YourSeat,
    IReadOnlyDictionary<string, string> HomeNames,
    ImmutableArray<LobbyChatLineInput> Chat,
    int MaxSides = 0);
