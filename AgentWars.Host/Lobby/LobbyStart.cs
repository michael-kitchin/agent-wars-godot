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
/// <param name="Original">The seat number in the lobby.</param>
/// <param name="Number">The seat number in the match. It differs from the original when an earlier seat was left out of a new match.</param>
/// <param name="Kind">Human or AI. A closed seat is never here.</param>
/// <param name="HomeId">The home picked, or null for the match to choose.</param>
/// <param name="Name">The name of the player or the fixed name, or null.</param>
/// <param name="CommanderName">The name an AI seat is shown with.</param>
/// <param name="Model">The model of an AI seat, or null.</param>
/// <param name="PlayerId">The ID of the registered player who holds the seat, or null.</param>
/// <param name="Empty">Whether a human seat of a saved match has nobody. It follows its standing orders and counts as claimed.</param>
/// <param name="HandedToAi">Whether the host player gave a human seat of a saved match to the AI.</param>
internal sealed record LobbyStartSeat(int Original, int Number, LobbySeatKind Kind, string? HomeId, string? Name, string CommanderName, string? Model, string? PlayerId, bool Empty, bool HandedToAi);
