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
    /// <para>Purpose: Supplies the seat's number, which also picks its flag.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>What the seat is.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what the seat is.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKindInput Kind { get; init; }

    /// <summary>The player's name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the player's name, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PlayerName { get; init; }

    /// <summary>Whether the player is there.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the player is there.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbyPresenceInput Presence { get; init; }

    /// <summary>The home region's id, or null while it is not picked.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the home region's id, or null while it is not picked.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeId { get; init; }

    /// <summary>The name of the commander of an AI seat, or empty.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name of the commander of an AI seat, or empty.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CommanderName { get; init; }

    /// <summary>The model that leads an AI seat, or null for a scripted commander.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the model that leads an AI seat, or null for a scripted commander.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }

    /// <summary>Whether a settings file fixed the name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a settings file fixed the name.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool NameFixed { get; init; }

    /// <summary>Whether a settings file fixed the home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a settings file fixed the home.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeFixed { get; init; }

    /// <summary>Whether the seat was knocked out, in a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat was knocked out, in a loaded match.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KnockedOut { get; init; }

    /// <summary>The name the person signed in with when the seat keeps another name for its side, else null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name the person signed in with when the seat keeps another name for its side, else null.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? PlayedBy { get; init; }
}
