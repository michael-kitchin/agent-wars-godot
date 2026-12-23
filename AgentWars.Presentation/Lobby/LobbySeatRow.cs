namespace AgentWars.Presentation.Lobby;

/// <summary>One seat row of the lobby, worded.</summary>
/// <remarks>
/// <para>Purpose: The cells of the Seats table and the controls of the row.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. The number picks the flag, which the screen draws beside the name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbySeatRow
{
    /// <summary>The seat's number.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat's number.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>The player cell: a name, You, the commander of an AI seat, or Open seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the player cell: a name, You, the commander of an AI seat, or Open seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Player { get; init; }

    /// <summary>Whether the seat is this client's.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat is this client's.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsYou { get; init; }

    /// <summary>The seat cell: Human (host), Human, AI or Closed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat cell: Human (host), Human, AI or Closed.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Seat { get; init; }

    /// <summary>The home cell.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the home cell.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Home { get; init; }

    /// <summary>The commander cell.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the commander cell.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Commander { get; init; }

    /// <summary>The status cell.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the status cell.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Status { get; init; }

    /// <summary>The status color.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the status color.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatTone Tone { get; init; }

    /// <summary>What this client may do here.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what this client may do here.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatControls Controls { get; init; }

    /// <summary>Whether the seat is closed, so that the table leaves it out.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat is closed, so that the table leaves it out.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Closed { get; init; }
}
