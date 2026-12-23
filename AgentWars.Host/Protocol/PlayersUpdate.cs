using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>Who holds each human seat, for the Players tab of a joined client.</summary>
/// <remarks>
/// <para>Purpose: Tells a client who plays where, who is connected or away, which seats are open, and whether this client may use the host's controls. It is the one message that a signed-in client without a seat receives.</para>
/// <para>When to use: Sent by the host to every signed-in client, and to the host's own client once a player has joined, when a row changes, and as the whole to a client that has not had one. Round trips alone are sent at most every 5 seconds. Never in a match with one person and nobody joined.</para>
/// <para>Expected outcome: One row for each seat that a person plays or may play, in seat order. It names no address and no token, and the round trip is the host's own measure of that one connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The rows.</param>
/// <param name="YouControl">Whether this client may use the host's controls: release or remove a player, hand a seat to an AI side, and change the options of the match.</param>
/// <param name="Dedicated">Whether the host is a program with no player of its own.</param>
public sealed record PlayersUpdate(ImmutableArray<PlayerRow> Rows, bool YouControl, bool Dedicated) : HostMessage;

/// <summary>One seat's row in a <see cref="PlayersUpdate"/>.</summary>
/// <remarks>
/// <para>Purpose: The facts of one line of the Players tab.</para>
/// <para>When to use: Inside the update only.</para>
/// <para>Expected outcome: The name is the player's chosen name, or the seat's own name when no player is known.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Name">The name of the player who holds the seat, or null for an open seat.</param>
/// <param name="Presence">Whether the player is connected, away with the seat kept, or the seat is open.</param>
/// <param name="StandIn">Whether the stand-in commander plays the seat for its away player.</param>
/// <param name="KnockedOut">Whether the seat has been knocked out of the match.</param>
/// <param name="RoundTripMilliseconds">The last measured round trip of the player's connection, or null when it is not connected or has none yet.</param>
public sealed record PlayerRow(SeatId Seat, string? Name, PlayerPresence Presence, bool StandIn, bool KnockedOut, long? RoundTripMilliseconds)
{
    /// <summary>Whether the player in control could hand this seat to an AI commander now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the Players tab offer Give to AI only where the host would accept it, so no client judges the rule.</para>
    /// <para>When to use: Read by the Players tab for the player in control, and by every client for the banner of a loaded match that waits.</para>
    /// <para>Expected outcome: True when the match was loaded and still waits for this seat. False otherwise, and for an older host that does not send it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanHandToAi { get; init; }

    /// <summary>How long ago the player dropped, when the row was made.</summary>
    /// <remarks>
    /// <para>Purpose: The Players tab says "Away 0:41". It travels as elapsed time and not as a clock time, because the host's and the client's clocks differ, and the client adds its own elapsed time since the message arrived.</para>
    /// <para>When to use: Read it while <see cref="Presence"/> is Away.</para>
    /// <para>Expected outcome: Null for any other presence, and for an older host that does not send it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? AwayMilliseconds { get; init; }
}

/// <summary>Whether a seat's player is there.</summary>
/// <remarks>
/// <para>Purpose: The state of one row.</para>
/// <para>When to use: In <see cref="PlayerRow.Presence"/>.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlayerPresence
{
    /// <summary>A player holds the seat and is connected.</summary>
    Connected,

    /// <summary>A player has kept the seat but is not connected.</summary>
    Away,

    /// <summary>No player holds the seat, and a client may claim it.</summary>
    Open,
}
