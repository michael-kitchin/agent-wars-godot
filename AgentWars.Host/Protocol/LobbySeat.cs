namespace AgentWars.Host.Protocol;

/// <summary>One seat of the lobby, as every client sees it.</summary>
/// <remarks>
/// <para>Purpose: Tells who plays the seat, from where, and what commander leads it. Never a key, a token or a player ID.</para>
/// <para>When to use: In the lobby state.</para>
/// <para>Expected outcome: A row of the lobby.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The seat number, from 1.</param>
/// <param name="Kind">Who plays it.</param>
/// <param name="PlayerName">The name of the player, or null when nobody holds the seat or it is not a human seat.</param>
/// <param name="Presence">Whether the player is connected or away, or open when nobody holds the seat.</param>
/// <param name="HomeId">The home region that was picked, or null.</param>
/// <param name="CommanderName">The name that an AI seat is shown with.</param>
/// <param name="Model">The model that leads an AI seat, or null for the built-in commander. Never a key.</param>
/// <param name="NameFixed">Whether the settings file fixed the name.</param>
/// <param name="HomeFixed">Whether the settings file fixed the home.</param>
/// <param name="KnockedOut">Whether the seat of a loaded match was out of the match when it was saved.</param>
/// <param name="PlayedBy">The name the person signed in with, when the seat keeps another name for its side, as a loaded match does; else null.</param>
public sealed record LobbySeat(int Number, LobbySeatKind Kind, string? PlayerName, PlayerPresence Presence, string? HomeId, string CommanderName, string? Model, bool NameFixed, bool HomeFixed, bool KnockedOut, string? PlayedBy = null);
