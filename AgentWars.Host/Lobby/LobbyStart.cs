using System.Collections.Immutable;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>The checked start of a match.</summary>
/// <remarks>
/// <para>Purpose: Gives the next step everything that the players chose, with the empty seats left out of a new match and kept in a loaded one.</para>
/// <para>When to use: When the person in control starts the match and nothing holds it back.</para>
/// <para>Expected outcome: The step that builds the match reads the seats and moves each player to the new seat number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The map.</param>
/// <param name="Seats">The seats that play, in their new order.</param>
/// <param name="Settings">The options.</param>
/// <param name="Loaded">Whether the match is a saved one.</param>
internal sealed record LobbyStart(string MapId, ImmutableArray<LobbyStartSeat> Seats, LobbySettings Settings, bool Loaded)
{
    /// <summary>Whether the host chose the human battles option, so that the next lobby keeps the value as it is.</summary>
    public bool BattlesPicked { get; init; }
}

/// <summary>One seat of a checked start.</summary>
/// <remarks>
/// <para>Purpose: Says who plays the seat in the match and where it stood in the lobby, so that a player's token follows the seat.</para>
/// <para>When to use: In a start.</para>
/// <para>Expected outcome: The match opens with the seat as described.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record LobbyStartSeat
{
    /// <summary>The seat number in the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat number in the lobby.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Original { get; init; }

    /// <summary>The seat number in the match. It differs from the original when an earlier seat was left out of a new match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat number in the match. It differs from the original when an earlier seat was left out of a new match.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>Human or AI. A closed seat is never here.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies human or AI. A closed seat is never here.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKind Kind { get; init; }

    /// <summary>The home picked, or null for the match to choose.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the home picked, or null for the match to choose.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeId { get; init; }

    /// <summary>The name of the player or the fixed name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name of the player or the fixed name, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Name { get; init; }

    /// <summary>The name an AI seat is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name an AI seat is shown with.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CommanderName { get; init; }

    /// <summary>The model of an AI seat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the model of an AI seat, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }

    /// <summary>The ID of the registered player who holds the seat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the ID of the registered player who holds the seat, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PlayerId { get; init; }

    /// <summary>Whether a human seat of a saved match has nobody. It follows its standing orders and counts as claimed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a human seat of a saved match has nobody. It follows its standing orders and counts as claimed.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Empty { get; init; }

    /// <summary>Whether the host player gave a human seat of a saved match to the AI.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host player gave a human seat of a saved match to the AI.</para>
    /// <para>When to use: Set it when a <see cref="LobbyStartSeat"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HandedToAi { get; init; }
}
