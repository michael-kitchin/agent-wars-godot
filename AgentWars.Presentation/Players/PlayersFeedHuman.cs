using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>One human seat as the host's players message gave it.</summary>
/// <remarks>
/// <para>Purpose: Carries the facts of a row without any wording.</para>
/// <para>When to use: Built by a thin adapter in the client from a host message, and read by <see cref="PlayersFeedModel"/>.</para>
/// <para>Expected outcome: An immutable record that holds no decision.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number.</param>
/// <param name="Name">The player's name, or null for an open seat.</param>
/// <param name="Presence">Whether the player is connected, away or the seat is open.</param>
/// <param name="StandIn">Whether the stand-in commander plays the seat.</param>
/// <param name="KnockedOut">Whether the seat is out of the match.</param>
/// <param name="RoundTripMilliseconds">The last measured round trip, or null.</param>
public sealed record PlayersFeedHuman(int Seat, string? Name, LobbyPresenceInput Presence, bool StandIn, bool KnockedOut, long? RoundTripMilliseconds)
{
    /// <summary>Whether the host says the player in control could hand this seat to an AI commander now.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the host's decision, so the client never judges it.</para>
    /// <para>When to use: Set by the adapter from the players message.</para>
    /// <para>Expected outcome: False unless the host flagged the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanHandToAi { get; init; }

    /// <summary>When the player dropped, on this computer's own clock in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends how long ago the drop was. The adapter turns that into a moment on this computer's clock, so the tab can add the time that has passed since.</para>
    /// <para>When to use: Read it while <see cref="Presence"/> is Away.</para>
    /// <para>Expected outcome: Null when the host sent none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? AwayStartedAtMilliseconds { get; init; }
}
