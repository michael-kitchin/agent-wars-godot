using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>One seat of the Players tab, as the host described it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="PlayersTabModel"/>.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number, which also picks its flag.</param>
/// <param name="Name">The player's name, or null.</param>
/// <param name="Kind">Human or AI.</param>
/// <param name="Presence">Whether the player is there.</param>
/// <param name="StandIn">Whether a stand-in commander plays the seat.</param>
/// <param name="KnockedOut">Whether the seat was knocked out.</param>
/// <param name="RoundTripMilliseconds">The round trip, or null.</param>
/// <param name="IsYou">Whether the seat is this client's.</param>
/// <param name="IsHostSeat">Whether the seat is the host player's own.</param>
/// <param name="HomeName">The home region's display name.</param>
/// <param name="Model">The model of an AI or stand-in commander, or null.</param>
/// <param name="CostUsd">What the commander cost so far, or null for a person.</param>
/// <param name="Consultations">How many times the commander was asked.</param>
/// <param name="Waiting">Whether the match is waiting for this seat.</param>
/// <param name="PlayedBy">The name of the person who plays the seat when it differs from <paramref name="Name"/>, or null.</param>
public sealed record PlayerRowInput(
    int Seat,
    string? Name,
    PlayerKindInput Kind,
    LobbyPresenceInput Presence,
    bool StandIn,
    bool KnockedOut,
    long? RoundTripMilliseconds,
    bool IsYou,
    bool IsHostSeat,
    string? HomeName,
    string? Model,
    double? CostUsd,
    int Consultations,
    bool Waiting,
    string? PlayedBy = null)
{
    /// <summary>Whether the host says the player in control could hand this seat to an AI commander now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the row offer Give to AI where the host would accept it.</para>
    /// <para>When to use: Set from <see cref="PlayersFeedHuman.CanHandToAi"/>.</para>
    /// <para>Expected outcome: False unless the host flagged the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanHandToAi { get; init; }

    /// <summary>When the player dropped, on the client's clock in milliseconds, or null.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="PlayersTabInput.NowMilliseconds"/> it gives the time away that the row words.</para>
    /// <para>When to use: Read for an away human.</para>
    /// <para>Expected outcome: Null when unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? AwayStartedAtMilliseconds { get; init; }

    /// <summary>When the commander's last consultation finished, on the client's clock in milliseconds, or null.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="PlayersTabInput.NowMilliseconds"/> it gives the time that the detail line words.</para>
    /// <para>When to use: Read for an AI row, or a stand-in's.</para>
    /// <para>Expected outcome: Null before the first consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? ConsultedAtMilliseconds { get; init; }
}
