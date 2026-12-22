using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Support;

/// <summary>Brings a dropped player back to their seat the way a real client does.</summary>
/// <remarks>
/// <para>Purpose: Over a signed-in socket the seat is kept for the player who took it, so only a rejoin with that player's token gets it back, and a new player is refused. In process nothing keeps a seat, and a new claim does the same.</para>
/// <para>When to use: After the player's first client was disposed, in a test that runs over <see cref="GateTopology"/> or in process.</para>
/// <para>Expected outcome: A client that holds the seat again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeatReturn
{
    /// <summary>Returns a player to their seat.</summary>
    /// <remarks>
    /// <para>Purpose: One way to come back, for every test that drops a player.</para>
    /// <para>When to use: After the player's first client was disposed.</para>
    /// <para>Expected outcome: A connected client of the same player. A refusal ends the sign-in with an exception, so a case fails at once and does not wait.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the register keeps no player for the seat.</para>
    /// </remarks>
    /// <param name="harness">The session's harness.</param>
    /// <param name="topology">The topology that the harness runs over.</param>
    /// <param name="dropped">The first client of the player, which holds the token that the host sent.</param>
    /// <param name="seat">The seat's number.</param>
    public static async Task<TestClient> Async(SessionTestHarness harness, ITestTopology topology, TestClient dropped, int seat)
    {
        ArgumentNullException.ThrowIfNull(harness);
        ArgumentNullException.ThrowIfNull(topology);
        ArgumentNullException.ThrowIfNull(dropped);
        if (topology is not GateTopology gate)
        {
            return await harness.ConnectSeatedClientAsync(seat);
        }

        SeatToken token = dropped.Received.OfType<SeatToken>().Single();
        string player = gate.Register.HolderOf(new SeatId(seat)) ?? throw new InvalidOperationException("The register keeps no player for the seat.");
        gate.Attempt = new SignInAttempt("Player", null, [], new RejoinToken(gate.Secrets.RunId, player, token.Token));
        return await harness.ConnectClientAsync();
    }
}
