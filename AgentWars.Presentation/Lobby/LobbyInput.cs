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
    /// <summary>The map's display name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the map's display name.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string MapName { get; init; }

    /// <summary>The seats in order.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seats in order.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbySeatInput> Seats { get; init; }

    /// <summary>The options for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the options for several humans.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySettingsInput Settings { get; init; }

    /// <summary>Whether the host's door is open.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host's door is open.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HostOpen { get; init; }

    /// <summary>What holds Start back.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what holds Start back.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbyWaitInput> Waits { get; init; }

    /// <summary>Whether the host says Start can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host says Start can be pressed.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanStart { get; init; }

    /// <summary>Whether Start first needs a confirmation, which is so when empty seats would be left out.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether Start first needs a confirmation, which is so when empty seats would be left out.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StartNeedsConfirmation { get; init; }

    /// <summary>Whether this client may start, release and remove.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client may start, release and remove.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouControl { get; init; }

    /// <summary>Whether this client is the host player's own.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client is the host player's own.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouHost { get; init; }

    /// <summary>Whether the host has no player of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host has no player of its own.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Dedicated { get; init; }

    /// <summary>Whether the lobby is of a loaded match, whose map, options and seats are fixed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the lobby is of a loaded match, whose map, options and seats are fixed.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Loaded { get; init; }

    /// <summary>This client's seat number, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies this client's seat number, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? YourSeat { get; init; }

    /// <summary>The display name of each home region id.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the display name of each home region id.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<string, string> HomeNames { get; init; }

    /// <summary>The chat lines, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the chat lines, oldest first.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbyChatLineInput> Chat { get; init; }

    /// <summary>The most sides that the map takes, or 0 when the map is not installed here.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the most sides that the map takes, or 0 when the map is not installed here.</para>
    /// <para>When to use: Set it when a <see cref="LobbyInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int MaxSides { get; init; }
}
