using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>One seat of the Players tab, as the host described it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="PlayersTabModel"/>.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlayerRowInput
{
    /// <summary>The seat's number, which also picks its flag.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat's number, which also picks its flag.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Seat { get; init; }

    /// <summary>The player's name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the player's name, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Name { get; init; }

    /// <summary>Human or AI.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies human or AI.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlayerKindInput Kind { get; init; }

    /// <summary>Whether the player is there.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the player is there.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbyPresenceInput Presence { get; init; }

    /// <summary>Whether a stand-in commander plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a stand-in commander plays the seat.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StandIn { get; init; }

    /// <summary>Whether the seat was knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat was knocked out.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KnockedOut { get; init; }

    /// <summary>The round trip, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the round trip, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required long? RoundTripMilliseconds { get; init; }

    /// <summary>Whether the seat is this client's.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat is this client's.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsYou { get; init; }

    /// <summary>Whether the seat is the host player's own.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat is the host player's own.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsHostSeat { get; init; }

    /// <summary>The home region's display name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the home region's display name.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeName { get; init; }

    /// <summary>The model of an AI or stand-in commander, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the model of an AI or stand-in commander, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }

    /// <summary>What the commander cost so far, or null for a person.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what the commander cost so far, or null for a person.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double? CostUsd { get; init; }

    /// <summary>How many times the commander was asked.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many times the commander was asked.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Consultations { get; init; }

    /// <summary>Whether the match is waiting for this seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the match is waiting for this seat.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Waiting { get; init; }

    /// <summary>The name of the person who plays the seat when it differs from <paramref name="Name"/>, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name of the person who plays the seat when it differs from <paramref name="Name"/>, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayerRowInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? PlayedBy { get; init; }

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
