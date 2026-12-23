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
    /// <summary>The seat number, from 1.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat number, from 1.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>Who plays it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies who plays it.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKind Kind { get; init; }

    /// <summary>The home that counts for the seat, the fixed one or the picked one, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the home that counts for the seat, the fixed one or the picked one, or null.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeId { get; init; }

    /// <summary>The player who holds a human seat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the player who holds a human seat, or null.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HolderView? Holder { get; init; }

    /// <summary>Whether the seat of a saved match was out.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat of a saved match was out.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KnockedOut { get; init; }

    /// <summary>Whether the host player gave the seat to the AI after the load.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host player gave the seat to the AI after the load.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HandedToAi { get; init; }

    /// <summary>A name that the settings file fixed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a name that the settings file fixed, or null.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? FixedName { get; init; }

    /// <summary>Whether the settings file fixed the home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the settings file fixed the home.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeFixed { get; init; }

    /// <summary>The name an AI seat is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name an AI seat is shown with.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string CommanderName { get; init; }

    /// <summary>The model of an AI seat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the model of an AI seat, or null.</para>
    /// <para>When to use: Set it when a <see cref="SeatView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
