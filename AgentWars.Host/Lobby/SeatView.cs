using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>A seat of the lobby as the rules read it.</summary>
/// <remarks>
/// <para>Purpose: Gathers who plays a seat and what is known about it, so that the checks need no access to the table.</para>
/// <para>When to use: By the start check and the state that is sent.</para>
/// <para>Expected outcome: A copy that does not change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record SeatView
{
    /// <summary>The number of the seat in the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat in the start reasons, in the rows that clients see and in the start.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Check"/>, <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: A seat number from 1, in the order of the lobby's seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>Whether a person, an AI commander or nobody plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Decides how the start check counts the seat and whether it takes part in the start.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Check"/>, <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: Human, AI or closed; a closed seat is left out of the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKind Kind { get; init; }

    /// <summary>The ID of the home region that counts for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the start check ask for a home and the start place the seat.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row, the fixed home winning over the picked one; read by <see cref="LobbyStartCheck.Check"/>, <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: Null when no home is fixed or picked; a human seat of a new match cannot start without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeId { get; init; }

    /// <summary>The player who holds a human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the start check see whether the seat is taken and its player connected.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row and the player register; read by <see cref="LobbyStartCheck.Check"/>, <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: Null for an open human seat, an AI seat or a closed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HolderView? Holder { get; init; }

    /// <summary>Whether the seat of a saved match was already knocked out when it was saved.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the start check skip such a seat when nobody holds it.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Check"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: False for every seat of a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KnockedOut { get; init; }

    /// <summary>Whether the host player gave this human seat of a saved match to the AI after the load.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the hand-over into the start, so the match gives the seat to an AI commander.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Build"/>.</para>
    /// <para>Expected outcome: True after any change of the seat's kind in the lobby of a saved match, which can only give a human seat to the AI, as Give to AI does. False in the lobby of a new match, where a change of kind clears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HandedToAi { get; init; }

    /// <summary>The name that a settings file or a saved match fixed for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat when it has no holder, and tells clients that the name is fixed.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: Null when the name is free.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? FixedName { get; init; }

    /// <summary>Whether a settings file or a saved match fixed the seat's home.</summary>
    /// <remarks>
    /// <para>Purpose: Tells clients that the seat's home cannot be changed.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbySession"/> for the rows that clients see.</para>
    /// <para>Expected outcome: True when the row has a fixed home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeFixed { get; init; }

    /// <summary>The name that an AI seat's commander is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: Names the commander in the rows that clients see and in the start.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: Text for an AI seat; may be empty for a human or closed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CommanderName { get; init; }

    /// <summary>The ID of the model that leads an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the model in the rows that clients see and carries it into the start.</para>
    /// <para>When to use: Set by <see cref="LobbyTable.Views"/> from the seat's row; read by <see cref="LobbyStartCheck.Build"/> and <see cref="LobbySession"/>.</para>
    /// <para>Expected outcome: A model ID; null for a scripted commander or a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }
}

/// <summary>The player who holds a seat of the lobby.</summary>
/// <remarks>
/// <para>Purpose: Names the player and says whether they are there.</para>
/// <para>When to use: In a seat view.</para>
/// <para>Expected outcome: Read only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The name the player is shown with.</param>
/// <param name="Connected">Whether the player is connected.</param>
/// <param name="PlayerId">The register's ID, or null for the host player's own client.</param>
/// <param name="Person">The name the person signed in with when <paramref name="Name"/> is the side's saved name, else null.</param>
internal sealed record HolderView(string Name, bool Connected, string? PlayerId, string? Person = null);
