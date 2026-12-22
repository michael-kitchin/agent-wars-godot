namespace AgentWars.Presentation.Lobby;

/// <summary>One seat of the lobby, as the host sent it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="HostLobbyModel"/>, field for field as the host's message holds it.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The seat's number, which also picks its flag.</param>
/// <param name="Kind">What the seat is.</param>
/// <param name="PlayerName">The player's name, or null.</param>
/// <param name="Presence">Whether the player is there.</param>
/// <param name="HomeId">The home region's id, or null while it is not picked.</param>
/// <param name="CommanderName">The name of the commander of an AI seat, or empty.</param>
/// <param name="Model">The model that leads an AI seat, or null for a scripted commander.</param>
/// <param name="NameFixed">Whether a settings file fixed the name.</param>
/// <param name="HomeFixed">Whether a settings file fixed the home.</param>
/// <param name="KnockedOut">Whether the seat was knocked out, in a loaded match.</param>
/// <param name="PlayedBy">The name the person signed in with when the seat keeps another name for its side, else null.</param>
public sealed record LobbySeatInput(int Number, LobbySeatKindInput Kind, string? PlayerName, LobbyPresenceInput Presence, string? HomeId, string CommanderName, string? Model, bool NameFixed, bool HomeFixed, bool KnockedOut, string? PlayedBy = null);
