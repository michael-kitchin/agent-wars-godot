using System.Text;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The token that lets a player take their seat back after a lost connection.</summary>
/// <remarks>
/// <para>Purpose: Gives a player the key of the proof that replaces the password when they rejoin. It is sent once, when the player gets the seat, inside the encrypted connection, and only to the client that took the seat.</para>
/// <para>When to use: By the host when a player who signed in takes an open seat. A player of this process, with no sign-in, gets none.</para>
/// <para>Expected outcome: The client keeps it for the run, and never writes it to a log or shows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat the token is for.</param>
/// <param name="Token">The 32 random bytes of the token.</param>
public sealed record SeatToken(SeatId Seat, byte[] Token) : HostMessage
{
    /// <summary>Prints the seat and leaves the token out.</summary>
    /// <remarks>
    /// <para>Purpose: A record prints every member, and a token must never reach a log through a text of the message.</para>
    /// <para>When to use: By the compiler's <c>ToString</c>.</para>
    /// <para>Expected outcome: Only the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">Receives the text.</param>
    protected override bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Seat = ").Append(Seat);
        return true;
    }
}
