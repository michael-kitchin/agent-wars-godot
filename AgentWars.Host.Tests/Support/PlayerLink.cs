using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A client of a session that signed in as a player, without a socket.</summary>
/// <remarks>
/// <para>Purpose: Lets a test attach a connection with a player's ID, as the gate does, over the in-process transport, so that the seat rules for players run without TLS or time.</para>
/// <para>When to use: Make one with <see cref="ConnectAsync"/> or <see cref="RejoinAsync"/>.</para>
/// <para>Expected outcome: The client reads what the session sends it, and ending it tells the register as a closed socket does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Player">The player's connection in the register.</param>
/// <param name="Client">The client end.</param>
internal sealed record PlayerLink(PlayerConnection Player, TestClient Client)
{
    /// <summary>The player's ID.</summary>
    /// <remarks>
    /// <para>Purpose: Names the player to the register.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The ID that the register made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string PlayerId => Player.PlayerId;

    /// <summary>Signs a new player in and attaches their connection.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the player and their connection.</para>
    /// <para>When to use: Once for each player.</para>
    /// <para>Expected outcome: A player who holds no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The session's harness.</param>
    /// <param name="name">The player's name.</param>
    public static async Task<PlayerLink> ConnectAsync(SessionTestHarness harness, string name)
    {
        PlayerConnection player = harness.Session.Players.TryAdd(name, 12)!.Value;
        return await AttachAsync(harness, player);
    }

    /// <summary>Signs a player in again with their token and attaches the new connection.</summary>
    /// <remarks>
    /// <para>Purpose: A rejoin, as the gate makes it after a token's proof is right.</para>
    /// <para>When to use: After the player's first connection ended, or while the host still counts it.</para>
    /// <para>Expected outcome: A new connection of the same player.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the register no longer keeps the player.</para>
    /// </remarks>
    /// <param name="harness">The session's harness.</param>
    /// <param name="playerId">The ID of the returning player.</param>
    public static async Task<PlayerLink> RejoinAsync(SessionTestHarness harness, string playerId)
    {
        PlayerConnection player = harness.Session.Players.TryRejoin(playerId) ?? throw new InvalidOperationException("The register does not keep the player.");
        return await AttachAsync(harness, player);
    }

    /// <summary>Attaches a connection that the register counts.</summary>
    /// <remarks>
    /// <para>Purpose: The part that both ways to connect share.</para>
    /// <para>When to use: By <see cref="ConnectAsync"/> and <see cref="RejoinAsync"/>.</para>
    /// <para>Expected outcome: The session has the connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The session's harness.</param>
    /// <param name="player">The player's connection.</param>
    private static async Task<PlayerLink> AttachAsync(SessionTestHarness harness, PlayerConnection player)
    {
        InProcessConnection connection = InProcessConnection.Create();
        var transport = new RegisteredTransport(connection.HostEnd, harness.Session.Players, player);
        await harness.Session.AttachAsync(transport, harness.Token, false, player.PlayerId);
        return new PlayerLink(player, new TestClient(connection.ClientEnd, harness.Token));
    }

    /// <summary>Claims a seat and waits for the first view of it.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a seat the way a client does.</para>
    /// <para>When to use: By tests that need a player who holds a seat.</para>
    /// <para>Expected outcome: The view of the seat arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatNumber">The seat.</param>
    public async Task<SeatViewUpdate> ClaimAsync(int seatNumber)
    {
        await Client.SendAsync(new ClaimSeatRequest(new AgentWars.Core.Seats.SeatId(seatNumber)));
        return await Client.WaitForViewAsync(update => update.View.Seat.Number == seatNumber);
    }
}
