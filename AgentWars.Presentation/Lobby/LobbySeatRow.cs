namespace AgentWars.Presentation.Lobby;

/// <summary>One seat row of the lobby, worded.</summary>
/// <remarks>
/// <para>Purpose: The cells of the Seats table and the controls of the row.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. The number picks the flag, which the screen draws beside the name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The seat's number.</param>
/// <param name="Player">The player cell: a name, You, the commander of an AI seat, or Open seat.</param>
/// <param name="IsYou">Whether the seat is this client's.</param>
/// <param name="Seat">The seat cell: Human (host), Human, AI or Closed.</param>
/// <param name="Home">The home cell.</param>
/// <param name="Commander">The commander cell.</param>
/// <param name="Status">The status cell.</param>
/// <param name="Tone">The status color.</param>
/// <param name="Controls">What this client may do here.</param>
/// <param name="Closed">Whether the seat is closed, so that the table leaves it out.</param>
public sealed record LobbySeatRow(int Number, string Player, bool IsYou, string Seat, string Home, string Commander, string Status, SeatTone Tone, LobbySeatControls Controls, bool Closed = false);
