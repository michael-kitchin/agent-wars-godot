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
    /// <para>Purpose: Orders the rows and ties each row's buttons to its seat.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed's seat; <see cref="PlayersTabModel.Of"/> orders the rows by it and copies it to <see cref="PlayersRowView.Seat"/>.</para>
    /// <para>Expected outcome: The seat's number, from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Seat { get; init; }

    /// <summary>The name shown for the seat, or null when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the row's name, before the model replaces it with You, Open seat or AI commander.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it to the seat's name, the player's name or nickname for a human, and the side name for an AI; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: The name to show. Null or blank shows "Open seat" for a human and "AI commander" for an AI.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Name { get; init; }

    /// <summary>Whether a person or an AI commander holds the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the badges, the detail line, the round trip and which seat controls a row may offer.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: <see cref="PlayerKindInput.Human"/> for a seat a person holds or may hold, and <see cref="PlayerKindInput.Ai"/> otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlayerKindInput Kind { get; init; }

    /// <summary>Whether the seat's player is connected, away or not yet there.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the Away and Open texts, the row outline and the release and remove buttons.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the human's presence, or <see cref="LobbyPresenceInput.Connected"/> for a seat no person holds; <see cref="PlayersTabModel.Of"/> reads it only for a human seat.</para>
    /// <para>Expected outcome: <see cref="LobbyPresenceInput.Away"/> outlines the row and shows how long the player has been away; <see cref="LobbyPresenceInput.Open"/> shows an open seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbyPresenceInput Presence { get; init; }

    /// <summary>Whether a stand-in commander plays the seat for a person who dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the Stand-in badge and the stand-in's cost on a human seat.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the human's stand-in flag; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True adds the Stand-in badge in place of AI, words the detail as a stand-in commander and shows its cost; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StandIn { get; init; }

    /// <summary>Whether the seat was knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: Shows Knocked out at the right of the row, ahead of every other state.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the human's or the seat's knock-out flag; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True shows "Knocked out"; false leaves the right text to the presence and round trip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool KnockedOut { get; init; }

    /// <summary>The round trip to the seat's player, or null when it is unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how responsive a connected person's link is.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the human's round trip; <see cref="PlayersTabModel.Of"/> shows it at the right of a connected human row.</para>
    /// <para>Expected outcome: Milliseconds; null, and every AI seat, shows no round trip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required long? RoundTripMilliseconds { get; init; }

    /// <summary>Whether the seat belongs to this client.</summary>
    /// <remarks>
    /// <para>Purpose: Names the row You and keeps this client from releasing, removing or handing over its own seat.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it when the seat is the context's own seat; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True for this client's seat; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsYou { get; init; }

    /// <summary>Whether the seat is the host player's own.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the Host badge and keeps the host player's seat from being removed.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it for this client's own seat when it hosts with a player; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True only for the host player's seat; false on a dedicated host and on every other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsHostSeat { get; init; }

    /// <summary>The display name of the seat's home region, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the home to the detail line, and names the seat in the hand-to-AI confirmation.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it to the side name of a human seat, and null for an AI; <see cref="PlayersTabModel.Of"/> adds it to the detail and copies it to <see cref="PlayersRowView.HomeName"/> for a human row.</para>
    /// <para>Expected outcome: The home's name; null or blank, or a name equal to the rest of the detail, adds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HomeName { get; init; }

    /// <summary>The model of an AI or stand-in commander, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Names who leads an AI seat in the detail line.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the commander's status; <see cref="PlayersTabModel.Of"/> reads it for an AI seat.</para>
    /// <para>Expected outcome: A model id; null on an AI seat shows the scripted commander's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Model { get; init; }

    /// <summary>What the seat's commander has cost so far, or null for a person.</summary>
    /// <remarks>
    /// <para>Purpose: Shows every player what an AI or stand-in commander costs.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it for an AI or stand-in seat from the commander's status, and null for a person; <see cref="PlayersTabModel.Of"/> adds it to the detail line.</para>
    /// <para>Expected outcome: US dollars, shown with two decimals and never below zero; null shows no cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double? CostUsd { get; init; }

    /// <summary>How many times the seat's commander was consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Shows next to the cost how often the commander was asked.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the commander's status; <see cref="PlayersTabModel.Of"/> shows it only when a cost is shown.</para>
    /// <para>Expected outcome: A count; zero when no commander status has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Consultations { get; init; }

    /// <summary>Whether the match is paused waiting for this seat.</summary>
    /// <remarks>
    /// <para>Purpose: Outlines the row and sets the wait switch.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it for each seat the pause waits for; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True outlines the row and turns the wait switch on; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Waiting { get; init; }

    /// <summary>The name of the person who plays the seat when it differs from <see cref="Name"/>, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who plays a seat whose side has its own name.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it with <see cref="SeatNaming.PlayedBy"/> for a human seat; <see cref="PlayersTabModel.Of"/> reads it for the detail line.</para>
    /// <para>Expected outcome: The person's name shows "Played by" that name; null or blank, the default, shows "Human".</para>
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
