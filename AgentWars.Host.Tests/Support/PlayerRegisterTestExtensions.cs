using AgentWars.Core.Seats;
using AgentWars.Host.Connections;

namespace AgentWars.Host.Tests.Support;

/// <summary>Gives tests a token for a player the way the host does, by giving the player a seat.</summary>
/// <remarks>
/// <para>Purpose: The register issues a token only together with a seat, so a test that needs a token takes a seat for its player.</para>
/// <para>When to use: In a test that signs a player in and needs the player to hold a token.</para>
/// <para>Expected outcome: A token for the player, or null when the player is unknown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlayerRegisterTestExtensions
{
    /// <summary>Gives a player a seat and returns the player's token.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: In place of asking for a token alone.</para>
    /// <para>Expected outcome: A new token when the player takes a seat that is not already theirs, and the token they hold when it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="register">The register.</param>
    /// <param name="playerId">The player's ID.</param>
    /// <param name="seat">The seat to take, 1 by default.</param>
    public static byte[]? IssueToken(this PlayerRegister register, string playerId, int seat = 1) =>
        register.TryTakeSeat(playerId, new SeatId(seat), out byte[]? token) ? token ?? register.TokenOf(playerId) : null;
}
