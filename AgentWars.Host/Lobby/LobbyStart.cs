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
    /// <summary>The number that the seat had in the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a player's token and the commander choices follow the seat when its number changes in the match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat; read by <see cref="AgentWars.Host.Hosting.HostedGame"/> to remap the players, by <see cref="AgentWars.Host.Hosting.MatchBuilder"/> for the doctrine, and by <see cref="AgentWars.Host.Hosting.NextLobby"/> to rebuild the lobby after the match.</para>
    /// <para>Expected outcome: A seat number from 1, counting every lobby seat, closed ones included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Original { get; init; }

    /// <summary>The number that the seat has in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat its ID in the match, which differs from the lobby number when an earlier empty or closed seat was left out of a new match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/> and <see cref="AgentWars.Host.Hosting.HostedGame"/>.</para>
    /// <para>Expected outcome: A seat number from 1 with no gaps; always the lobby number in a saved match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>Whether a person or an AI commander plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the kind of the seat in the match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/>, <see cref="AgentWars.Host.Hosting.HostedGame"/> and <see cref="AgentWars.Host.Hosting.NextLobby"/>.</para>
    /// <para>Expected outcome: Human or AI; a closed seat is never part of a start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKind Kind { get; init; }

    /// <summary>The ID of the home region picked for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Places the seat on the map, or leaves the choice to the match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat, the fixed home winning over the picked one; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/>, which fills in the missing homes, and by <see cref="AgentWars.Host.Hosting.NextLobby"/>.</para>
    /// <para>Expected outcome: Null when nobody picked a home, and the match then assigns one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeId { get; init; }

    /// <summary>The name that the seat's player signed in with, or the name the lobby fixed for it.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes a human seat's nickname in the match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat's holder, or its fixed name when it has no holder; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/>.</para>
    /// <para>Expected outcome: Null for a seat with neither a holder nor a fixed name, such as an AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Name { get; init; }

    /// <summary>The name that an AI seat's commander is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the nickname of an AI seat in the match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/> and <see cref="AgentWars.Host.Hosting.NextLobby"/>.</para>
    /// <para>Expected outcome: Text for an AI seat; may be empty, and the match then picks a nickname.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CommanderName { get; init; }

    /// <summary>The ID of the model that leads an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the model choice into the next lobby after the match.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat; read by <see cref="AgentWars.Host.Hosting.NextLobby"/>.</para>
    /// <para>Expected outcome: A model ID; null for a scripted commander or a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }

    /// <summary>The ID of the registered player who holds the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host move each connected player to the new seat, and tells the host player's own seat from a joined player's.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat's holder; read by <see cref="AgentWars.Host.Hosting.HostedGame"/>, <see cref="AgentWars.Host.Hosting.MatchBuilder"/> and <see cref="AgentWars.Host.Hosting.NextLobby"/>.</para>
    /// <para>Expected outcome: Null when nobody holds the seat, or when the host player of a game with a window holds it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PlayerId { get; init; }

    /// <summary>Whether a human seat of a saved match has nobody in it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a saved match start without that player: the seat follows its standing orders and counts as claimed.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat, true for a human seat with no holder; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/> for the empty seats and by <see cref="AgentWars.Host.Hosting.HostedGame"/> and <see cref="AgentWars.Host.Hosting.NextLobby"/>.</para>
    /// <para>Expected outcome: Never true in a new match, which leaves such a seat out instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Empty { get; init; }

    /// <summary>Whether the host player gave a human seat of a saved match to the AI.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the match hand that seat to an AI commander when it starts.</para>
    /// <para>When to use: Set by <see cref="LobbyStartCheck.Build"/> from the lobby's seat; read by <see cref="AgentWars.Host.Hosting.MatchBuilder"/>.</para>
    /// <para>Expected outcome: False for every seat of a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HandedToAi { get; init; }
}
